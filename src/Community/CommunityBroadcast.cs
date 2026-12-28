using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using AuthorTimeHunting.Gamemodes;
using AuthorTimeHunting.GameUi;
using AuthorTimeHunting.RunBar;
using AuthorTimeHunting.Service;
using AuthorTimeHunting.Start;
using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.Util;
using BepInEx.Configuration;
using UnityEngine;
using ZeepkistClient;
using ZeepSDK.Chat;
using Logger = AuthorTimeHunting.Util.Logger;

namespace AuthorTimeHunting.Community;

/// <summary>
///     Everything a Community Medal Hunt tells the lobby through the game's own UI, so players without the mod see
///     it too: the server message, the leaderboard's points and the chat.
/// </summary>
public class CommunityBroadcast
{
	private const string _chatName = "ATH";

	/// <summary>How much of the lobby has to vote to skip a level. The server's own default is everyone.</summary>
	private const int _votePercent = 50;

	/// <summary>How many of the players who took the level the server message names; the rest is a count.</summary>
	private const int _levelNameCount = 5;

	/// <summary>How many of the players with the most points a Free4All's server message names.</summary>
	private const int _standingsCount = 5;

	/// <summary>How many of the players with the most points a Free4All's end names after its winner.</summary>
	private const int _podiumCount = 3;

	/// <summary>The colors of ATH's HUD: the chat would otherwise paint the host's lines in its own yellow.</summary>
	private static readonly Color32 _text = Color.HudStyle.Text.Default;

	private static readonly Color32 _dim = Color.HudStyle.Text.Muted;

	private static readonly Color32 _alert = Color.HudStyle.Status.Bad;

	private static readonly Color32 _levelName = Color.HudStyle.Text.LevelName;

	/// <summary>What the game takes out of a lobby's name.</summary>
	private static readonly Regex _notInLobbyName = new(@"['""\\/]");

	private readonly CommunityCtx _ctx;

	private readonly string _ruleCode;

	/// <summary>The details last sent. A message only carries them again once they changed.</summary>
	private string _lastDetails;

	/// <summary>The server message last sent. Each one is a chat command, so an unchanged one is not sent again.</summary>
	private string _lastMessage;

	/// <summary>The championship points are the hunt's, not the lobby's own.</summary>
	private bool _ownsPoints;

	public CommunityBroadcast(CommunityCtx ctx, string ruleCode)
	{
		_ctx = ctx;
		_ruleCode = ruleCode;
	}

	/// <summary>
	///     Sets every player's championship points - their medals, or a Free4All's points - to zero. The small leaderboard stays sorted
	///     by
	///     time, where <see cref="CommunityLeaderboard" /> can show how a run moved it.
	/// </summary>
	public void Open()
	{
		ZeepkistNetwork.CustomLeaderBoard_SetSmallLeaderboardSortingMethod(false);
		_ownsPoints = true;
		SyncPoints();
		OpenVotes();
		NameLobby();

		if (_ctx.Settings.IsFree4All)
		{
			Chat($"<b>Free4All</b> - take the {Medal(_ctx.Settings.Goal)} on as many levels as you can{Within()}. "
			     + $"The faster your medal, the more points: {PointsRule()}. The most points win.");
			return;
		}

		Chat($"<b>Community Medal Hunt</b> - take the {Medal(_ctx.Settings.Goal)} on as many levels as you can{Within()}. "
		     + "One medal takes the level for the whole team.");
	}

	/// <summary>
	///     Every player's championship points back to zero after the hunt. Only once: what the lobby scores afterwards
	///     is its own.
	/// </summary>
	public void ResetPoints()
	{
		if (!_ownsPoints)
		{
			return;
		}

		_ownsPoints = false;

		if (!ZeepkistNetwork.IsMasterClient)
		{
			return;
		}

		ZeepkistNetwork.ResetChampionshipPoints(false);
		Logger.LogInfo("CommunityBroadcast: The hunt's points are off the leaderboard.");
	}

	/// <summary>Takes the hunt's message down.</summary>
	public void Close()
	{
		_lastMessage = null;

		if (!ZeepkistNetwork.IsMasterClient)
		{
			return;
		}

		SendCommand("/servermessage remove");
	}

	/// <summary>
	///     The server cleared its message at a level change: the next refresh sends the hunt's again, changed or not.
	///     The server takes no message on the podium, so it waits for the next level to be raced.
	/// </summary>
	public void Resend()
	{
		_lastMessage = null;
		_lastDetails = null;
	}

