using System;
using System.Collections.Generic;
using System.Linq;
using AuthorTimeHunting.Gamemodes;
using AuthorTimeHunting.Service;
using AuthorTimeHunting.UI.Hud;
using AuthorTimeHunting.UI.Views;
using AuthorTimeHunting.Util;
using UnityEngine;
using ZeepkistClient;
using ZeepSDK.Chat;

namespace AuthorTimeHunting.States.Community;

/// <summary>
///     Everything a Community Medal Hunt tells the lobby through the game's own UI, so players without the mod see
///     it too: the server message, the leaderboard's points and the chat.
/// </summary>
public class CommunityBroadcast
{
	private const string _chatName = "ATH";

	/// <summary>How many of the players who took the level the server message names; the rest is a count.</summary>
	private const int _levelNameCount = 5;

	/// <summary>The colors of ATH's HUD: the chat would otherwise paint the host's lines in its own yellow.</summary>
	private static readonly Color32 _text = Color.HudStyle.Text.Default;

	private static readonly Color32 _dim = Color.HudStyle.Text.Muted;

	private static readonly Color32 _alert = Color.HudStyle.Status.Bad;

	private static readonly Color32 _levelName = Color.HudStyle.Text.LevelName;

	private readonly CommunityCtx _ctx;

	/// <summary>The server message last sent. Each one is a chat command, so an unchanged one is not sent again.</summary>
	private string _lastMessage;

	public CommunityBroadcast(CommunityCtx ctx)
	{
		_ctx = ctx;
	}

	/// <summary>
	///     Sets every player's championship points - their medals - to zero. The small leaderboard stays sorted by
	///     time, where <see cref="CommunityLeaderboard" /> can show how a run moved it.
	/// </summary>
	public void Open()
	{
		ZeepkistNetwork.CustomLeaderBoard_SetSmallLeaderboardSortingMethod(false);
		SyncPoints();

		Chat($"<b>Community Medal Hunt</b> - take the {Medal(_ctx.Settings.Goal)} on as many levels as you can{Within()}. "
		     + "One medal takes the level for the whole team.");
	}

	/// <summary>Takes the hunt's message down.</summary>
	public void Close()
	{
		_lastMessage = null;

		if (!ZeepkistNetwork.IsMasterClient)
		{
			return;
		}

		SendServerMessage("/servermessage remove");
	}

	/// <summary>
	///     The server cleared its message at a level change: the next refresh sends the hunt's again, changed or not.
	///     The server takes no message on the podium, so it waits for the next level to be raced.
	/// </summary>
	public void Resend()
	{
		_lastMessage = null;
	}

	/// <summary>Sends the server message again if anything on it has changed.</summary>
	public void Refresh()
	{
		CommunityMessage message = new()
		{
			Goal = _ctx.LevelGoal,
			TargetTime = _ctx.TargetTime,
			SkipMedal = _ctx.Settings.SkipMedal,
			SkipTime = _ctx.SkipTime,
			TeamScore = _ctx.TeamScore,
			Clock = _ctx.Clock,
			CountsUp = !_ctx.Settings.Timed,
			Overtime = _ctx.Overtime,
			Snipe = _ctx.SnipeRemaining,
			NextLevel = TimeToNextLevel(),
			Paused = _ctx.Paused,
			NextSkip = _ctx.NextSkip(),
			PenaltyMs = _ctx.Settings.PenaltyTimeMs,
			Golds = _ctx.Golds,
			Penalties = _ctx.Penalties,
			LevelMedalists = _ctx.LevelMedalistIds,
			Leaders = LevelLines(),
			LevelNumber = _ctx.LevelCount,
			HasSkipMedal = _ctx.Settings.HasSkipMedal,
			HasFreeSkips = _ctx.Settings.Timed && _ctx.Settings.FreeSkips > 0,
			FreeSkips = _ctx.FreeSkips,
			QuotaNeed = _ctx.Settings.Advance == LevelAdvance.Quota ? _ctx.QuotaNeed : 0,
			Medals = Medals()
		};

		ShowMessage(message.Write());
	}

