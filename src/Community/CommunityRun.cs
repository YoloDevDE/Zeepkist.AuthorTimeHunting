using System;
using System.Collections.Generic;
using System.Linq;
using AuthorTimeHunting.Entities;
using AuthorTimeHunting.Gamemodes;
using AuthorTimeHunting.History;
using AuthorTimeHunting.Recap;
using AuthorTimeHunting.RunBar;
using AuthorTimeHunting.Service;
using AuthorTimeHunting.Start;
using AuthorTimeHunting.States;
using AuthorTimeHunting.States.Ath;
using AuthorTimeHunting.States.Ath.StateMachine;
using AuthorTimeHunting.Util;
using UnityEngine;
using ZeepkistClient;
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

	private readonly ModServices _services;

	/// <summary>The level whose first medal the player was told of, so each is announced once.</summary>
	private Level _announcedLevel;

	/// <summary>What the hunt is called in the history.</summary>
	private string _gamemode;

	/// <summary>Half the hunt's time by the host's rules, or 0 without a clock and once half time was announced.</summary>
	private double _halfTimeMs;

	/// <summary>The whole second each countdown last beeped on, so each beep sounds once.</summary>
	private int _lastClockBeep = int.MaxValue;

	/// <summary>The hunt's clock last frame. 0 before the first, so nobody who joins late hears of half time.</summary>
	private double _lastClockMs;

	private int _lastSnipeBeep = int.MaxValue;

	/// <summary>The run put aside when the hunt's message went, to carry on with if the hunt comes back.</summary>
	private AthCtx _left;

	/// <summary>The lobby the run belongs to.</summary>
	private string _lobbyId;

	/// <summary>The last message the lobby's medals were noted from, so each is read once.</summary>
	private CommunityMessage _noted;

	/// <summary>Since when the host has the hunt paused, or null while it runs.</summary>
	private DateTime? _pausedSince;

	/// <summary>The finished run's report, written before its trophies are collected, or null while it runs.</summary>
	private RunReportView _report;

	/// <summary>The code of the host's rules, or null until a message had it.</summary>
	private string _ruleCode;

	/// <summary>The team's score as the hunt's message last had it: a rise during a level is the team taking it.</summary>
	private int _teamScore;

	public CommunityRun(ModServices services)
	{
		_services = services;
		RacingApi.RoundStarted += OnRoundStarted;
		RacingApi.RoundEnded += OnRoundEnded;
		RacingApi.CrossedFinishLine += OnCrossedFinishLine;
		RacingApi.Crashed += OnCrashed;
		RacingApi.WheelBroken += OnWheelBroken;
		PhotoModeApi.PhotoModeEntered += OnPhotoModeEntered;
		PhotoModeApi.PhotoModeExited += OnPhotoModeExited;
		services.Watch.NextAnnounced += services.LevelSummary.RefreshNext;
		TickBehaviour.Create(nameof(CommunityRun), Update);
	}

	/// <summary>The hunt this player hosts, which the HUD's controls act on; null when they only race in it.</summary>
	public CommunityController Hunt { get; set; }

	/// <summary>The player's run in the hunt, or null while the lobby runs none.</summary>
	public AthCtx Ctx { get; private set; }

	public bool IsDriving => Ctx?.CurrentLevel != null && !Ctx.IsOver && GameStateObserver.IsRacing;

	public LevelItem Drawn(string levelUid)
	{
		return null;
	}

	public RunHudView Hud()
	{
		return RunHudView.FromCommunity(Ctx, _services.Watch, Hunt);
	}

	/// <summary>The clock of the player's own run never runs: the hunt's comes from its server message.</summary>
	public LevelSummaryView Summary()
	{
		CommunityMessage message = _services.Watch.Message;

		return LevelSummaryView.FromCommunity(Ctx, message, message == null ? TimeSpan.Zero : _services.Watch.Clock);
	}

	/// <summary>The host's message names the next level. One from an older ATH does not, so the lobby is asked.</summary>
	public NextLevelView Next()
	{
		NextLevelView next = _services.Watch.Message?.Next;

		return next == null ? NextLevelView.From(this) : next.WithRules(Ctx.Settings);
	}

	/// <summary>The host moves the lobby on. A guest votes for it, and the server counts the votes.</summary>
	public void SkipLevel()
	{
		if (Hunt == null)
		{
			VoteSkip();
			return;
		}

		Hunt.SkipLevel();
	}

	/// <summary>Stops the lobby's clock or lets it run again. The lobby races on either way.</summary>
	public void TogglePause()
	{
		Hunt?.TogglePause();
	}

	public void ShowReport()
	{
		_services.Recap.Hide();
		_services.Menu.ShowRecap(Report());
		Ctx.RecapShown = true;
	}

	/// <summary>The local player's vote to skip the level, as the game's own chat command.</summary>
	public static void VoteSkip()
	{
		Logger.LogInfo("CommunityRun: Voting to skip the level.");
		ChatApi.SendMessage("/voteskip");
	}

	/// <summary>The settings a client can know: the goal and the free skip medal, and no clock of the player's own.</summary>
	private static RunSettings SettingsOf(CommunityMessage message)
	{
		RunSettings settings = new()
		{
			Goal = message.Goal, SkipStep = 0, DurationMs = 0, RandomPlaylist = !message.FixedPlaylist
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

	private RunReportView Report()
	{
		return _report ?? RunReportView.From(Ctx, RunArchive.PlayerName()).WithRules(_gamemode, null, false, null);
	}

	private void Update()
	{
		CommunityMessage message = _services.Watch.Message;

		if (message == null)
		{
			Leave("The hunt's server message is gone");
			SaveLeftBehind();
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
		CatchUpLevel(message);
		TrackAttempt();
		BeepClock(message);
		NoteHalfTime(message);
		BeepSnipe();

		if (!IsDriving)
		{
			return;
		}

		AutoRespawn.Check(Ctx);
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

		bool goesOn = _left != null && _teamScore > 0 && message.TeamScore >= _teamScore;

		if (!goesOn)
		{
			SaveLeft();
			_ruleCode = null;
			_halfTimeMs = 0d;
		}

		Ctx = goesOn ? _left : new AthCtx(SettingsOf(message)) { LobbyMovesOn = true };
		_left = null;
		_report = null;
		_noted = null;
		_pausedSince = null;
		_lobbyId = GameStateObserver.LobbyId;
		_gamemode = message.Free4All ? "Free4All" : "Community Medal Hunt";
		_teamScore = message.TeamScore;
		_lastClockMs = 0d;
		_lastClockBeep = int.MaxValue;
		_lastSnipeBeep = int.MaxValue;
		_services.ShowHunt(this);
		Logger.LogInfo($"CommunityRun: {(goesOn ? "Back in" : "Joined")} a {_gamemode} for {message.Goal} "
		               + $"{(Hunt == null ? "as a guest" : "as the host")}, the lobby has {message.TeamScore} so far, "
		               + $"{ZeepkistNetwork.PlayerList.Count} players, {Ctx.Levels.Count} levels played.");

		return true;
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
			$"CommunityRun: {reason}, left the hunt after {Ctx.Levels.Count} levels with {Ctx.AuthorMedals} own medals.");
		_left = Ctx.IsOver ? null : Ctx;
		Ctx = null;
		_services.LevelSummary.Hide();

		if (_services.SoloRun == null)
		{
			_services.ShowHunt(null);
		}
	}

	/// <summary>The player left the lobby: the run put aside will not go on.</summary>
	private void SaveLeftBehind()
	{
		if (GameStateObserver.LobbyId == _lobbyId)
		{
			return;
		}

		SaveLeft();
	}

	/// <summary>The run put aside goes into the history as aborted.</summary>
	private void SaveLeft()
	{
		if (_left == null)
		{
			return;
		}

		_left.NewBest = RunArchive.BeatsHistory(_left, _ruleCode, _services.History.Records);
		RunArchive.SaveLobby(_services, _left, _gamemode, _ruleCode, true);
		_left = null;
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

	/// <summary>What the message says of the level and the hunt: the team taking the level, overtime, the end.</summary>
	private void Follow(CommunityMessage message)
	{
		LearnRules(message);
		FollowValidity(message);
		CorrectTarget(message);
		FollowPause(message);
		FollowTeam(message);
		NoteLobby(message);

		if (message.Overtime && !Ctx.Overtime)
		{
			Ctx.Overtime = true;
			Logger.LogInfo("CommunityRun: Overtime.");
			_services.Sounds.Overtime();
		}

		if (!message.IsOver || Ctx.IsOver)
		{
			return;
		}

		Ctx.IsOver = true;
		Logger.LogInfo($"CommunityRun: The hunt is over with {message.TeamScore} for the lobby, {message.Result}.");
		Ctx.CurrentLevel?.Stop();
		Finish(message);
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

		Ctx.Settings.Pool = rules.Pool;
		_halfTimeMs = rules.DurationMs / 2d;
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

	/// <summary>The hunt is over: the player's part is reported, saved and collected. Nothing for who joined after its end.</summary>
	private void Finish(CommunityMessage message)
	{
		if (Ctx.Levels.Count == 0)
		{
			return;
		}

		Ctx.CarriedLobby = HasMostMedals(message);
		Ctx.NewBest = RunArchive.BeatsHistory(Ctx, _ruleCode, _services.History.Records);
		_report = Report();
		RunArchive.SaveLobby(_services, Ctx, _gamemode, _ruleCode, false);
		_services.Sounds.RunOver();
	}

	private static bool HasMostMedals(CommunityMessage message)
	{
		ulong player = ZeepkistNetwork.LocalPlayer.SteamID;

		return message.Medals.TryGetValue(player, out int own)
		       && message.Medals.All(other => other.Key == player || other.Value < own);
	}

	/// <summary>Who else is on the level and who has its medal, for the multiplayer trophies.</summary>
	private void NoteLobby(CommunityMessage message)
	{
		Level level = Ctx.CurrentLevel;

		if (message == _noted || level == null || level.LevelUid != LevelApi.CurrentLevel?.UID)
		{
			return;
		}

		_noted = message;

		List<ulong> lobby = ZeepkistNetwork.PlayerList.Select(player => player.SteamID).ToList();
		level.LobbySize = Math.Max(level.LobbySize, lobby.Count);

		if (message.LevelMedalists.Count == 0)
		{
			return;
		}

		level.MedalPlace = message.LevelMedalists.ToList().IndexOf(ZeepkistNetwork.LocalPlayer.SteamID) + 1;
		level.TakenByAll |= lobby.All(message.LevelMedalists.Contains);
		AnnounceFirstMedal(message, level);
	}

	/// <summary>
	///     Someone else is the first with the level's medal: a horn, and a note with who and how long is left to
	///     snipe it. The player's own medal has its sound already.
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
			return;
		}

		string name = ZeepkistNetwork.PlayerList.FirstOrDefault(player => player.SteamID == first)?.Username ?? "Someone";

		RunMessage.Show($"{name} got the {RunSettings.LabelOf(message.Goal)}", Color.Style.Status.Alert);
		_services.Sounds.SnipeStart();
	}

	/// <summary>
	///     The round started before the hunt's first message came, as on its first level: the level and its attempt
	///     start now, so the timer, the verdict and the sounds work from the first run on.
	/// </summary>
	private void CatchUpLevel(CommunityMessage message)
	{
		LevelScriptableObject loaded = LevelApi.CurrentLevel;

		if (message.IsOver || loaded == null || !GameStateObserver.IsRacing || Ctx.CurrentLevel?.LevelUid == loaded.UID)
		{
			return;
		}

		_services.LevelSummary.Hide();
		StartLevel(message);
		BeginAttempt(Ctx.CurrentLevel);
	}

	/// <summary>The level started before its message came: until the first finish it takes the message's times.</summary>
	private void CorrectTarget(CommunityMessage message)
	{
		Level level = Ctx.CurrentLevel;

		if (level == null || level.PersonalBestTime >= 0 || message.IsOver || level.TargetTime == message.TargetTime
		    || level.LevelUid != LevelApi.CurrentLevel?.UID)
		{
			return;
		}

		int attempt = level.Attempt;

		Ctx.Levels.Remove(level);
		StartLevel(message);
		Ctx.CurrentLevel.Attempt = attempt;
	}

	/// <summary>A level the team took counts as the player's too - not in a Free4All, where nobody plays for a team.</summary>
	private void FollowTeam(CommunityMessage message)
	{
		if (message.TeamScore > _teamScore && Ctx.CurrentLevel != null && !message.Free4All)
		{
			Ctx.CurrentLevel.TakenByTeam = true;
			Logger.LogInfo($"CommunityRun: The team took '{Ctx.CurrentLevel.Name}', {message.TeamScore} in all.");
		}

		_teamScore = message.TeamScore;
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

	/// <summary>Half of the hunt's time is gone, once a hunt, as in singleplayer.</summary>
	private void NoteHalfTime(CommunityMessage message)
	{
		if (message.CountsUp || message.Overtime || message.IsOver || message.Paused)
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

	private void StartLevel(CommunityMessage message)
	{
		Ctx.StartSharedLevel(LevelApi.CurrentLevel, message.TargetTime, message.SkipTime);
		_ = _services.GraphQL.LoadBoardAsync(Ctx.CurrentLevel);
	}

	/// <summary>
	///     Every round start is an attempt. On a level the run does not have yet, the level comes first; after the end
	///     of the hunt, the respawn opens the Recap.
	/// </summary>
	private void OnRoundStarted()
	{
		CommunityMessage message = _services.Watch.Message;

		if (Ctx == null || message == null || LevelApi.CurrentLevel == null)
		{
			return;
		}

		_services.LevelSummary.Hide();

		if (Ctx.IsOver)
		{
			ShowRecap();
			return;
		}

		if (Ctx.CurrentLevel == null || Ctx.CurrentLevel.LevelUid != LevelApi.CurrentLevel.UID)
		{
			StartLevel(message);
		}

		BeginAttempt(Ctx.CurrentLevel);
	}

	/// <summary>
	///     The last attempt's splits are sealed, the new one is timed, and the last finish goes. It only counts while
	///     the player still hunts the target, as in singleplayer.
	/// </summary>
	private void BeginAttempt(Level level)
	{
		level.SealAttempt();
		level.ResumeTiming();
		Ctx.LastRunTime = -1;

		if (level.TargetBeaten)
		{
			return;
		}

		level.Attempt++;
		Logger.LogInfo($"CommunityRun: Attempt {level.Attempt}.");
	}

	private void ShowRecap()
	{
		if (Ctx.RecapShown || Ctx.Levels.Count == 0)
		{
			return;
		}

		Logger.LogInfo($"CommunityRun: Showing the recap of {Ctx.Levels.Count} levels with {Ctx.AuthorMedals} own medals.");
		_services.Recap.Show(this, Report(), true);
		Ctx.RecapShown = true;
	}

	/// <summary>The level is over for the lobby: what it came to, on the Level Summary.</summary>
	private void OnRoundEnded()
	{
		if (Ctx?.CurrentLevel == null || Ctx.IsOver)
		{
			return;
		}

		Ctx.CurrentLevel.Stop();
		Logger.LogInfo($"CommunityRun: The round is over, '{Ctx.CurrentLevel.Name}' counts as {Ctx.CurrentLevel.Status}, "
		               + $"up next: {Next()?.Name ?? "not known"}.");
		_services.LevelSummary.Show(this);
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
			return;
		}

		bool hadTarget = level.TargetBeaten;

		level.PauseTiming();
		level.NoteFinish(time, GameStateObserver.WheelsLeft);
		Ctx.RecordFinish(time);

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

	private void OnCrashed(CrashReason reason)
	{
		Ctx?.CurrentLevel?.RegisterCrash();
	}

	private void OnWheelBroken()
	{
		Ctx?.CurrentLevel?.RegisterWheelLost();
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
}
