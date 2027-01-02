using System;
using System.Collections.Generic;
using System.Linq;
using AuthorTimeHunting.Commands;
using AuthorTimeHunting.Entities;
using AuthorTimeHunting.Enums;
using AuthorTimeHunting.Gamemodes;
using AuthorTimeHunting.GameUi;
using AuthorTimeHunting.History;
using AuthorTimeHunting.Recap;
using AuthorTimeHunting.RunBar;
using AuthorTimeHunting.Service;
using AuthorTimeHunting.Sound;
using AuthorTimeHunting.Start;
using AuthorTimeHunting.States;
using AuthorTimeHunting.States.Ath;
using AuthorTimeHunting.States.Ath.StateMachine;
using AuthorTimeHunting.Util;
using UnityEngine;
using ZeepkistClient;
using ZeepkistNetworking;
using ZeepSDK.Chat;
using ZeepSDK.Level;
using ZeepSDK.PhotoMode;
using ZeepSDK.Racing;
using Logger = AuthorTimeHunting.Util.Logger;

namespace AuthorTimeHunting.Community;

/// <summary>
///     The local player's part in a Community Medal Hunt, host or client alike: their own attempts and finishes on the
///     hunt's levels, kept as a run of its own, so the race timer, the finish verdict, the Level Summary, the Recap and
///     their sounds work as in singleplayer. The hunt itself comes from its server message, which the host gets too.
/// </summary>
public class CommunityRun : IHuntRun
{
	/// <summary>The last seconds of a countdown that beep once a second.</summary>
	private const int _countdownSeconds = 10;

	/// <summary>How long the note that someone took the level stays, in seconds.</summary>
	private const float _takenNoteSeconds = 3f;

	private const float _skipNoteSeconds = 4f;

	/// <summary>How close to its end a level's time limit is what ended the level.</summary>
	private static readonly TimeSpan _timeUp = TimeSpan.FromSeconds(1);

	/// <summary>How often the hunt is written to disk.</summary>
	private static readonly TimeSpan _keepInterval = TimeSpan.FromSeconds(5);

	/// <summary>The longest gap in the messages of a hunt that still goes on.</summary>
	private static readonly TimeSpan _gapTime = TimeSpan.FromSeconds(10);

	private readonly ClockClicks _clicks;

	private readonly Heartbeat _heartbeat = new();

	/// <summary>The name of everyone seen in the hunt, by Steam id, for a new host to know who has left.</summary>
	private readonly Dictionary<ulong, string> _names = new();

	private readonly ModServices _services;

	/// <summary>The level whose first medal the player was told of, so each is announced once.</summary>
	private Level _announcedLevel;

	private int _brokenBefore;

	/// <summary>Brings up the recap once the hunt is over, or null before that and after it.</summary>
	private RecapCountdown _countdown;

	/// <summary>The level a guest last fetched ahead, so each is asked for once.</summary>
	private string _fetchedUid;

	private int _freeSkipsBefore;

	/// <summary>What time gains had given the hunt as the level started, or null when its host does not say.</summary>
	private double? _gainedBefore;

	/// <summary>What the hunt is called in the history.</summary>
	private string _gamemode;

	private int _goldsBefore;

	/// <summary>Half the hunt's time by the host's rules, or 0 without a clock and once half time was announced.</summary>
	private double _halfTimeMs;

	private DateTime _keptAt;

	/// <summary>The whole second each countdown last beeped on, so each beep sounds once.</summary>
	private int _lastClockBeep = int.MaxValue;

	/// <summary>The hunt's clock last frame. 0 before the first, so nobody who joins late hears of half time.</summary>
	private double _lastClockMs;

	/// <summary>The quarter second of the clock's last minute that ticked last.</summary>
	private int _lastClockTick = int.MaxValue;

	private int _lastSnipeBeep = int.MaxValue;

	/// <summary>The run put aside when the hunt's message went, to carry on with if the hunt comes back.</summary>
	private AthCtx _left;

	/// <summary>
	///     Since when the hunt's message is missed, and whether the player stayed in the lobby without it: then the hunt is over
	///     there.
	/// </summary>
	private DateTime _leftAt;

	/// <summary>The level whose skip was noted, so each sounds once.</summary>
	private Level _leftLevel;

	/// <summary>The number of the hunt's level the player's current one is, and what the lobby had paid as it started.</summary>
	private int _levelNumber;

	/// <summary>The recap of the whole lobby once the hunt is over, or null.</summary>
	private LobbyRecapView _lobby;

	/// <summary>The lobby the run belongs to, or null once the player left it.</summary>
	private string _lobbyId;

	/// <summary>The last message the lobby's medals were noted from, so each is read once.</summary>
	private CommunityMessage _noted;

	/// <summary>Since when the host has the hunt paused, or null while it runs.</summary>
	private DateTime? _pausedSince;

	private int _penaltiesBefore;

	/// <summary>What a skip of the current level costs, as last heard.</summary>
	private int _penaltyMs;

	/// <summary>The hunt ended because its clock ran out, as the host said.</summary>
	private bool _ranOutOfTime;

	/// <summary>The finished run's report, written before its trophies are collected, or null while it runs.</summary>
	private RunReportView _report;

	/// <summary>The level a round has started on, or null between two levels: an attempt runs on it.</summary>
	private string _roundUid;

	/// <summary>The code of the host's rules, or null until a message had it.</summary>
	private string _ruleCode;

	/// <summary>The host's rules out of that code, or null while they are not known.</summary>
	private RunSettings _rules;

	private bool _stayed;

	/// <summary>The player became the lobby's host and takes the hunt over once a level is raced.</summary>
	private bool _takesOver;

	/// <summary>What the lobby did on the levels so far.</summary>
	private LobbyTally _tally = new();

	/// <summary>The team's score as the hunt's message last had it: a rise during a level is the team taking it.</summary>
	private int _teamScore;

	public CommunityRun(ModServices services)
	{
		_services = services;
		_clicks = new ClockClicks(services.Sounds);
		RacingApi.RoundStarted += OnRoundStarted;
		RacingApi.RoundEnded += OnRoundEnded;
		RacingApi.CrossedFinishLine += OnCrossedFinishLine;
		RacingApi.Crashed += OnCrashed;
		RacingApi.WheelBroken += OnWheelBroken;
		GameCats.Hit += OnCatHit;
		PhotoModeApi.PhotoModeEntered += OnPhotoModeEntered;
		PhotoModeApi.PhotoModeExited += OnPhotoModeExited;
		services.Watch.NextAnnounced += services.LevelSummary.RefreshNext;
		services.Votes.Counted += OnVoteCounted;
		ZeepkistNetwork.MasterChanged += OnMasterChanged;
		TickBehaviour.Create(nameof(CommunityRun), Update);
		PickUp(services.LobbySnapshots.Saved);
	}