	public void LevelStarted()
	{
		SyncPoints();
		Chat($"{CommunityMessage.Tinted(_dim, $"Level {_ctx.LevelCount}")} "
		     + $"<b>{CommunityMessage.Tinted(_levelName, _ctx.LevelName)}</b> - {Medal(_ctx.LevelGoal)} "
		     + TimeFormatter.FormatTime(_ctx.TargetTime));
	}

	/// <summary>A player who joins mid-hunt keeps the medals of an earlier visit.</summary>
	public void PlayerJoined(ZeepkistNetworkPlayer player)
	{
		ZeepkistNetwork.CustomLeaderBoard_SetPlayerChampionshipPoints(player.SteamID, _ctx.MedalsOf(player.SteamID), 0,
			false);
	}

	/// <summary>
	///     Puts the medal on the leaderboard and says so. The first one of a snipe window opens it; a window of 0
	///     seconds leaves nothing to snipe.
	/// </summary>
	public void MedalTaken(CommunityScore score, bool opensSnipe)
	{
		ZeepkistNetwork.CustomLeaderBoard_SetPlayerChampionshipPoints(score.SteamId, score.Medals, 1, true);

		string taken = $"{PlayerName(score.SteamId, score.Name)} got the {Medal(_ctx.LevelGoal)}";

		if (opensSnipe && _ctx.Settings.SnipeSeconds > 0)
		{
			Chat($"{taken} - {CommunityMessage.Tinted(_alert, $"{_ctx.Settings.SnipeSeconds} s to snipe")}");
			return;
		}

		Chat($"{taken} {CommunityMessage.Tinted(_dim, $"({score.Medals} total)")}");
	}

	public void NextLevel()
	{
		Chat("Next level");
	}

	/// <summary>Says what leaving a level without the target cost the team. A level the team took says nothing.</summary>
	public void LevelLeft(SkipKind kind)
	{
		switch (kind)
		{
			case SkipKind.Gold:
				Chat($"Skipped for free - the team has the {_ctx.Settings.SkipName}");
				break;
			case SkipKind.FreeSkip:
				Chat($"Free skip used - {_ctx.FreeSkips} left");
				break;
			case SkipKind.Penalty:
				Chat($"Skipped - {_ctx.Settings.PenaltyTimeMs / 1000} s off the clock");
				break;
			case SkipKind.None:
				Chat("Skipped");
				break;
		}
	}

	public void BonusPaid()
	{
		Chat($"{RunSettings.NameOf(_ctx.Settings.BonusMedal)} taken - time back on the clock");
	}

	public void OvertimeStarted()
	{
		Chat("Time is up - overtime while someone can still beat the target");
	}

	public void Broken()
	{
		Chat("The host wrote this level off as broken - its time goes back on the clock");
	}

	public void PauseChanged()
	{
		Chat(_ctx.Paused ? "The host paused the clock" : "The clock runs again");
	}

	/// <summary>Ends on the team's result and the hunt's titles - nobody wins a team hunt alone.</summary>
	public void Over()
	{
		List<string> titles = TitleLines();
		string titled = titles.Count == 0 ? "" : $". {string.Join(CommunityMessage.Tinted(_dim, " | "), titles)}";

		Chat($"<b>Hunt over</b> - the team took <b>{_ctx.TeamScore}</b> of {_ctx.LevelsPlayed} levels{titled}");
		ShowMessage(new CommunityMessage
		{
			Result = $"{_ctx.LevelsPlayed} levels played",
			TeamScore = _ctx.TeamScore,
			Goal = _ctx.Settings.Goal,
			Leaders = titles,
			Medals = Medals()
		}.Write());
	}

	/// <summary>A medal as its sprite and label, the way every chat line about a medal names it.</summary>
	private static string Medal(HuntMedal medal)
	{
		return $"{CommunityMessage.MedalSprite(medal)} <b>{RunSettings.LabelOf(medal)}</b>";
	}

