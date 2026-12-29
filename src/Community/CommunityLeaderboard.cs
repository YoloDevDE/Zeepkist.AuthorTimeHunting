using System;
using System.Collections.Generic;
using System.Linq;
using AuthorTimeHunting.Gamemodes;
using AuthorTimeHunting.Util;
using UnityEngine;
using ZeepkistClient;
using ZeepkistNetworking;
using Logger = AuthorTimeHunting.Util.Logger;

namespace AuthorTimeHunting.Community;

/// <summary>
///     The game's own leaderboard during a Community Medal Hunt, styled for everyone in the lobby: names in their chat
///     colors, each time with the medal sprite it earns, and for a few seconds after a run how it moved the board -
///     arrows for places won or lost, the time gained and the medal it climbed to.
/// </summary>
public class CommunityLeaderboard
{
	/// <summary>How long a change stays on a row before it shows the plain time again.</summary>
	private static readonly TimeSpan _changeShown = TimeSpan.FromSeconds(3.5);

	private static readonly Color32 _gained = Color.HudStyle.Status.Positive;

	private static readonly Color32 _lost = Color.HudStyle.Status.Bad;

	private static readonly Color32 _same = Color.HudStyle.Status.Close;

	private static readonly Color32 _new = Color.HudStyle.Status.FreeSkip;

	private readonly CommunityCtx _ctx;

	/// <summary>Every row's place and time as the board last stood, by Steam id.</summary>
	private readonly Dictionary<ulong, int> _places = new();

	/// <summary>Places a row lost in a row of runs by others, shown together until the row settles.</summary>
	private readonly Dictionary<ulong, int> _placesLost = new();

	/// <summary>When a row showing a change goes back to its plain time.</summary>
	private readonly Dictionary<ulong, DateTime> _settlesAt = new();

	/// <summary>Everyone whose row was styled, also who has left since: the server keeps a row's look.</summary>
	private readonly HashSet<ulong> _styled = [];

	private readonly Dictionary<ulong, float> _times = new();

	/// <summary>The hunt is over and the board is the game's own again.</summary>
	private bool _closed;

	public CommunityLeaderboard(CommunityCtx ctx)
	{
		_ctx = ctx;
	}

	/// <summary>
	///     A new level: the board as it stands now belongs to the level before, so it is taken in without showing a
	///     change, and every player gets their plain row.
	/// </summary>
	public void NewLevel()
	{
		_placesLost.Clear();
		_settlesAt.Clear();
		Remember();

		foreach (ZeepkistNetworkPlayer player in ZeepkistNetwork.PlayerList)
		{
			ShowPlain(player.SteamID);
		}
	}

	public void PlayerJoined(ZeepkistNetworkPlayer player)
	{
		if (_closed)
		{
			return;
		}

		ShowPlain(player.SteamID);
	}

	/// <summary>Puts the rows whose change has been up long enough back to their plain time.</summary>
	public void Update()
	{
		List<ulong> settled = _settlesAt.Where(row => row.Value <= DateTime.UtcNow).Select(row => row.Key).ToList();

		foreach (ulong steamId in settled)
		{
			_settlesAt.Remove(steamId);
			_placesLost.Remove(steamId);
			ShowPlain(steamId);
		}
	}

	/// <summary>Compares every row with the board as it last stood and shows what moved.</summary>
	public void OnLeaderboardUpdated()
	{
		List<LeaderboardItem> board = ZeepkistNetwork.Leaderboard ?? [];

		for (int index = 0; index < board.Count; index++)
		{
			ShowChange(board[index], index + 1);
		}

		Remember();
	}

	/// <summary>Takes every row's overrides away, so the board is the game's own again.</summary>
	public void Close()
	{
		_closed = true;

		if (!ZeepkistNetwork.IsMasterClient)
		{
			return;
		}

		foreach (ulong steamId in _styled)
		{
			ZeepkistNetwork.CustomLeaderBoard_SetPlayerLeaderboardOverrides(steamId);
		}

		Logger.LogDebug($"CommunityLeaderboard: Took the hunt's look off {_styled.Count} rows.");
		_styled.Clear();
	}

	/// <summary>A row on the leaderboard text, in the game's default font so the sprites sit right.</summary>
	private static string InFont(string text)
	{
		return text == "" ? "" : $"<font=\"default\">{text}</font>";
	}

	private static string Arrow(Color32 color, int angle, int places)
	{
		return CommunityMessage.Tinted(color, $"<b><rotate={angle}>➤</rotate>{places}</b>");
	}

	private static ZeepkistNetworkPlayer PlayerOf(ulong steamId)
	{
		return ZeepkistNetwork.PlayerList.FirstOrDefault(listed => listed.SteamID == steamId);
	}