	/// <summary>The lobby of the hunt the player is out of, or null without one.</summary>
	public string LeftLobbyId => _left == null ? null : _lobbyId;

	/// <summary>Whether the player is out of a hunt they can still go back to.</summary>
	public bool CanReconnect =>
		LeftLobbyId != null && !GameStateObserver.IsInOnlineLobby && !_services.Loading.Visible && !_services.CoversGame &&
		_services.LobbySnapshots.IsFresh;

	/// <summary>What the hunt the player is out of was: "Community Medal Hunt - 7 levels, 4 medals of your own".</summary>
	public string LeftText => $"{_gamemode} - {_left.Levels.Count} levels, {_left.AuthorMedals} medals of your own";

	/// <summary>The hunt this player hosts, which the HUD's controls act on; null when they only race in it.</summary>
	public CommunityController Hunt { get; set; }

	/// <summary>Whether the Hunt Bar shows the votes to skip, in place of the game's own text.</summary>
	public bool ShowsVotes => Ctx != null && !UiSwitch.Hidden && _services.RunOverlay.Footprint != Vector2.zero;

	/// <summary>The player's run in the hunt, or null while the lobby runs none.</summary>
	public AthCtx Ctx { get; private set; }

	public bool IsDriving =>
		Ctx?.CurrentLevel != null && !Ctx.IsOver && GameStateObserver.IsRacing && Ctx.CurrentLevel.LevelUid == LoadedUid;

	/// <summary>The level the game has loaded, or null without one.</summary>
	private static string LoadedUid => LevelApi.CurrentLevel == null ? null : LevelApi.CurrentLevel.UID;

	/// <summary>
	///     Whether ATH takes a line the player typed instead of the server. Where the host only votes, their skip becomes
	///     one; other skips and changes to the votes would go past the hunt's rules.
	/// </summary>
	public bool CatchesTyped(string message)
	{
		TypedSkip typed = SkipCommands.Read(message);

		if (typed == TypedSkip.Vote)
		{
			_services.Votes.NoteOwnVote();
			return false;
		}

		if (typed == TypedSkip.None || Hunt == null || Ctx == null || Ctx.IsOver)
		{
			return false;
		}

		if (typed == TypedSkip.Other && Hunt.RunsVotes)
		{
			FrogNotification.Warn("ATH runs the Vote Skip in this hunt. Press Skip instead", _skipNoteSeconds);
			return true;
		}

		if (!Hunt.SkipsByVote)
		{
			return HoldsHostBack();
		}

		return Hunt.Racing && VotesInstead();
	}

	/// <summary>The player stopped the hunt they host: their run is saved and recapped at once, as in singleplayer.</summary>
	public void Conclude()
	{
		CommunityMessage message = _services.Watch.Message;

		if (Ctx == null || message == null || !message.IsOver)
		{
			return;
		}

		Follow(message);
		EndCountdown();
	}

	public LevelItem Drawn(string levelUid)
	{
		return null;
	}

	/// <summary>The player does not go back to the hunt they are out of.</summary>
	public void EndLeft()
	{
		SaveLeft();
		_lobbyId = null;
	}

	/// <summary>Continue in the pause menu lets the lobby's clock run again, if the player hosts the hunt and paused it.</summary>
	public void EndPause()
	{
		if (Hunt?.Ctx.Paused != true)
		{
			return;
		}

		Hunt.TogglePause();
	}

	/// <summary>Devmode set the host's clock: half time can come again, unless the clock was moved past it.</summary>
	public void FollowSetClock(TimeSpan left)
	{
		_lastClockMs = left.TotalMilliseconds;
		_lastClockBeep = int.MaxValue;
		_halfTimeMs = (_rules?.DurationMs ?? 0) / 2d;
	}

	/// <summary>What the player knows of the hunt, to run it on as its new host. Null when the last host's ATH did not say enough.</summary>
	public CommunityHandover Handover()
	{
		CommunityMessage message = _services.Watch.Message;
		RunSettings rules = message?.RuleCode == null ? null : _services.Gamemodes.ParseCode(message.RuleCode);

		if (rules == null || message.Progress == null)
		{
			Logger.LogWarning(
				$"CommunityRun: The hunt cannot be taken over, its rule code is {message?.RuleCode ?? "unknown"} " +
				$"and its progress {(message?.Progress == null ? "unknown" : "known")}."
			);
			return null;
		}

		if (!rules.RandomPlaylist)
		{
			rules.Playlist = [.. ZeepkistNetwork.CurrentLobby.Playlist];
		}

		return new CommunityHandover
		{
			Rules = rules,
			Message = message,
			Clock = message.Overtime ? TimeSpan.Zero : _services.Watch.Clock,
			Snipe = _services.Watch.Snipe,
			NextLevel = _services.Watch.NextLevel,
			LevelUid = message.LevelNumber == _levelNumber ? Ctx.CurrentLevel?.LevelUid : null,
			Names = _names,
		};
	}

	public RunHudView Hud()
	{
		return RunHudView.FromCommunity(Ctx, _services.Watch, Hunt);
	}

	/// <summary>The host's message names the next level. While it does not yet, the lobby is asked.</summary>
	public NextLevelView Next()
	{
		NextLevelView next = _services.Watch.Message?.Next;

		return next == null ? NextLevelView.From(this) : next.WithRules(Ctx.Settings);
	}

	public void ReopenRecap()
	{
		if (_services.Recap.Visible && !_services.Recap.ShowsPast)
		{
			return;
		}

		_services.Recap.Show(this, Report(), !Ctx.RecapShown, LobbyPage());
		Ctx.RecapShown = true;
	}

	/// <summary>A guest's vote, which the server counts. The host moves the lobby on alone, unless the rules make it a vote too.</summary>
	public void SkipLevel()
	{
		if (Hunt == null || Hunt.SkipsByVote)
		{
			VoteSkip();
			return;
		}

		Hunt.SkipLevel();
	}