	/// <summary>
	///     The name for a multiplayer hunt's lobby: the one in the settings, or its default when that is blank, and the
	///     rule code behind it, so the room list says what is played.
	/// </summary>
	public static string LobbyName(string ruleCode)
	{
		return $"{BaseLobbyName()} - {ruleCode}";
	}

	/// <summary>The hunt as it stands, hidden, for a player who joined after its details were last sent.</summary>
	public string Hidden(NextLevelView next)
	{
		return Current(next).Hidden();
	}

	/// <summary>
	///     Sends the server message again if anything on it has changed, with the details only when they did.
	///     <paramref name="next" /> is the level up next, or null.
	/// </summary>
	public void Refresh(NextLevelView next)
	{
		CommunityMessage message = Current(next);
		string details = message.Details();

		message.Brief = details == _lastDetails;
		_lastDetails = details;
		ShowMessage(message.Write());
	}

	private CommunityMessage Current(NextLevelView next)
	{
		return new CommunityMessage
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
			PenaltyMs = _ctx.NextPenaltyMs,
			Golds = _ctx.Golds,
			Penalties = _ctx.Penalties,
			LevelMedalists = _ctx.LevelMedalistIds,
			FixedPlaylist = !_ctx.Settings.RandomPlaylist,
			Invalid = _ctx.Invalid,
			RuleCode = _ruleCode,
			Next = next,
			Leaders = LevelLines(),
			LevelNumber = _ctx.LevelCount,
			HasSkipMedal = _ctx.Settings.HasSkipMedal,
			HasFreeSkips = _ctx.Settings.Timed && _ctx.Settings.FreeSkips > 0,
			FreeSkips = _ctx.FreeSkips,
			QuotaNeed = _ctx.Settings.Advance == LevelAdvance.Quota ? _ctx.QuotaNeed : 0,
			Medals = Medals(),
			Free4All = _ctx.Settings.IsFree4All,
			Points = Points()
		};
	}

	/// <summary>Every level starts with a whole message, so whoever missed one is right again.</summary>
	public void LevelStarted()
	{
		Resend();
		SyncPoints();
		LevelChat($"{CommunityMessage.Tinted(_dim, $"Level {_ctx.LevelCount}")} "
		          + $"<b>{CommunityMessage.Tinted(_levelName, _ctx.LevelName)}</b> - {Medal(_ctx.LevelGoal)} "
		          + TimeFormatter.FormatTime(_ctx.TargetTime));
	}

	/// <summary>A player who joins mid-hunt keeps the medals or points of an earlier visit.</summary>
	public void PlayerJoined(ZeepkistNetworkPlayer player)
	{
		if (!_ownsPoints)
		{
			return;
		}

		ZeepkistNetwork.CustomLeaderBoard_SetPlayerChampionshipPoints(player.SteamID, ScoreOf(player.SteamID), 0, false);
	}

	/// <summary>
	///     Says who took the medal, and in a Lobby Hunt puts it on the leaderboard. The first one of a snipe window
	///     opens it; a window of 0 seconds leaves nothing to snipe. A Free4All's points come at the level's end.
	/// </summary>
	public void MedalTaken(CommunityScore score, bool opensSnipe)
	{
		if (!_ctx.Settings.IsFree4All)
		{
			ZeepkistNetwork.CustomLeaderBoard_SetPlayerChampionshipPoints(score.SteamId, score.Medals, 1, false);
		}

		string taken = $"{PlayerName(score.SteamId, score.Name)} got the {Medal(_ctx.LevelGoal)}";

		if (opensSnipe && _ctx.Settings.SnipeSeconds > 0)
		{
			LevelChat($"{taken} - {CommunityMessage.Tinted(_alert, $"{_ctx.Settings.SnipeSeconds} s to snipe")}");
			return;
		}

		LevelChat($"{taken} {CommunityMessage.Tinted(_dim, TakenNote(score))}");
	}

	/// <summary>Puts a Free4All level's points on the leaderboard and says who scored what. Nothing for a level nobody took.</summary>
	public void LevelScored(List<CommunityScore> standings)
	{
		if (standings.Count == 0)
		{
			return;
		}

		for (int place = 0; place < standings.Count; place++)
		{
			CommunityScore score = standings[place];
			ZeepkistNetwork.CustomLeaderBoard_SetPlayerChampionshipPoints(score.SteamId, score.Points,
				_ctx.PointsFor(place, standings.Count), false);
		}

		LevelChat($"{CommunityMessage.Tinted(_dim, "Points")} {string.Join("  ", ScoredNames(standings, standings.Count))}");
	}

	/// <summary>Names the level up next in the chat: the server takes no server message until it is raced.</summary>
	public void NextLevel(NextLevelView next)
	{
		if (next == null)
		{
			LevelChat("Preparing next map");
			return;
		}

		LevelChat(CommunityMessage.PreparingNext(next));
	}

	/// <summary>Says what leaving a level without the target cost the team. A level the team took says nothing.</summary>
	public void LevelLeft(SkipKind kind)
	{
		switch (kind)
		{
			case SkipKind.Gold:
				LevelChat($"Consolation Skip - free, the team has the {_ctx.Settings.SkipName}");
				break;
			case SkipKind.FreeSkip:
				LevelChat($"Free skip used - {_ctx.FreeSkips} left");
				break;
			case SkipKind.Penalty:
				LevelChat($"Skipped - {_ctx.LastPenaltyMs / 1000} s off the clock");
				break;
			case SkipKind.None:
				LevelChat("Skipped");
				break;
		}
	}

	public void BonusPaid()
	{
		LevelChat($"{RunSettings.NameOf(_ctx.Settings.BonusMedal)} taken - time back on the clock");
	}

	public void OvertimeStarted()
	{
		Chat("Time is up - overtime for the runs still going. A respawn ends yours");
	}

	public void Broken()
	{
		Chat("The host wrote this level off as broken - its time goes back on the clock");
	}

	public void PauseChanged()
	{
		Chat(_ctx.Paused ? "The host paused the clock" : "The clock runs again");
	}

	/// <summary>
	///     Ends on the team's result and the hunt's titles - nobody wins a team hunt alone. A Free4All names its
	///     winner and podium first.
	/// </summary>
	public void Over()
	{
		List<string> titles = TitleLines();
		string titled = titles.Count == 0 ? "" : $". {string.Join(CommunityMessage.Tinted(_dim, " | "), titles)}";
		List<string> leaders = _ctx.Settings.IsFree4All ? PodiumLines() : [];
		leaders.AddRange(titles);

		Chat($"<b>Hunt over</b> - {ResultText()}{titled}");
		ShowMessage(new CommunityMessage
		{
			Result = $"{_ctx.LevelsPlayed} {UiNumbers.Noun(_ctx.LevelsPlayed, "level")} played",
			RuleCode = _ruleCode,
			LevelMedalists = _ctx.LevelMedalistIds,
			TeamScore = _ctx.TeamScore,
			Goal = _ctx.Settings.Goal,
			Leaders = leaders,
			Medals = Medals(),
			Free4All = _ctx.Settings.IsFree4All,
			Points = Points()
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
		if (_ctx.Settings.IsFree4All)
		{
			return Free4AllLines();
		}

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

	/// <summary>
	///     A Free4All's lines under the hunt: who has the level, fastest first with the points their place would
	///     score now, then the players with the most points. No line for what nobody has yet.
	/// </summary>
	private List<string> Free4AllLines()
	{
		List<string> lines = [];
		List<CommunityScore> standings = _ctx.LevelStandings();
		List<CommunityScore> leaders = _ctx.Standings(_standingsCount);

		if (standings.Count > 0)
		{
			lines.Add($"{CommunityMessage.Tinted(_dim, "This level")} {CommunityMessage.MedalSprite(_ctx.LevelGoal)} "
			          + string.Join("  ", ScoredNames(standings.Take(_levelNameCount).ToList(), standings.Count)));
		}

		if (leaders.Count > 0)
		{
			lines.Add($"{CommunityMessage.Tinted(_dim, "Points")} {string.Join("  ", leaders.Select(PointName))}");
		}

		return lines;
	}

	/// <summary>"Winner Alice 34", then the rest of the podium: a Free4All's end. Nothing while nobody scored.</summary>
	private List<string> PodiumLines()
	{
		List<CommunityScore> podium = _ctx.Standings(_podiumCount);

		if (podium.Count == 0)
		{
			return [];
		}

		List<string> lines = [$"{CommunityMessage.Tinted(_dim, "Winner")} {PointName(podium[0])}"];

		if (podium.Count > 1)
		{
			lines.Add($"{CommunityMessage.Tinted(_dim, "Then")} {string.Join("  ", podium.Skip(1).Select(PointName))}");
		}

		return lines;
	}

	/// <summary>How the hunt ended for the chat: who won a Free4All, or what the team took.</summary>
	private string ResultText()
	{
		if (!_ctx.Settings.IsFree4All)
		{
			return $"the team took <b>{_ctx.TeamScore}</b> of {_ctx.LevelsPlayed} {UiNumbers.Noun(_ctx.LevelsPlayed, "level")}";
		}

		CommunityScore winner = _ctx.Standings(1).FirstOrDefault();

		if (winner == null)
		{
			return $"nobody scored in {_ctx.LevelsPlayed} {UiNumbers.Noun(_ctx.LevelsPlayed, "level")}";
		}

		return $"{PlayerName(winner.SteamId, winner.Name)} wins with <b>{winner.Points}</b> points";
	}

	/// <summary>"(place 2 so far)" in a Free4All, "(3 total)" in a Lobby Hunt.</summary>
	private string TakenNote(CommunityScore score)
	{
		if (_ctx.Settings.IsFree4All)
		{
			return $"(place {_ctx.LevelStandings().IndexOf(score) + 1} so far)";
		}

		return $"({score.Medals} total)";
	}

	/// <summary>"Alice +10  Bob +8": each player and what their place scores among <paramref name="medalists" /> medals.</summary>
	private List<string> ScoredNames(List<CommunityScore> standings, int medalists)
	{
		return standings.Select((score, place) => $"{PlayerName(score.SteamId, GameFonts.Printable(score.Name))} "
		                                          + CommunityMessage.Tinted(_text, $"+{_ctx.PointsFor(place, medalists)}"))
			.ToList();
	}

	/// <summary>"Alice 34": a player and their points.</summary>
	private string PointName(CommunityScore score)
	{
		return $"{PlayerName(score.SteamId, GameFonts.Printable(score.Name))} "
		       + CommunityMessage.Tinted(_text, $"<b>{score.Points}</b>");
	}

	/// <summary>The point table in words, for the hunt's opening line.</summary>
	private string PointsRule()
	{
		if (_ctx.Settings.Points == PointTable.ByCount)
		{
			return "the fastest gets as many as the level has medals, each place after one less";
		}

		return "10, 8, 6, 5, 4, 3, 2, then 1 each";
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

	/// <summary>Every player's points in a Free4All, for the HUD of the players with the mod.</summary>
	private Dictionary<ulong, int> Points()
	{
		return _ctx.Standings(int.MaxValue).ToDictionary(score => score.SteamId, score => score.Points);
	}

	/// <summary>What a player's championship points show: a Free4All's points, or a Lobby Hunt's medals.</summary>
	private int ScoreOf(ulong steamId)
	{
		return _ctx.Settings.IsFree4All ? _ctx.PointsOf(steamId) : _ctx.MedalsOf(steamId);
	}

	/// <summary>Every player's championship points back to the hunt's: the server hands out its own at a round's end.</summary>
	private void SyncPoints()
	{
		foreach (ZeepkistNetworkPlayer player in ZeepkistNetwork.PlayerList)
		{
			ZeepkistNetwork.CustomLeaderBoard_SetPlayerChampionshipPoints(player.SteamID, ScoreOf(player.SteamID), 0,
				false);
		}
	}

	/// <summary>A line about the level, which ATH's own HUD shows too: a player with the mod need not read it.</summary>
	private static void LevelChat(string message)
	{
		Chat(CommunityMessage.LevelChatMark + message);
	}

	private static void Chat(string message)
	{
		Logger.LogInfo($"CommunityBroadcast: {RichText.Plain(message)}");
		ZeepkistNetwork.SendCustomChatMessage(true, 0, CommunityMessage.Tinted(_text, message), _chatName);
	}

	private static string BaseLobbyName()
	{
		ConfigEntry<string> entry = Plugin.Instance.MyConfig.LobbyName;
		string name = _notInLobbyName.Replace(entry.Value, "").Trim();

		return name.Length == 0 ? (string)entry.DefaultValue : name;
	}

	/// <summary>Puts this hunt's code into the name of a lobby ATH opened. Any other lobby keeps the name its host gave it.</summary>
	private void NameLobby()
	{
		ZeepkistLobby lobby = ZeepkistNetwork.CurrentLobby;

		if (lobby?.Name == null || !lobby.Name.StartsWith(BaseLobbyName()))
		{
			return;
		}

		lobby.UpdateName(LobbyName(_ruleCode));
		Logger.LogInfo($"CommunityBroadcast: The lobby is named '{lobby.Name}'.");
	}

	/// <summary>Lets the lobby vote a level away with the game's own vote skip, which the server counts.</summary>
	private static void OpenVotes()
	{
		if (!Plugin.Instance.MyConfig.EnableVoteSkip.Value)
		{
			return;
		}

		SendCommand("/vs on");
		SendCommand($"/vs % {_votePercent}");
	}

	private static void SendCommand(string command)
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
		SendCommand($"/servermessage white 0 {message}");
	}
}
