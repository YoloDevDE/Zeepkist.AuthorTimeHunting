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
///     The game's own leaderboard during a Community Medal Hunt, styled for everyone in the lobby, also without the mod:
///     names in their chat colors, and in place of the position the medal the time earns. A new medal sparkles for a
///     few seconds, and a sniper's name is red for a moment.
/// </summary>
public class CommunityLeaderboard
{
	/// <summary>In place of the position while a time has no medal: the game shows the position for an empty text.</summary>
	private const string _noMedal = "<#00000000>-</color>";

	/// <summary>How long a new medal sparkles.</summary>
	private static readonly TimeSpan _sparkleShown = TimeSpan.FromSeconds(3.5);

	/// <summary>How long a sniper's name is red.</summary>
	private static readonly TimeSpan _redShown = TimeSpan.FromSeconds(2);

	private readonly CommunityCtx _ctx;

	/// <summary>When a sniper's name gets its own color back, by Steam id.</summary>
	private readonly Dictionary<ulong, DateTime> _redUntil = new();

	/// <summary>When a row's new medal stops sparkling, by Steam id.</summary>
	private readonly Dictionary<ulong, DateTime> _sparklesUntil = new();

	/// <summary>Everyone whose row was styled, also who has left since: the server keeps a row's look.</summary>
	private readonly HashSet<ulong> _styled = [];

	/// <summary>Every row's time as the board last stood, by Steam id.</summary>
	private readonly Dictionary<ulong, float> _times = new();

	/// <summary>The hunt is over and the board is the game's own again.</summary>
	private bool _closed;

	public CommunityLeaderboard(CommunityCtx ctx)
	{
		_ctx = ctx;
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

	/// <summary>
	///     A new level: the board as it stands now belongs to the level before, so it is taken in without a
	///     sparkle, and every player's row starts anew.
	/// </summary>
	public void NewLevel()
	{
		_sparklesUntil.Clear();
		_redUntil.Clear();
		Remember();

		foreach (ZeepkistNetworkPlayer player in ZeepkistNetwork.PlayerList)
		{
			Show(player.SteamID);
		}
	}

	/// <summary>Compares every row with the board as it last stood and shows the better times.</summary>
	public void OnLeaderboardUpdated()
	{
		foreach (LeaderboardItem entry in ZeepkistNetwork.Leaderboard ?? [])
		{
			ShowBetter(entry);
		}

		Remember();
	}

	public void PlayerJoined(ZeepkistNetworkPlayer player)
	{
		if (_closed)
		{
			return;
		}

		Show(player.SteamID);
	}

	/// <summary>The players took the medal in the snipe window. Their rows are drawn with the board that says so.</summary>
	public void Sniped(IEnumerable<CommunityScore> snipers)
	{
		foreach (CommunityScore sniper in snipers)
		{
			_redUntil[sniper.SteamId] = DateTime.UtcNow + _redShown;
		}
	}

	/// <summary>Stops the sparkles and the red names that have been up long enough.</summary>
	public void Update()
	{
		Settle(_sparklesUntil);
		Settle(_redUntil);
	}

	/// <summary>A row on the leaderboard text, in the game's default font so the sprites sit right.</summary>
	private static string InFont(string text)
	{
		return text == "" ? "" : $"<font=\"default\">{text}</font>";
	}

	private static ZeepkistNetworkPlayer PlayerOf(ulong steamId)
	{
		return ZeepkistNetwork.PlayerList.FirstOrDefault(listed => listed.SteamID == steamId);
	}

	/// <summary>The medal of a time, sparkling while it is new.</summary>
	private string MedalOf(ulong steamId, float time)
	{
		HuntMedal medal = _ctx.MedalOf(time);

		if (medal == HuntMedal.AnyTime)
		{
			return _noMedal;
		}

		return CommunityMessage.MedalSprite(medal) + (_sparklesUntil.ContainsKey(steamId) ? CommunityMessage.Sparkle : "");
	}

	/// <summary>A player's name in the color they chose for the chat, on one line, as the game shows it.</summary>
	private string NameOf(ulong steamId)
	{
		ZeepkistNetworkPlayer player = PlayerOf(steamId);

		if (player == null)
		{
			return "";
		}

		Color colour = _redUntil.ContainsKey(steamId) ? Color.HudStyle.Status.Alert : _ctx.ChatColorOf(steamId);

		return $"<nobr>{_ctx.TeamTag(steamId)}{CommunityMessage.Tinted(colour, player.GetTaggedUsername())}</nobr>";
	}

	/// <summary>Takes the board as it stands as the one to compare the next with. A cleared board forgets every row.</summary>
	private void Remember()
	{
		_times.Clear();

		foreach (LeaderboardItem entry in ZeepkistNetwork.Leaderboard ?? [])
		{
			_times[entry.SteamID] = entry.Time;
		}
	}

	/// <summary>Shows the rows whose time is up without what they had for a moment.</summary>
	private void Settle(Dictionary<ulong, DateTime> until)
	{
		List<ulong> settled = until.Where(row => row.Value <= DateTime.UtcNow).Select(row => row.Key).ToList();

		foreach (ulong steamId in settled)
		{
			until.Remove(steamId);
			Show(steamId);
		}
	}

	/// <summary>A player's row: the medal, the name and the time, or only the name without a time yet.</summary>
	private void Show(ulong steamId)
	{
		bool hasTime = _times.TryGetValue(steamId, out float time);

		_styled.Add(steamId);
		ZeepkistNetwork.CustomLeaderBoard_SetPlayerLeaderboardOverrides(
			steamId,
			InFont(hasTime ? TimeFormatter.FormatTime(time) : ""),
			InFont(NameOf(steamId)),
			InFont(hasTime ? MedalOf(steamId, time) : "")
		);
	}

	/// <summary>A first or better time goes on its row, with a sparkle when it earned another medal.</summary>
	private void ShowBetter(LeaderboardItem entry)
	{
		bool known = _times.TryGetValue(entry.SteamID, out float oldTime);

		if (known && entry.Time >= oldTime)
		{
			return;
		}

		HuntMedal before = known ? _ctx.MedalOf(oldTime) : HuntMedal.AnyTime;

		_times[entry.SteamID] = entry.Time;

		if (_ctx.MedalOf(entry.Time) != before)
		{
			_sparklesUntil[entry.SteamID] = DateTime.UtcNow + _sparkleShown;
		}

		Show(entry.SteamID);
	}
}