	/// <summary>
	///     The level just over with the lobby on it. The clock of the player's own run never runs: the hunt's comes from its
	///     server message.
	/// </summary>
	public LevelSummaryView Summary()
	{
		CommunityMessage message = _services.Watch.Message;

		if (message == null)
		{
			return LevelSummaryView.FromCommunity(Ctx, null, TimeSpan.Zero, _penaltiesBefore, _freeSkipsBefore, null);
		}

		TimeSpan clock = _services.Watch.Clock;
		bool unpaid = Ctx.CurrentLevel?.LobbySkip == LevelStatus.Failed && message.Penalties == _penaltiesBefore;

		if (unpaid)
		{
			clock -= TimeSpan.FromMilliseconds(Ctx.CurrentLevel.PenaltyMs);
		}

		LevelSummaryView view = LevelSummaryView.FromCommunity(
			Ctx,
			message,
			clock,
			_penaltiesBefore,
			_freeSkipsBefore,
			_gainedBefore
		);

		return view?.WithLobby(Lobby(message));
	}

	/// <summary>Stops the lobby's clock or lets it run again. The lobby races on either way.</summary>
	public void TogglePause()
	{
		Hunt?.TogglePause();
	}

	/// <summary>The local player's vote to skip the level, as the game's own chat command.</summary>
	public void VoteSkip()
	{
		Logger.LogInfo("CommunityRun: Voting to skip the level.");
		_services.Votes.NoteOwnVote();
		ChatApi.SendMessage("/voteskip");
	}

	private static bool HasMostMedals(CommunityMessage message)
	{
		ulong player = ZeepkistNetwork.LocalPlayer.SteamID;

		return message.Medals.TryGetValue(player, out int own) &&
		       message.Medals.All(other => other.Key == player || other.Value < own);
	}

	/// <summary>What the History calls the hunt.</summary>
	private static string NameOf(CommunityMessage message)
	{
		if (message.HasTeams)
		{
			return "Team Medal Hunt";
		}

		return message.ScoresPoints ? "Free4All" : "Community Medal Hunt";
	}

	/// <summary>The settings a client can know: the goal and the free skip medal, and no clock of the player's own.</summary>
	private static RunSettings SettingsOf(CommunityMessage message)
	{
		RunSettings settings = new()
		{
			Goal = message.Goal,
			SkipStep = 0,
			DurationMs = 0,
			FreeSkips = 0,
			RandomPlaylist = !message.FixedPlaylist,
		};

		if (message.SkipTime <= 0d)
		{
			return settings;
		}

		settings.SkipStep = Math.Max(0, RunSettings.LadderIndex(message.SkipMedal) - RunSettings.LadderIndex(message.Goal));

		return settings;
	}

	/// <summary>The whole second a countdown has left, 0 once it is through.</summary>
	private static int WholeSeconds(TimeSpan left)
	{
		return (int)Math.Ceiling(Math.Max(0d, left.TotalSeconds));
	}

	/// <summary>
	///     Someone is the first with the level's medal: a horn, and a note with who it is. The player's own medal has
	///     its note already, and the horn only sounds for it when a snipe window opens.
	/// </summary>
	private void AnnounceFirstMedal(CommunityMessage message, Level level)
	{
		if (message.IsOver || _announcedLevel == level)
		{
			return;
		}

		_announcedLevel = level;
		ulong first = message.LevelMedalists[0];

		if (first == ZeepkistNetwork.LocalPlayer.SteamID)
		{
			AnnounceSnipe(message);
			return;
		}

		ZeepkistNetworkPlayer taker = ZeepkistNetwork.PlayerList.FirstOrDefault(player => player.SteamID == first);

		RunMessage.ShowNamed(
			taker?.Username ?? "Someone",
			taker?.chatColor ?? Color.white,
			$"got the {RunSettings.LabelOf(message.Goal)}",
			Color.Style.Status.Alert
		);
		_services.Sounds.SnipeStart();
	}

	private void AnnounceSnipe(CommunityMessage message)
	{
		if (message.Snipe == null || message.Snipe <= TimeSpan.Zero)
		{
			return;
		}

		_services.Sounds.SnipeStart();
	}

	/// <summary>A heart beats through overtime, as in singleplayer.</summary>
	private void BeatHeart(CommunityMessage message)
	{
		if (!message.Overtime || message.IsOver || message.Paused || !GameStateObserver.IsRacing)
		{
			return;
		}

		_heartbeat.Follow(_services.Watch.Clock, _services.Sounds);
	}

	/// <summary>The last ten seconds of the hunt's clock, one beep each, as in singleplayer.</summary>
	private void BeepClock(CommunityMessage message)
	{
		if (message.CountsUp || message.Overtime || message.IsOver || message.Paused)
		{
			return;
		}

		int second = WholeSeconds(_services.Watch.Clock);

		if (second > _countdownSeconds)
		{
			_lastClockBeep = int.MaxValue;
			return;
		}

		if (second <= 0 || second >= _lastClockBeep)
		{
			return;
		}

		_lastClockBeep = second;
		_services.Sounds.LastTenSeconds();
	}

	/// <summary>The last ten seconds of a snipe window, one tick each.</summary>
	private void BeepSnipe()
	{
		TimeSpan? snipe = _services.Watch.Snipe;

		if (snipe == null)
		{
			_lastSnipeBeep = int.MaxValue;
			return;
		}

		int second = WholeSeconds(snipe.Value);

		if (second > _countdownSeconds)
		{
			_lastSnipeBeep = int.MaxValue;
			return;
		}

		if (second <= 0 || second >= _lastSnipeBeep)
		{
			return;
		}

		_lastSnipeBeep = second;
		_services.Sounds.SnipeTick();
	}

	/// <summary>
	///     The last attempt's splits are sealed, the new one is timed, and the last finish goes. It only counts while
	///     the player still hunts the target, as in singleplayer.
	/// </summary>
	private void BeginAttempt(Level level)
	{
		level.SealAttempt();
		level.ResumeTiming();
		Ctx.ForgetFinish();

		if (level.TargetBeaten)
		{
			return;
		}

		level.CountAttempt();
		Logger.LogInfo($"CommunityRun: Attempt {level.Attempt}.");
	}

	/// <summary>
	///     The round started before the hunt's first message came, as on its first level: the level and its attempt
	///     start now, so the timer, the verdict and the sounds work from the first run on. An attempt no round has begun
	///     yet starts with its round.
	/// </summary>
	private void CatchUpLevel(CommunityMessage message)
	{
		LevelScriptableObject loaded = LevelApi.CurrentLevel;

		if (message.IsOver || loaded == null || !GameStateObserver.IsRacing || Ctx.CurrentLevel?.LevelUid == loaded.UID)
		{
			return;
		}

		_services.LevelSummary.Hide();

		if (IsLastLevels(message))
		{
			return;
		}

		StartLevel(message);

		if (_roundUid != loaded.UID)
		{
			return;
		}

		BeginAttempt(Ctx.CurrentLevel);
	}

