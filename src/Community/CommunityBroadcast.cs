using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using AuthorTimeHunting.Gamemodes;
using AuthorTimeHunting.Link;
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

	/// <summary>How many of the players who took the level the server message names; the rest is a count.</summary>
	private const int _levelNameCount = 5;

	/// <summary>How many of the players or teams with the most points the server message names.</summary>
	private const int _standingsCount = 5;

	/// <summary>How many of the players or teams with the most points the end names, the winner first.</summary>
	private const int _podiumCount = 3;

	/// <summary>How long a message may take to come back from the server before it is sent again.</summary>
	private const float _echoSeconds = 1f;

	/// <summary>The least time between two brief messages, so two countdowns out of step do not send twice a second.</summary>
	private const float _briefSeconds = 0.9f;

	/// <summary>How often a whole message goes out that does not come back. After that it waits for the next news.</summary>
	private const int _maxSends = 5;

	/// <summary>The colors of ATH's HUD: the chat would otherwise paint the host's lines in its own yellow.</summary>
	private static readonly Color32 _text = Color.HudStyle.Text.Default;

	private static readonly Color32 _dim = Color.HudStyle.Text.Muted;

	private static readonly Color32 _alert = Color.HudStyle.Status.Bad;

	private static readonly Color32 _levelName = Color.HudStyle.Text.LevelName;

	/// <summary>What the game takes out of a lobby's name.</summary>
	private static readonly Regex _notInLobbyName = new(@"['""\\/]");

	private readonly CommunityCtx _ctx;

	/// <summary>Who joined and has yet to drive. Until then their game may not be ready for a server message.</summary>
	private readonly List<ZeepkistNetworkPlayer> _newcomers = [];

	private readonly string _ruleCode;

	private bool _arrived;

	/// <summary>The brief message last sent, and when any was.</summary>
	private string _briefMessage;

	/// <summary>What the last whole message had to say. The server logs every message, so only news go out with the hidden block.</summary>
	private string _news;

	/// <summary>The championship points are the hunt's, not the lobby's own.</summary>
	private bool _ownsPoints;

	private int _sends;

	private float _sentAt;

	/// <summary>How much of the lobby the server was last told has to vote, in percent; 0 before the first time.</summary>
	private int _votePercent;

	/// <summary>Whether the server was last told to take votes, or null before the first time.</summary>
	private bool? _votesOpen;

	/// <summary>The last whole message, how often it was sent, and whether the server sent it back.</summary>
	private string _wholeMessage;

	public CommunityBroadcast(CommunityCtx ctx, string ruleCode)
	{
		_ctx = ctx;
		_ruleCode = ruleCode;
	}

	/// <summary>
	///     How much of the lobby has to vote to skip a level, in percent, by how many are in it. The server's own default
	///     is everyone.
	/// </summary>
	public static int VotePercent
	{
		get
		{
			PluginConfig config = Plugin.Instance.MyConfig;
			bool big = ZeepkistNetwork.PlayerList.Count >= config.BigLobbyPlayers.Value;

			return big ? config.BigLobbyVotes.Value : config.SmallLobbyVotes.Value;
		}
	}

	/// <summary>The hunt as it stands, which the host's own HUD goes by without waiting for the server. Null before the first level.</summary>
	public CommunityMessage Message { get; private set; }

	/// <summary>
	///     Sets every player's championship points - their medals, or their points - to zero. The small leaderboard stays sorted
	///     by
	///     time, where <see cref="CommunityLeaderboard" /> can show how a run moved it.
	/// </summary>
	public void Open()
	{
		ZeepkistNetwork.CustomLeaderBoard_SetSmallLeaderboardSortingMethod(false);
		_ownsPoints = true;
		SyncPoints();
		FollowVotes();
		NameLobby();

		if (_ctx.Settings.HasTeams)
		{
			Chat($"<b>Team Medal Hunt</b> - take the {Medal(_ctx.Settings.Goal)} on as many levels as you can{Within()}. "
			     + $"The faster your medal, the more points for your team: {PointsRule()}. The most points win.");
			Chat(TeamsText());
			return;
		}

		if (_ctx.Settings.ScoresPoints)
		{
			Chat($"<b>Free4All</b> - take the {Medal(_ctx.Settings.Goal)} on as many levels as you can{Within()}. "
			     + $"The faster your medal, the more points: {PointsRule()}. The most points win.");
			return;
		}

		Chat($"<b>Community Medal Hunt</b> - take the {Medal(_ctx.Settings.Goal)} on as many levels as you can{Within()}. "
		     + "One medal takes the level for the whole team.");
	}

	/// <summary>A new host runs the hunt on: the points are the hunt's already, and everyone hears who runs it.</summary>
	public void CarryOn()
	{
		_ownsPoints = true;
		SyncPoints();
		Chat($"{PlayerName(ZeepkistNetwork.LocalPlayer.SteamID, ZeepkistNetwork.LocalPlayer.Username)} is the new host - "
		     + "the hunt goes on");
	}

	/// <summary>The hunt is over and the lobby went on: its result is off the host's HUD.</summary>
	public void Forget()
	{
		Message = null;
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
		Logger.LogDebug("CommunityBroadcast: The hunt's points are off the leaderboard.");
	}

	/// <summary>Takes the hunt's message down.</summary>
	public void Close()
	{
		_news = null;
		ReopenVotes();

		if (!ZeepkistNetwork.IsMasterClient || !GameStateObserver.IsRacing)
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
		_news = null;
	}

	/// <summary>The server sent a message to everyone. It drops those sent right after a level loaded, so only now the lobby has it.</summary>
	public void Confirm(string text)
	{
		if (text.Trim() != _wholeMessage?.Trim())
		{
			return;
		}

		_arrived = true;
		Logger.LogDebug("CommunityBroadcast: The lobby has the hunt's message.");
	}

	/// <summary>
	///     The name for a multiplayer hunt's lobby: the one in the settings, or its default when that is blank, and the
	///     rule code behind it, so the room list says what is played.
	/// </summary>
	public static string LobbyName(string ruleCode)
	{
		return $"{BaseLobbyName()} - {ruleCode}";
	}

	/// <summary>
	///     Sends the server message again if anything on it has changed, with the hidden block only if there is news for it.
	///     <paramref name="next" /> is the level up next, or null.
	/// </summary>
	public void Refresh(NextLevelView next)
	{
		GreetNewcomers();
		FollowVotes();
		Message = Current(next);
		Send(Message);
	}

	/// <summary>Whoever joined and drives now gets the hunt as it stands.</summary>
	private void GreetNewcomers()
	{
		int ready = _newcomers.RemoveAll(player => player.Zeepkist != null && player.Zeepkist.displayRuntime > 0f);

		if (ready == 0)
		{
			return;
		}

		Logger.LogDebug($"CommunityBroadcast: {ready} joined and ready to race, the server message goes out again.");
		Resend();
	}

	/// <summary>
	///     Sends the whole message if it has news, and again until the server sends it back, else the brief one. The server
	///     only has a message while a level is raced: from the round's end on, the chat carries the hunt.
	/// </summary>
	private void Send(CommunityMessage message)
	{
		if (!GameStateObserver.IsRacing)
		{
			return;
		}

		string news = message.News();
		bool isNew = news != _news;

		if (!isNew && !IsLost())
		{
			SendBrief(message.WriteBrief());
			return;
		}

		_news = news;
		_sends = isNew ? 1 : _sends + 1;
		_wholeMessage = message.Write();
		_briefMessage = message.WriteBrief();
		_arrived = false;
		SendNow(_wholeMessage);
	}

	/// <summary>A whole message still on its way goes first.</summary>
	private void SendBrief(string message)
	{
		bool waits = !_arrived && _sends < _maxSends;

		if (waits || message == _briefMessage || Time.unscaledTime - _sentAt < _briefSeconds)
		{
			return;
		}

		_briefMessage = message;
		SendNow(message);
	}

	private void SendNow(string message)
	{
		_sentAt = Time.unscaledTime;
		SendCommand($"/servermessage white 0 {message}");
	}

	/// <summary>Whether the last whole message should be back by now, and is worth another try.</summary>
	private bool IsLost()
	{
		return !_arrived && _sends < _maxSends && Time.unscaledTime - _sentAt >= _echoSeconds;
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
			LostMs = _ctx.LostMs,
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
			QuotaNeed = _ctx.Settings.HasQuota ? _ctx.QuotaNeed : 0,
			VotesClosed = _votesOpen == false,
			Medals = Medals(),
			Firsts = Firsts(),
			Progress = _ctx.Progress(),
			ScoresPoints = _ctx.Settings.ScoresPoints,
			Points = Points(),
			Teams = _ctx.PlayerTeams()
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
		_newcomers.Add(player);

		if (!_ownsPoints)
		{
			return;
		}

		ZeepkistNetwork.CustomLeaderBoard_SetPlayerChampionshipPoints(player.SteamID, ScoreOf(player.SteamID), 0, false);
	}

	/// <summary>
	///     Says who took the medal, and in a hunt of one team puts it on the leaderboard. The first one of a snipe window
	///     opens it; a window of 0 seconds leaves nothing to snipe. Points come at the level's end.
	/// </summary>
	public void MedalTaken(CommunityScore score, bool opensSnipe)
	{
		if (!_ctx.Settings.ScoresPoints)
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

	/// <summary>Puts the level's points on the leaderboard and says who scored what. Nothing for a level nobody took.</summary>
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
				_ctx.Settings.PointsFor(place, standings.Count), false);
		}

		if (_ctx.Settings.HasTeams)
		{
			SyncPoints();
		}

		LevelChat($"{CommunityMessage.Tinted(_dim, "Points")} {string.Join("  ", ScoredNames(standings, standings.Count))}");
	}

	/// <summary>Names the level up next in the chat: the server takes no server message until it is raced.</summary>
	public void NextLevel(NextLevelView next)
	{
		if (Message == null || next == null)
		{
			LevelChat("Preparing next map");
			return;
		}

		LevelChat(Message.PreparingNext(next));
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
		Chat($"Time is up - overtime: {CommunityMessage.Short(_ctx.Clock)} left to take the {Medal(_ctx.LevelGoal)}");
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
	///     Ends on the team's result and the hunt's titles - nobody wins alone in one team. Teams or players
	///     against each other get their winner and podium first.
	/// </summary>
	public void Over()
	{
		ReopenVotes();

		List<string> titles = TitleLines();
		string titled = titles.Count == 0 ? "" : $". {string.Join(CommunityMessage.Tinted(_dim, " | "), titles)}";
		List<string> leaders = _ctx.Settings.ScoresPoints ? PodiumLines() : [];
		leaders.AddRange(titles);

		Message = new CommunityMessage
		{
			Result = $"{_ctx.LevelsPlayed} {UiNumbers.Noun(_ctx.LevelsPlayed, "level")} played",
			RanOutOfTime = _ctx.IsTimeOver || _ctx.Overtime,
			RuleCode = _ruleCode,
			LevelMedalists = _ctx.LevelMedalistIds,
			TeamScore = _ctx.TeamScore,
			Golds = _ctx.Golds,
			Penalties = _ctx.Penalties,
			LostMs = _ctx.LostMs,
			FreeSkips = _ctx.FreeSkips,
			LevelNumber = _ctx.LevelCount,
			Goal = _ctx.Settings.Goal,
			Leaders = leaders,
			Medals = Medals(),
			Firsts = Firsts(),
			ScoresPoints = _ctx.Settings.ScoresPoints,
			Points = Points(),
			Teams = _ctx.PlayerTeams()
		};
		Chat($"{Message.Hidden()}<b>Hunt over</b> - {ResultText()}{titled}");
		Send(Message);
	}

	/// <summary>A medal as its sprite and label, the way every chat line about a medal names it.</summary>
	private static string Medal(HuntMedal medal)
	{
		return $"{CommunityMessage.MedalSprite(medal)} <b>{RunSettings.LabelOf(medal)}</b>";
	}

	/// <summary>A player's name in the color they chose for the chat, as the game shows it, behind their team's number.</summary>
	private string PlayerName(ulong steamId, string name)
	{
		return $"{_ctx.TeamTag(steamId)}<b>{CommunityMessage.Tinted(_ctx.ChatColorOf(steamId), name)}</b>";
	}

	/// <summary>"Team 1" in the team's color.</summary>
	private static string TeamName(int team)
	{
		return $"<b>{CommunityMessage.Tinted(TeamColors.Of(team), $"Team {team}")}</b>";
	}

	/// <summary>Every team and who is on it, for the hunt's opening.</summary>
	private string TeamsText()
	{
		Dictionary<ulong, int> teams = _ctx.PlayerTeams();

		return string.Join("  ", teams.GroupBy(pair => pair.Value, pair => pair.Key).OrderBy(team => team.Key)
			.Select(team => $"{TeamName(team.Key)} {string.Join(", ", team.Select(NameInLobby))}"));
	}

	private static string NameInLobby(ulong steamId)
	{
		return GameFonts.Printable(ZeepkistNetwork.PlayerList.First(player => player.SteamID == steamId).Username);
	}

	/// <summary>
	///     Who took the level being raced, under the hunt on the server message: the first with the medal in front,
	///     then the rest in order. No line while nobody has it.
	/// </summary>
	private List<string> LevelLines()
	{
		if (_ctx.Settings.ScoresPoints)
		{
			return PointLines();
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
	///     The lines under a hunt for points: who has the level, fastest first with the points their place would score
	///     now, then the players or teams with the most points. No line for what nobody has yet.
	/// </summary>
	private List<string> PointLines()
	{
		List<string> lines = [];
		List<CommunityScore> standings = _ctx.LevelStandings();
		List<string> leaders = PointNames(_standingsCount);

		if (standings.Count > 0)
		{
			lines.Add($"{CommunityMessage.Tinted(_dim, "This level")} {CommunityMessage.MedalSprite(_ctx.LevelGoal)} "
			          + string.Join("  ", ScoredNames(standings.Take(_levelNameCount).ToList(), standings.Count)));
		}

		if (leaders.Count > 0)
		{
			lines.Add($"{CommunityMessage.Tinted(_dim, "Points")} {string.Join("  ", leaders)}");
		}

		return lines;
	}

	/// <summary>"Winner Alice 34", then the rest of the podium. Nothing while nobody scored.</summary>
	private List<string> PodiumLines()
	{
		List<string> podium = PointNames(_podiumCount);

		if (podium.Count == 0)
		{
			return [];
		}

		List<string> lines = [$"{CommunityMessage.Tinted(_dim, "Winner")} {podium[0]}"];

		if (podium.Count > 1)
		{
			lines.Add($"{CommunityMessage.Tinted(_dim, "Then")} {string.Join("  ", podium.Skip(1))}");
		}

		return lines;
	}

	/// <summary>How the hunt ended for the chat: who won, or what the one team took.</summary>
	private string ResultText()
	{
		if (!_ctx.Settings.ScoresPoints)
		{
			return $"the team took <b>{_ctx.TeamScore}</b> of {_ctx.LevelsPlayed} {UiNumbers.Noun(_ctx.LevelsPlayed, "level")}";
		}

		CommunityScore winner = _ctx.Standings(1).FirstOrDefault();
		CommunityTeam team = _ctx.Settings.HasTeams ? _ctx.TeamStandings(1).FirstOrDefault() : null;

		if (team != null)
		{
			return $"{TeamName(team.Number)} wins with <b>{team.Points}</b> points";
		}

		if (winner == null)
		{
			return $"nobody scored in {_ctx.LevelsPlayed} {UiNumbers.Noun(_ctx.LevelsPlayed, "level")}";
		}

		return $"{PlayerName(winner.SteamId, winner.Name)} wins with <b>{winner.Points}</b> points";
	}

	/// <summary>"(place 2 so far)" in a hunt for points, "(3 total)" for one team.</summary>
	private string TakenNote(CommunityScore score)
	{
		if (_ctx.Settings.ScoresPoints)
		{
			return $"(place {_ctx.LevelStandings().IndexOf(score) + 1} so far)";
		}

		return $"({score.Medals} total)";
	}

	/// <summary>"Alice +10  Bob +8": each player and what their place scores among <paramref name="medalists" /> medals.</summary>
	private List<string> ScoredNames(List<CommunityScore> standings, int medalists)
	{
		return standings.Select((score, place) => $"{PlayerName(score.SteamId, GameFonts.Printable(score.Name))} "
		                                          + CommunityMessage.Tinted(_text,
			                                          $"+{_ctx.Settings.PointsFor(place, medalists)}"))
			.ToList();
	}

	/// <summary>The teams with the most points, or without teams the players, each with their points.</summary>
	private List<string> PointNames(int count)
	{
		if (!_ctx.Settings.HasTeams)
		{
			return _ctx.Standings(count).Select(PointName).ToList();
		}

		return _ctx.TeamStandings(count)
			.Select(team => $"{TeamName(team.Number)} {CommunityMessage.Tinted(_text, $"<b>{team.Points}</b>")}").ToList();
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

		if (_ctx.Settings.HasSnipe)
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

	private Dictionary<ulong, int> Firsts()
	{
		return _ctx.Leaders(int.MaxValue).ToDictionary(score => score.SteamId, score => score.Firsts);
	}

	/// <summary>Every player's points, or their team's, for the HUD of the players with the mod.</summary>
	private Dictionary<ulong, int> Points()
	{
		if (_ctx.Settings.HasTeams)
		{
			return _ctx.PlayerTeams().ToDictionary(pair => pair.Key, pair => _ctx.PointsOf(pair.Key));
		}

		return _ctx.Standings(int.MaxValue).ToDictionary(score => score.SteamId, score => score.Points);
	}

	/// <summary>What a player's championship points show: the points, or in a hunt of one team the medals.</summary>
	private int ScoreOf(ulong steamId)
	{
		return _ctx.Settings.ScoresPoints ? _ctx.PointsOf(steamId) : _ctx.MedalsOf(steamId);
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
		LinkTraffic.ThroughServer(true, message);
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

	/// <summary>
	///     Lets the lobby vote a level away with the game's own vote skip, which the server counts. It is only told
	///     again when the votes needed change.
	/// </summary>
	private void FollowVotes()
	{
		if (!Plugin.Instance.MyConfig.EnableVoteSkip.Value)
		{
			return;
		}

		SwitchVotes(_ctx.VotesOpen);

		int percent = VotePercent;

		if (!_ctx.VotesOpen || percent == _votePercent)
		{
			return;
		}

		_votePercent = percent;
		Plugin.Instance.Services.ServerReplies.Expect(ServerReplyFilter.VotesNeededReply);
		SendCommand($"/vs % {percent}");
		Logger.LogInfo($"CommunityBroadcast: A vote skip takes {percent}% of the {ZeepkistNetwork.PlayerList.Count} players.");
	}

	/// <summary>Tells the server whether it takes votes, once each time that changes.</summary>
	private void SwitchVotes(bool open)
	{
		if (open == _votesOpen)
		{
			return;
		}

		_votesOpen = open;
		ExpectVoteReplies(open);
		SendCommand(open ? "/vs on" : "/vs off");
		Logger.LogInfo($"CommunityBroadcast: The vote skip is {(open ? "on" : "off")}.");
	}

	/// <summary>A hunt that held the vote skip off gives it back to the lobby at its end.</summary>
	private void ReopenVotes()
	{
		if (_votesOpen != false || !ZeepkistNetwork.IsMasterClient)
		{
			return;
		}

		SwitchVotes(true);
	}

	private static void ExpectVoteReplies(bool open)
	{
		ServerReplyFilter replies = Plugin.Instance.Services.ServerReplies;

		replies.Expect(open ? ServerReplyFilter.VotesOpenNotice : ServerReplyFilter.VotesClosedNotice);
		replies.Expect(open ? ServerReplyFilter.VotesOpenReply : ServerReplyFilter.VotesClosedReply);
	}

	private static void SendCommand(string command)
	{
		if (!GameStateObserver.IsInOnlineLobby)
		{
			return;
		}

		ChatApi.SendMessage(command);
		LinkTraffic.ThroughServer(true, command);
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
}