	/// <summary>A player's name in the color they chose for the chat, on one line, as the game shows it.</summary>
	private string NameOf(ulong steamId)
	{
		ZeepkistNetworkPlayer player = PlayerOf(steamId);

		if (player == null)
		{
			return "";
		}

		return
			$"<nobr>{_ctx.TeamTag(steamId)}{CommunityMessage.Tinted(_ctx.ChatColorOf(steamId), player.GetTaggedUsername())}</nobr>";
	}

	private void Show(ulong steamId, string time, string place)
	{
		_styled.Add(steamId);
		ZeepkistNetwork.CustomLeaderBoard_SetPlayerLeaderboardOverrides(steamId, InFont(time), InFont(NameOf(steamId)),
			InFont(place));
	}

	/// <summary>
	///     What one row's new state says: a first time, places won or held with a better time, or places lost to
	///     someone else's run. An unchanged row shows nothing new.
	/// </summary>
	private void ShowChange(LeaderboardItem entry, int place)
	{
		bool known = _places.TryGetValue(entry.SteamID, out int oldPlace);
		bool improved = !_times.TryGetValue(entry.SteamID, out float oldTime) || entry.Time < oldTime;

		if (!known)
		{
			ShowFor(entry.SteamID, CommunityMessage.Tinted(_new, TimeWithMedal(entry.Time)),
				CommunityMessage.Tinted(_new, "NEW!"));
			return;
		}

		if (improved)
		{
			ShowImprovement(entry, place, oldPlace, oldTime);
			return;
		}

		if (place > oldPlace)
		{
			ShowLost(entry, place - oldPlace);
		}
	}

	/// <summary>A better time: how many places it won - or that it held its place - and by how much, with the medal climb.</summary>
	private void ShowImprovement(LeaderboardItem entry, int place, int oldPlace, float oldTime)
	{
		string gain = CommunityMessage.Tinted(_gained, "-" + TimeFormatter.FormatTime(oldTime - entry.Time));
		string time = $"{gain} {MedalClimb(oldTime, entry.Time)}";

		_placesLost.Remove(entry.SteamID);
		ShowFor(entry.SteamID, time, PlacesWon(place, oldPlace));
	}

	/// <summary>An arrow up with the places won, or a level arrow for a better time that kept its place.</summary>
	private static string PlacesWon(int place, int oldPlace)
	{
		if (place >= oldPlace)
		{
			return CommunityMessage.Tinted(_same, "<b>➤0</b>");
		}

		return Arrow(_gained, 90, oldPlace - place);
	}

	/// <summary>Someone else's run pushed the row down. Losses add up until the row settles.</summary>
	private void ShowLost(LeaderboardItem entry, int places)
	{
		int lost = places + (_placesLost.TryGetValue(entry.SteamID, out int earlier) ? earlier : 0);

		_placesLost[entry.SteamID] = lost;
		ShowFor(entry.SteamID, TimeWithMedal(entry.Time), Arrow(_lost, -90, lost));
	}

	/// <summary>Shows a change and has the row settle back to its plain time a few seconds later.</summary>
	private void ShowFor(ulong steamId, string time, string place)
	{
		Show(steamId, time, place);
		_settlesAt[steamId] = DateTime.UtcNow + _changeShown;
	}

	/// <summary>The row with only the time and its medal - or only the name, without a time yet.</summary>
	private void ShowPlain(ulong steamId)
	{
		string time = _times.TryGetValue(steamId, out float best) ? TimeWithMedal(best) : "";

		Show(steamId, time, "");
	}

	private string TimeWithMedal(float time)
	{
		return $"<#00000000>-</color>{TimeFormatter.FormatTime(time)} {CommunityMessage.MedalSprite(_ctx.MedalOf(time))}";
	}

	/// <summary>The medal of the new time; a climb from the old one shows both with an arrow between.</summary>
	private string MedalClimb(float oldTime, float newTime)
	{
		HuntMedal before = _ctx.MedalOf(oldTime);
		HuntMedal after = _ctx.MedalOf(newTime);
		string sprite = CommunityMessage.MedalSprite(after);

		if (before == after || before == HuntMedal.AnyTime)
		{
			return sprite;
		}

		return $"{CommunityMessage.MedalSprite(before)}{CommunityMessage.Tinted(_new, "➤")}{sprite}";
	}

	/// <summary>Takes the board as it stands as the one to compare the next with. A cleared board forgets every row.</summary>
	private void Remember()
	{
		List<LeaderboardItem> board = ZeepkistNetwork.Leaderboard ?? [];

		_places.Clear();
		_times.Clear();

		for (int index = 0; index < board.Count; index++)
		{
			_places[board[index].SteamID] = index + 1;
			_times[board[index].SteamID] = board[index].Time;
		}
	}
}