	/// <summary>A player's name in the color they chose for the chat, as the game shows it.</summary>
	private string PlayerName(ulong steamId, string name)
	{
		return $"<b>{CommunityMessage.Tinted(_ctx.ChatColorOf(steamId), name)}</b>";
	}

	/// <summary>
	///     Who took the level being raced, under the hunt on the server message: the first with the medal in front,
	///     then the rest in order. No line while nobody has it.
	/// </summary>
	private List<string> LevelLines()
	{
		List<CommunityScore> medalists = _ctx.LevelMedalistScores;

		if (medalists.Count == 0)
		{
			return [];
		}

		string names = string.Join("  ", medalists.Take(_levelNameCount).Select(score => PlayerName(score.SteamId,
			GameFonts.Printable(score.Name))));
		int unnamed = medalists.Count - _levelNameCount;
		string more = unnamed > 0 ? $" {CommunityMessage.Tinted(_dim, $"+{unnamed}")}" : "";

		return [$"{CommunityMessage.Tinted(_dim, "Taken by")} {CommunityMessage.MedalSprite(_ctx.LevelGoal)} {names}{more}"];
	}

	/// <summary>The hunt's titles, each held by one player: the most medals, the most firsts, the most snipes.</summary>
	private List<string> TitleLines()
	{
		List<string> titles = [];
		AddTitle(titles, $"Most {CommunityMessage.Plural(_ctx.Settings.Goal)}", score => score.Medals);
		AddTitle(titles, "Most firsts", score => score.Firsts);

		if (_ctx.Settings.Advance == LevelAdvance.SnipeWindow)
		{
			AddTitle(titles, "Most snipes", score => score.Snipes);
		}

		return titles;
	}

	/// <summary>Adds the title and who holds it, unless nobody does.</summary>
	private void AddTitle(List<string> titles, string title, Func<CommunityScore, int> count)
	{
		CommunityScore holder = _ctx.TopBy(count);

		if (holder == null)
		{
			return;
		}

		titles.Add($"{CommunityMessage.Tinted(_dim, title)} {PlayerName(holder.SteamId, holder.Name)} {count(holder)}");
	}

	/// <summary>Every player's medals by Steam id, for the HUD of the players with the mod.</summary>
	private Dictionary<ulong, int> Medals()
	{
		return _ctx.Leaders(int.MaxValue).ToDictionary(score => score.SteamId, score => score.Medals);
	}

	/// <summary>Every player's championship points back to their medals: the server hands out its own at a round's end.</summary>
	private void SyncPoints()
	{
		foreach (ZeepkistNetworkPlayer player in ZeepkistNetwork.PlayerList)
		{
			ZeepkistNetwork.CustomLeaderBoard_SetPlayerChampionshipPoints(player.SteamID, _ctx.MedalsOf(player.SteamID),
				0, false);
		}
	}

	private static void Chat(string message)
	{
		ZeepkistNetwork.SendCustomChatMessage(true, 0, CommunityMessage.Tinted(_text, message), _chatName);
	}

	private static void SendServerMessage(string command)
	{
		if (!GameStateObserver.IsInOnlineLobby)
		{
			return;
		}

		ChatApi.SendMessage(command);
	}

	/// <summary>" within 60 minutes", or nothing on a hunt without a clock.</summary>
	private string Within()
	{
		return _ctx.Settings.Timed ? $" within {_ctx.Settings.DurationMs / 60000} minutes" : "";
	}

	/// <summary>When the next level comes on a fixed timer or a quota with a limit. Nothing else has such a time.</summary>
	private TimeSpan? TimeToNextLevel()
	{
		bool timed = _ctx.Settings.Advance == LevelAdvance.FixedTimer
		             || (_ctx.Settings.Advance == LevelAdvance.Quota && _ctx.Settings.LevelMinutes > 0);

		return timed ? _ctx.LevelRemaining : null;
	}

	private void ShowMessage(string message)
	{
		if (message == _lastMessage)
		{
			return;
		}

		_lastMessage = message;
		SendServerMessage($"/servermessage white 0 {message}");
	}
}