	/// <summary>The host's hunt ends by itself a while after it is over, and with its message everyone else's. Their recaps stay.</summary>
	private void CloseWhenDue()
	{
		if (Hunt == null || Ctx?.IsClosed != true)
		{
			return;
		}

		AthRequests.Stop();
	}

	/// <summary>The level started before its message came: until the first finish it takes the message's times.</summary>
	private void CorrectTarget(CommunityMessage message)
	{
		Level level = Ctx.CurrentLevel;

		if (level == null || level.PersonalBestTime >= 0 || message.IsOver || level.TargetTime == message.TargetTime ||
		    level.LevelUid != LoadedUid)
		{
			return;
		}

		Ctx.Levels.Remove(level);
		StartLevel(message);
		Ctx.CurrentLevel.CarryAttempts(level.Attempts);
	}

	private void EndCountdown()
	{
		if (_countdown == null)
		{
			return;
		}

		_countdown.End();
		_countdown = null;
		ShowRecap();
	}

	/// <summary>The round is over: a vote that ended it lights up.</summary>
	private void EndVotes(CommunityMessage message)
	{
		bool passed = _services.Votes.EndRound(message == null || MovedOnByRules(message));

		VoteMessage.Withdraw();

		if (!passed)
		{
			return;
		}

		VoteMessage.Passed();
		_services.Sounds.VotePassed();
	}

	private void Fetch(string levelUid, string name, ulong workshopId)
	{
		Logger.LogDebug($"CommunityRun: Fetching '{name}' (UID {levelUid}, workshop {workshopId}) and its picture.");
		_services.WorkshopDownloads.EnsureDownloaded(
			new OnlineZeeplevel { UID = levelUid, Name = name, WorkshopID = workshopId }
		);
	}

	/// <summary>A guest's first level was never the next one, so its picture is fetched as it is raced.</summary>
	private void FetchCurrent()
	{
		ulong workshopId = ZeepkistNetwork.CurrentLobby?.WorkshopID ?? 0UL;

		if (Hunt != null || workshopId == 0UL || Ctx.CurrentLevel.LevelUid == _fetchedUid)
		{
			return;
		}

		Fetch(Ctx.CurrentLevel.LevelUid, Ctx.CurrentLevel.Name, workshopId);
	}

	/// <summary>
	///     A guest's game has no playlist to fetch the next level from, so the host's message names its workshop item:
	///     its picture shows between the levels, and it loads without a wait.
	/// </summary>
	private void FetchNext(CommunityMessage message)
	{
		NextLevelView next = message.Next;

		if (Hunt != null || next == null || next.WorkshopId == 0UL || next.LevelUid == _fetchedUid)
		{
			return;
		}

		_fetchedUid = next.LevelUid;
		Fetch(next.LevelUid, next.Name, next.WorkshopId);
	}

	/// <summary>The hunt is over: the player's part is reported, saved and collected. Nothing for who joined after its end.</summary>
	private void Finish(CommunityMessage message)
	{
		if (Ctx.Levels.Count == 0)
		{
			return;
		}

		_services.LobbySnapshots.Clear();
		_ranOutOfTime = message.RanOutOfTime;
		Ctx.CarriedLobby = HasMostMedals(message);
		Ctx.NewBest = RunArchive.BeatsHistory(Ctx, _ruleCode, _services.History.Records);
		_report = Report();
		NoteTally(message);
		_lobby = new LobbyRecapView(
			message,
			_tally,
			_names,
			_report.Levels.Zip(Ctx.Levels, (row, level) => new LobbyRecapLevel(row, _tally.FirstOn(level))).ToList(),
			_rules?.HasSnipe != false
		);
		RunArchive.SaveLobby(_services, Ctx, _gamemode, _ruleCode, false, _ranOutOfTime);
		_services.Sounds.RunOver();
	}

	/// <summary>What the message says of the level and the hunt: the team taking the level, overtime, the end.</summary>
	private void Follow(CommunityMessage message)
	{
		LearnRules(message);
		FollowValidity(message);
		CorrectTarget(message);
		FollowPause(message);
		FollowTeam(message);
		FollowPrice(message);
		NoteLobby(message);
		FetchNext(message);

		if (message.Overtime && !Ctx.Overtime)
		{
			Ctx.Overtime = true;
			Logger.LogInfo("CommunityRun: Overtime.");
			_services.Sounds.Overtime();
			RunMessage.LastChance();
		}

		if (!message.IsOver || Ctx.IsOver)
		{
			return;
		}

		Ctx.IsOver = true;
		Logger.LogInfo($"CommunityRun: The hunt is over with {message.TeamScore} for the lobby, {message.Result}.");
		Ctx.CurrentLevel?.Stop();
		GameHud.Restore();
		Finish(message);
		SayWhyOver();

		if (Ctx.Levels.Count == 0)
		{
			Ctx.StartClosing();
			return;
		}

		_countdown = new RecapCountdown(Ctx);
	}

	/// <summary>The recap of a hunt that is over, once the player's attempt is through. Only then does the hunt close by itself.</summary>
	private void FollowCountdown()
	{
		if (_countdown == null || (!Ctx.RecapShown && !_countdown.Tick()))
		{
			return;
		}

		EndCountdown();
		Ctx.StartClosing();
	}

	/// <summary>
	///     Outside its lobby the run put aside waits for a way back. It is over once the player goes somewhere else, or when it has
	///     waited too long.
	/// </summary>
	private void FollowLeft()
	{
		if (_lobbyId == null)
		{
			return;
		}

		if (GameStateObserver.LobbyId == _lobbyId)
		{
			_stayed = DateTime.Now - _leftAt > _gapTime;
			return;
		}

		_services.Recap.HideLobby();

		bool movedOn = GameStateObserver.IsInOnlineLobby || _services.SoloRun != null;

		if (_left != null && !_stayed && !movedOn && _services.LobbySnapshots.IsFresh)
		{
			// Back in the lobby, the message gets its time to come again.
			_leftAt = DateTime.Now;
			return;
		}

		EndLeft();
	}

	/// <summary>The host's pause is everyone's break. It counts once the clock runs again or the hunt is over.</summary>
	private void FollowPause(CommunityMessage message)
	{
		if (message.Paused)
		{
			_pausedSince ??= DateTime.UtcNow;
			return;
		}

		if (_pausedSince == null)
		{
			return;
		}

		Ctx.NoteBreak((DateTime.UtcNow - _pausedSince.Value).TotalSeconds);
		_pausedSince = null;
	}

	/// <summary>
	///     The host's message tells that a level was left and what it cost: more penalties or consolation skips than as
	///     the level started, fewer free skips, or one more broken level. Until then the price is remembered.
	/// </summary>
	private void FollowPrice(CommunityMessage message)
	{
		if (Ctx.CurrentLevel == null || (message.IsOver && message.LevelNumber == 0))
		{
			return;
		}

		if (message.Progress?.Broken > _brokenBefore)
		{
			NoteBroken();
			return;
		}

		SkipKind paid = PaidSkip(message);

		if (paid != SkipKind.None)
		{
			NoteSkip(paid);
			return;
		}

		_penaltyMs = message.PenaltyMs;
	}

	/// <summary>A level the team took counts as the player's too - not in a hunt for points, where the lobby is no team.</summary>
	private void FollowTeam(CommunityMessage message)
	{
		if (message.TeamScore > _teamScore && Ctx.CurrentLevel != null && !message.ScoresPoints)
		{
			Ctx.CurrentLevel.TakenByTeam = true;
			Logger.LogInfo($"CommunityRun: The team took '{Ctx.CurrentLevel.Name}', {message.TeamScore} in all.");
		}

		_teamScore = message.TeamScore;
	}

	/// <summary>The host's ATH found a level in the hunt that is none of its own: nobody earns trophies in it.</summary>
	private void FollowValidity(CommunityMessage message)
	{
		if (!message.Invalid || Ctx.Invalid || Ctx.IsOver)
		{
			return;
		}

		Ctx.Invalid = true;
		Logger.LogWarning("CommunityRun: The host's hunt is invalid, it earns no trophies.");
		FrogNotification.Error(AthController.InvalidNote, AthController.InvalidNoteSeconds);
	}

	/// <summary>The votes go off the Hunt Bar once the server or the rules drop them.</summary>
	private void FollowVotes(CommunityMessage message)
	{
		if (message.VotesClosed)
		{
			_services.Votes.Forget();
		}

		if (_services.Votes.Running)
		{
			return;
		}

		VoteMessage.Withdraw();
	}

	/// <summary>What the lobby did on the level before. A level started once more with other times keeps it.</summary>
	private void ForgetLastLevel(CommunityMessage message)
	{
		if (message.LevelNumber == _levelNumber)
		{
			return;
		}

		_services.Votes.Forget();
		_services.Finishes.NewLevel();
		_services.Snipes.NewLevel();
	}

	/// <summary>Whether the message is about the hunt put aside: the same lobby, with no fewer medals and on no earlier level.</summary>
	private bool GoesOn(CommunityMessage message)
	{
		return _left != null && _lobbyId == GameStateObserver.LobbyId && message.TeamScore >= _teamScore &&
		       (_teamScore > 0 || (_levelNumber > 0 && message.LevelNumber >= _levelNumber)) &&
		       (_ruleCode == null || message.RuleCode == null || message.RuleCode == _ruleCode);
	}

	/// <summary>Whether the rules stop the skip the host typed, as in a snipe. One they allow is no vote that passed.</summary>
	private bool HoldsHostBack()
	{
		if (Hunt.Racing && !Hunt.MaySkip)
		{
			FrogNotification.Warn("The rules of this hunt allow no skip during a snipe", _skipNoteSeconds);
			return true;
		}

		_services.Votes.Forget();

		return false;
	}

	/// <summary>Whether the message is still about the level before: the host's ATH has not started the one just loaded.</summary>
	private bool IsLastLevels(CommunityMessage message)
	{
		return Ctx.CurrentLevel != null && message.LevelNumber > 0 && message.LevelNumber == _levelNumber;
	}

	/// <summary>Whether the message belongs to another hunt than the player's run: the old one was over, or the score fell.</summary>
	private bool IsNewHunt(CommunityMessage message)
	{
		return Ctx != null && !message.IsOver && (Ctx.IsOver || message.TeamScore < _teamScore);
	}

	/// <summary>
	///     A hunt message appeared: the player's run starts, or goes on where a gap in the messages cut it off -
	///     unless a singleplayer run already has the timer.
	/// </summary>
	private bool Join(CommunityMessage message)
	{
		if (_services.SoloRun != null)
		{
			return false;
		}

		bool goesOn = GoesOn(message);

		if (!goesOn)
		{
			SaveLeft();
			_ruleCode = null;
			_rules = null;
			_levelNumber = 0;
			_halfTimeMs = 0d;
			_names.Clear();
			_tally = new LobbyTally();
			_services.Recap.HideLobby();
			_services.FadeInHud();
		}

		if (_rules == null)
		{
			// A hunt picked up from disk learns its rules from the host once more.
			_ruleCode = null;
		}

		Ctx = goesOn ? _left : new AthCtx(SettingsOf(message)) { LobbyMovesOn = true, Cheated = Developer.Developer.TestLevels };
		_left = null;
		_report = null;
		_lobby = null;
		_noted = null;
		_ranOutOfTime = false;
		_pausedSince = null;
		_lobbyId = GameStateObserver.LobbyId;
		_gamemode = NameOf(message);
		_teamScore = message.TeamScore;
		_lastClockMs = 0d;
		_lastClockBeep = int.MaxValue;
		_lastSnipeBeep = int.MaxValue;
		_services.ShowHunt(this);
		Logger.LogInfo(
			$"CommunityRun: {(goesOn ? "Back in" : "Joined")} a {_gamemode} for {message.Goal} " +
			$"{(Hunt == null ? "as a guest" : "as the host")}, the lobby has {message.TeamScore} so far, " +
			$"{ZeepkistNetwork.PlayerList.Count} players, {Ctx.Levels.Count} levels played."
		);

		return true;
	}

	/// <summary>Writes the hunt to disk every few seconds, so even a crash leaves little of it behind.</summary>
	private void Keep()
	{
		if (Ctx.IsOver || Ctx.Levels.Count == 0 || DateTime.Now - _keptAt < _keepInterval)
		{
			return;
		}

		Write(Ctx);
	}

	/// <summary>The host's rule code tells which levels the hunt draws, which some trophies ask for.</summary>
	private void LearnRules(CommunityMessage message)
	{
		if (string.IsNullOrEmpty(message.RuleCode) || message.RuleCode == _ruleCode)
		{
			return;
		}

		_ruleCode = message.RuleCode;
		RunSettings rules = _services.Gamemodes.ParseCode(_ruleCode);

		if (rules == null)
		{
			Logger.LogWarning($"CommunityRun: The host's rule code {_ruleCode} is none of this version.");
			return;
		}

		_rules = rules;
		Ctx.Settings.Pool = rules.Pool;
		Ctx.Settings.FreeSkips = rules.SkipsCost ? rules.FreeSkips : 0;
		_halfTimeMs = rules.DurationMs / 2d;
	}

	/// <summary>
	///     The hunt is gone, and the timer goes back to the game. A run that was not over is put aside, in case only
	///     the message was missing.
	/// </summary>
	private void Leave(string reason)
	{
		if (Ctx == null)
		{
			return;
		}

		Logger.LogInfo(
			$"CommunityRun: {reason}, left the hunt after {Ctx.Levels.Count} levels with {Ctx.AuthorMedals} own medals."
		);
		_left = Ctx.IsOver ? null : Ctx;
		_leftAt = DateTime.Now;
		_stayed = false;

		if (_left?.Levels.Count > 0)
		{
			Write(_left);
		}

		EndCountdown();
		Ctx = null;
		_takesOver = false;
		_services.LevelSummary.Hide();

		if (_services.SoloRun != null)
		{
			return;
		}

		_services.ShowHunt(null);
		GameHud.Restore();
	}

	private LobbyLevelView Lobby(CommunityMessage message)
	{
		Level level = Ctx.CurrentLevel;

		return new LobbyLevelView(
			ZeepkistNetwork.PlayerList.Select(player => RowOf(player, message, level)),
			level.TargetTime,
			_rules,
			level.LevelBroken
		);
	}

	/// <summary>The recap's page of the whole lobby, or null for a player who was alone.</summary>
	private LobbyRecapView LobbyPage()
	{
		return _lobby?.Players.Count > 1 ? _lobby : null;
	}

	/// <summary>Every frame, as each level brings a new game HUD, also for someone who only watches.</summary>
	private void MakeRoom()
	{
		if (Ctx.IsOver)
		{
			return;
		}

		GameHud.MakeRoom();
	}

	/// <summary>
	///     Whether the hunt itself moves the lobby on. Its host knows; for a guest it is a level written off or already
	///     paid for, a quota that is reached, or a countdown at its end.
	/// </summary>
	private bool MovedOnByRules(CommunityMessage message)
	{
		if (Hunt != null)
		{
			return !Hunt.Racing;
		}

		bool quota = message.QuotaNeed > 0 && message.LevelMedalists.Count >= message.QuotaNeed;
		bool timeUp = _services.Watch.NextLevel <= _timeUp || _lastSnipeBeep <= 1;

		return quota || timeUp || message.IsOver || _leftLevel == Ctx.CurrentLevel;
	}

	/// <summary>
	///     The host wrote the level off. The round may have ended before word of it came, with the level taken for a
	///     normal skip: that is undone, also on a Level Summary already open.
	/// </summary>
	private void NoteBroken()
	{
		Level level = Ctx.CurrentLevel;

		if (level.LevelBroken)
		{
			return;
		}

		_leftLevel = level;
		level.MarkBroken("Marked by host");
		_services.BrokenLevels.Add(level);
		level.LeftBy = SkipKind.Broken;
		level.LobbySkip = LevelStatus.Unknown;
		level.PenaltyMs = -1;
		Logger.LogInfo($"CommunityRun: The host wrote '{level.Name}' off as broken.");
		RunMessage.Show("Broken Skip", Color.Style.Skip.Broken);

		if (!_services.LevelSummary.Visible)
		{
			return;
		}

		_services.LevelSummary.Show(this);
	}

	/// <summary>What the hunt's clock had left as the player took the target, for a comeback.</summary>
	private void NoteClock(Level level)
	{
		CommunityMessage message = _services.Watch.Message;

		if (message == null || message.CountsUp || message.Overtime || message.IsOver)
		{
			return;
		}

		level.ClockAtTargetMs = (int)_services.Watch.Clock.TotalMilliseconds;
	}

	/// <summary>Half of the hunt's time is gone, once a hunt, as in singleplayer.</summary>
	private void NoteHalfTime(CommunityMessage message)
	{
		bool counts = !message.CountsUp && !message.Overtime && !message.IsOver && !message.Paused;

		if (!counts || _halfTimeMs <= 0d)
		{
			return;
		}

		double before = _lastClockMs;

		_lastClockMs = _services.Watch.Clock.TotalMilliseconds;

		if (before <= _halfTimeMs || _lastClockMs > _halfTimeMs)
		{
			return;
		}

		_halfTimeMs = 0d;
		_services.Sounds.HalfTime();
		RunMessage.HalfTime();
	}

	/// <summary>Who else is on the level and who has its medal, for the multiplayer trophies.</summary>
	private void NoteLobby(CommunityMessage message)
	{
		Level level = Ctx.CurrentLevel;

		if (message == _noted || level == null || level.LevelUid != LoadedUid)
		{
			return;
		}

		_noted = message;

		foreach (ZeepkistNetworkPlayer player in ZeepkistNetwork.PlayerList)
		{
			_names[player.SteamID] = player.Username;
		}

		List<ulong> lobby = ZeepkistNetwork.PlayerList.Select(player => player.SteamID).ToList();
		level.LobbySize = Math.Max(level.LobbySize, lobby.Count);
		_services.Snipes.Follow(message.LevelMedalists, _services.Watch.Snipe);

		if (message.LevelMedalists.Count == 0)
		{
			return;
		}

		level.MedalPlace = message.LevelMedalists.ToList().IndexOf(ZeepkistNetwork.LocalPlayer.SteamID) + 1;
		level.TakenByAll |= lobby.All(message.LevelMedalists.Contains);
		AnnounceFirstMedal(message, level);
	}

	/// <summary>The lobby left the level: what it cost, with the sound and the note of a singleplayer skip, once a level.</summary>
	private void NoteSkip(SkipKind kind)
	{
		Level level = Ctx.CurrentLevel;

		if (_leftLevel == level)
		{
			return;
		}

		_leftLevel = level;
		level.LeftBy = kind;
		Logger.LogInfo($"CommunityRun: The lobby left '{level.Name}', it cost {kind}.");

		switch (kind)
		{
			case SkipKind.Author:
				_services.Sounds.TargetSkip();
				break;
			case SkipKind.Penalty:
				level.LobbySkip = LevelStatus.Failed;
				level.PenaltyMs = _penaltyMs;
				RunMessage.Show("Penalty Skip", Color.Style.Skip.Penalty);
				_services.Sounds.PenaltySkip();
				break;
			case SkipKind.Gold:
				RunMessage.Show("Consolation Skip", MedalColours.Of(Ctx.Settings.SkipMedal));
				_services.Sounds.FreeSkip();
				break;
			default:
				level.LobbySkip = LevelStatus.Free;
				RunMessage.Show(
					kind == SkipKind.FreeSkip ? "Free Skip" : "Skipped",
					kind == SkipKind.FreeSkip ? Color.Style.Skip.Free : Color.Style.Status.Positive
				);
				_services.Sounds.FreeSkip();
				break;
		}
	}

	/// <summary>Takes in what the lobby did on the current level, once it is over or the hunt is.</summary>
	private void NoteTally(CommunityMessage message)
	{
		if (Ctx.CurrentLevel == null)
		{
			return;
		}

		_tally.Note(Ctx.CurrentLevel, Lobby(message).Rows);
	}

	private void OnCatHit()
	{
		Ctx?.CurrentLevel?.RegisterCatHit();
	}

	private void OnCrashed(CrashReason reason)
	{
		Ctx?.CurrentLevel?.RegisterCrash();
	}

	/// <summary>A finish with every checkpoint is booked like a singleplayer one; the timer then shows its verdict.</summary>
	private void OnCrossedFinishLine(float time)
	{
		if (Ctx?.CurrentLevel == null || Ctx.IsOver)
		{
			return;
		}

		Level level = Ctx.CurrentLevel;

		if (!GameStateObserver.AllCheckpointsPassed)
		{
			level.NoteInvalidFinish(GameStateObserver.CheckpointCount);
			Ctx.NoteInvalidFinish(time, GameStateObserver.CheckpointsLeft);
			return;
		}

		bool hadTarget = level.TargetBeaten;

		level.PauseTiming();
		level.NoteFinish(time, GameStateObserver.WheelsLeft);
		Ctx.RecordFinish(time);
		_services.Finishes.NoteFinish(ZeepkistNetwork.LocalPlayer.SteamID);

		if (Ctx.LastRunNewMedal != null)
		{
			RunMessage.MedalTaken(Ctx.LastRunNewMedal.Value);
		}

		if (hadTarget)
		{
			level.NoteLaterFinish();
			return;
		}

		if (!level.TargetBeaten)
		{
			return;
		}

		NoteClock(level);
	}

	private void OnMasterChanged(ZeepkistNetworkPlayer host)
	{
		_takesOver = host.IsLocal && Ctx != null && Hunt == null;

		if (Ctx == null)
		{
			return;
		}

		Logger.LogInfo($"CommunityRun: {host.Username} is the lobby's host now{(_takesOver ? ", taking the hunt over" : "")}.");
	}

	/// <summary>Time in photo mode counts outside a pause, as in singleplayer.</summary>
	private void OnPhotoModeEntered()
	{
		if (_pausedSince != null)
		{
			return;
		}

		Ctx?.EnterPhotoMode();
	}

	private void OnPhotoModeExited()
	{
		Ctx?.ExitPhotoMode();
	}

	/// <summary>
	///     The level is over for the lobby: what it came to, on the Level Summary. After the game's own skip or a vote
	///     the host has not priced it yet, but the last message says what leaving it costs.
	/// </summary>
	private void OnRoundEnded()
	{
		_roundUid = null;

		if (Ctx?.CurrentLevel == null || Ctx.IsOver)
		{
			return;
		}

		CommunityMessage message = _services.Watch.Message;

		EndVotes(message);

		if (message != null)
		{
			FollowPrice(message);
			NoteSkip(message.NextSkip);
			NoteTally(message);
		}

		Ctx.CurrentLevel.Stop();
		Logger.LogInfo(
			$"CommunityRun: The round is over, '{Ctx.CurrentLevel.Name}' counts as {Ctx.CurrentLevel.Status}, " +
			$"up next: {Next()?.Name ?? "not known"}."
		);
		_services.LevelSummary.Show(this);
	}

	/// <summary>
	///     Every round start is an attempt, until the hunt is over. On a level the run does not have yet, the level comes
	///     first. A respawn still on its way as the level ended starts no round.
	/// </summary>
	private void OnRoundStarted()
	{
		if (GameStateObserver.LobbyState != ZeepkistLobbyState.Racing)
		{
			Logger.LogDebug("CommunityRun: A respawn came through after the level's end.");
			return;
		}

		_roundUid = LoadedUid;

		CommunityMessage message = _services.Watch.Message;

		if (Ctx == null || message == null || LevelApi.CurrentLevel == null)
		{
			return;
		}

		_services.LevelSummary.Hide();

		if (Ctx.IsOver)
		{
			return;
		}

		bool started = Ctx.CurrentLevel != null && Ctx.CurrentLevel.LevelUid == LevelApi.CurrentLevel.UID;

		if (!started && IsLastLevels(message))
		{
			return;
		}

		if (!started)
		{
			StartLevel(message);
		}

		BeginAttempt(Ctx.CurrentLevel);
	}

	private void OnVoteCounted()
	{
		if (Ctx == null || Ctx.IsOver)
		{
			return;
		}

		VoteMessage.Count(_services.Votes.Cast, _services.Votes.Needed);
		_services.Sounds.VoteCast();
	}

	private void OnWheelBroken()
	{
		Ctx?.CurrentLevel?.RegisterWheelLost();
	}

	private SkipKind PaidSkip(CommunityMessage message)
	{
		if (message.Penalties > _penaltiesBefore)
		{
			return SkipKind.Penalty;
		}

		if (message.FreeSkips < _freeSkipsBefore)
		{
			return SkipKind.FreeSkip;
		}

		return message.Golds > _goldsBefore ? SkipKind.Gold : SkipKind.None;
	}

	/// <summary>A hunt the game was closed or crashed in waits like one the player just left.</summary>
	private void PickUp(LobbySnapshot saved)
	{
		if (saved?.Run == null)
		{
			return;
		}

		_left = new AthCtx(saved.Run) { LobbyMovesOn = true };

		if (_left.ResumedLevel != null)
		{
			_left.Levels.Add(_left.ResumedLevel);
		}

		_left.CurrentLevel = _left.Levels.LastOrDefault();
		_left.CurrentLevel?.ReopenShared();
		_lobbyId = saved.LobbyId;
		_gamemode = saved.Gamemode;
		_ruleCode = saved.RuleCode;
		_teamScore = saved.TeamScore;
		_levelNumber = saved.LevelNumber;
		Logger.LogInfo($"CommunityRun: A {_gamemode} of {_left.Levels.Count} levels waits for a way back.");
	}

	private RunReportView Report()
	{
		return _report ?? RunReportView.From(Ctx, RunArchive.PlayerName())
			.WithEnding(_ranOutOfTime)
			.WithRules(_gamemode, null, false, null);
	}

	private LobbyRow RowOf(ZeepkistNetworkPlayer player, CommunityMessage message, Level level)
	{
		float best = Math.Max(0f, player.CurrentResult?.Time ?? 0f);
		int finishes = _services.Finishes.CountOf(player.SteamID);
		bool hasTarget = message.LevelMedalists.Contains(player.SteamID) ||
		                 (best > 0f && level.MedalFor(best) == LevelStatus.Target);

		return new LobbyRow
		{
			SteamId = player.SteamID,
			Name = player.GetTaggedUsername(),
			NameColour = player.IsLocal ? PlayerManager.Instance.GetChatColor() : player.chatColor,
			IsLocal = player.IsLocal,
			Best = best,
			Medal = best > 0f ? level.FastestMedal(best) : null,
			HasTarget = hasTarget,
			IsFirst = message.LevelMedalists.FirstOrDefault() == player.SteamID,
			SnipeLeft = _services.Snipes.LeftOf(player.SteamID),
			Finishes = best > 0f ? Math.Max(1, finishes) : 0,
		};
	}

	/// <summary>The run put aside goes into the history as aborted.</summary>
	private void SaveLeft()
	{
		if (_left == null)
		{
			return;
		}

		_services.LobbySnapshots.Clear();
		_left.NewBest = RunArchive.BeatsHistory(_left, _ruleCode, _services.History.Records);

		int known = _services.Trophies.Records.Count;
		bool saved = RunArchive.SaveLobby(_services, _left, _gamemode, _ruleCode, true, false);

		_left = null;

		if (!saved)
		{
			return;
		}

		RunArchive.AnnounceSaved(_services, known);
	}

	/// <summary>The clock ran out with overtime on, and it did not come: nobody's attempt could take the target any more.</summary>
	private void SayWhyOver()
	{
		if (!_ranOutOfTime || !Ctx.Settings.Overtime || Ctx.Overtime)
		{
			return;
		}

		RunMessage.TooLate();
	}

	/// <summary>The recap, with the whole lobby as its first page unless the player was alone.</summary>
	private void ShowRecap()
	{
		if (Ctx.RecapShown || Ctx.Levels.Count == 0)
		{
			return;
		}

		Logger.LogInfo($"CommunityRun: Showing the recap of {Ctx.Levels.Count} levels with {Ctx.AuthorMedals} own medals.");
		Ctx.RecapShown = true;
		_services.LevelSummary.Hide();

		_services.Recap.Show(this, Report(), true, LobbyPage());
	}

	private void StartLevel(CommunityMessage message)
	{
		ForgetLastLevel(message);
		_levelNumber = message.LevelNumber;
		_penaltiesBefore = message.Penalties;
		_freeSkipsBefore = message.FreeSkips;
		_goldsBefore = message.Golds;
		_gainedBefore = LevelSummaryView.GainedBy(message);
		_brokenBefore = message.Progress?.Broken ?? 0;
		_penaltyMs = message.PenaltyMs;
		Ctx.StartSharedLevel(LevelApi.CurrentLevel, message.TargetTime, message.SkipTime);
		_ = _services.GraphQL.LoadBoardAsync(Ctx.CurrentLevel);
		FetchCurrent();
	}

	/// <summary>
	///     The player is the host now, so their ATH runs the hunt on: once a level is raced, as between two levels
	///     nobody can tell which one the lobby is on.
	/// </summary>
	private void TakeOver(CommunityMessage message)
	{
		if (!_takesOver || !GameStateObserver.IsRacing || LevelApi.CurrentLevel == null)
		{
			return;
		}

		_takesOver = false;

		if (message.IsOver)
		{
			return;
		}

		AthRequests.TakeOverCommunity();
	}

	/// <summary>The last minute of the hunt's clock ticks, louder the less is left, as in singleplayer.</summary>
	private void TickClock(CommunityMessage message)
	{
		if (message.CountsUp || message.Overtime || message.IsOver || message.Paused || !GameStateObserver.IsRacing)
		{
			return;
		}

		int quarter = (int)Math.Ceiling(_services.Watch.Clock.TotalSeconds * 4d);

		if (quarter <= 0 || quarter > AthCtx.ClockworkQuarters || quarter == _lastClockTick)
		{
			return;
		}

		_lastClockTick = quarter;
		_services.Sounds.LastMinuteTick(quarter % 4 == 0, 1f - (float)quarter / AthCtx.ClockworkQuarters);
	}

	/// <summary>The attempt being driven: its checkpoints for the Splits, and until its finish how it is driven, for the trophies.</summary>
	private void TrackAttempt()
	{
		if (!IsDriving)
		{
			return;
		}

		Ctx.CurrentLevel.TrackSplits(GameStateObserver.CurrentSplits);
		Ctx.CurrentLevel.NoteCheckpoints(GameStateObserver.CheckpointCount);

		if (Ctx.LastRunTime >= 0)
		{
			return;
		}

		Ctx.CurrentLevel.TrackDriving(GameStateObserver.CurrentDriving, Time.deltaTime);
	}

	private void Update()
	{
		CommunityMessage message = _services.Watch.Message;

		if (message == null)
		{
			Leave("The hunt's server message is gone");
			FollowLeft();
			return;
		}

		if (IsNewHunt(message))
		{
			Leave("The host started a new hunt");
		}

		if (Ctx == null && !Join(message))
		{
			return;
		}

		Follow(message);
		FollowCountdown();
		CatchUpLevel(message);
		TrackAttempt();
		CloseWhenDue();
		BeepClock(message);
		TickClock(message);
		_clicks.Tick(GameStateObserver.IsRacing && !message.Paused && !message.IsOver, message.Paused);
		BeatHeart(message);
		NoteHalfTime(message);
		BeepSnipe();
		FollowVotes(message);
		TakeOver(message);
		MakeRoom();
		Keep();

		if (!IsDriving)
		{
			return;
		}

		AutoRespawn.Check(Ctx);
	}

	/// <summary>The host's typed skip as a vote, or why there is none right now.</summary>
	private bool VotesInstead()
	{
		if (_services.Watch.Message?.VotesClosed == true)
		{
			FrogNotification.Warn("Nobody can skip this level right now", _skipNoteSeconds);
			return true;
		}

		VoteSkip();

		return true;
	}

	private void Write(AthCtx ctx)
	{
		_keptAt = DateTime.Now;
		_services.LobbySnapshots.Keep(
			new LobbySnapshot
			{
				LobbyId = _lobbyId,
				Gamemode = _gamemode,
				RuleCode = _ruleCode,
				TeamScore = _teamScore,
				LevelNumber = _levelNumber,
				Run = RunSnapshotService.Build(ctx, null),
			}
		);
	}
}
