using System;
using AuthorTimeHunting.Entities;
using AuthorTimeHunting.Gamemodes;
using AuthorTimeHunting.History;
using AuthorTimeHunting.Recap;
using AuthorTimeHunting.RunBar;
using AuthorTimeHunting.Service;
using AuthorTimeHunting.States;
using AuthorTimeHunting.States.Ath;
using AuthorTimeHunting.Util;
using ZeepSDK.Level;
using ZeepSDK.Racing;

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

	private readonly ModServices _services;

	/// <summary>The whole second each countdown last beeped on, so each beep sounds once.</summary>
	private int _lastClockBeep = int.MaxValue;

	private int _lastSnipeBeep = int.MaxValue;

	/// <summary>The team's score as the hunt's message last had it: a rise during a level is the team taking it.</summary>
	private int _teamScore;

	public CommunityRun(ModServices services)
	{
		_services = services;
		RacingApi.RoundStarted += OnRoundStarted;
		RacingApi.RoundEnded += OnRoundEnded;
		RacingApi.CrossedFinishLine += OnCrossedFinishLine;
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
		return RunHudView.FromCommunity(Ctx, _services.Watch, Hunt != null);
	}

	/// <summary>The clock of the player's own run never runs: the hunt's comes from its server message.</summary>
	public LevelSummaryView Summary()
	{
		CommunityMessage message = _services.Watch.Message;

		return LevelSummaryView.FromCommunity(Ctx, message, message == null ? TimeSpan.Zero : _services.Watch.Clock);
	}

	public void SkipLevel()
	{
		Hunt?.SkipLevel();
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

	/// <summary>The settings a client can know: the goal and the free skip medal, and no clock of the player's own.</summary>
	private static RunSettings SettingsOf(CommunityMessage message)
	{
		RunSettings settings = new() { Goal = message.Goal, SkipStep = 0, DurationMs = 0 };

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
		return RunReportView.From(Ctx, RunArchive.PlayerName());
	}

	private void Update()
	{
		CommunityMessage message = _services.Watch.Message;

		if (message == null)
		{
			Leave();
			return;
		}

		if (Ctx == null && !Join(message))
		{
			return;
		}

		Follow(message);
		CatchUpLevel(message);
		TrackSplits();
		BeepClock(message);
		BeepSnipe();
	}

	/// <summary>A hunt message appeared: the player's run starts, unless a singleplayer run already has the timer.</summary>
	private bool Join(CommunityMessage message)
	{
		if (_services.SoloRun != null)
		{
			return false;
		}

		Ctx = new AthCtx(SettingsOf(message)) { LobbyMovesOn = true };
		_teamScore = message.TeamScore;
		_lastClockBeep = int.MaxValue;
		_lastSnipeBeep = int.MaxValue;
		_services.ShowHunt(this);

		return true;
	}

	/// <summary>The hunt's message is gone: the player's run ends with it, and the timer goes back to the game.</summary>
	private void Leave()
	{
		if (Ctx == null)
		{
			return;
		}

		Ctx = null;
		_services.LevelSummary.Hide();

		if (_services.SoloRun == null)
		{
			_services.ShowHunt(null);
		}
	}

	/// <summary>The checkpoints of the attempt being driven, for the Splits under the Level Card.</summary>
	private void TrackSplits()
	{
		if (!IsDriving)
		{
			return;
		}

		Ctx.CurrentLevel.TrackSplits(GameStateObserver.CurrentSplits);
		Ctx.CurrentLevel.NoteCheckpoints(GameStateObserver.CheckpointCount);
	}

	/// <summary>What the message says of the level and the hunt: the team taking the level, overtime, the end.</summary>
	private void Follow(CommunityMessage message)
	{
		CorrectTarget(message);
		FollowTeam(message);

		if (message.Overtime && !Ctx.Overtime)
		{
			Ctx.Overtime = true;
			_services.Sounds.Overtime();
		}

		if (!message.IsOver || Ctx.IsOver)
		{
			return;
		}

		Ctx.IsOver = true;
		Ctx.CurrentLevel?.Stop();
		_services.Sounds.RunOver();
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

	/// <summary>The last ten seconds of a snipe window, one tick each.</summary>
	private void BeepSnipe()
	{
		TimeSpan? snipe = _services.Watch.Message.Snipe == null ? null : _services.Watch.Snipe;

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

		if (Ctx.IsOver)
		{
			ShowRecap();
			return;
		}

		if (Ctx.CurrentLevel == null || Ctx.CurrentLevel.LevelUid != LevelApi.CurrentLevel.UID)
		{
			_services.LevelSummary.Hide();
			StartLevel(message);
		}

		BeginAttempt(Ctx.CurrentLevel);
	}

	/// <summary>The last attempt's splits are sealed, the new one is counted and timed, and the last finish goes.</summary>
	private void BeginAttempt(Level level)
	{
		level.SealAttempt();
		level.Attempt++;
		level.ResumeTiming();
		Ctx.LastRunTime = -1;
	}

	private void ShowRecap()
	{
		if (Ctx.RecapShown)
		{
			return;
		}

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
		_services.LevelSummary.Show(this);
	}

	/// <summary>A finish with every checkpoint is booked like a singleplayer one; the timer then shows its verdict.</summary>
	private void OnCrossedFinishLine(float time)
	{
		if (Ctx?.CurrentLevel == null || Ctx.IsOver || !GameStateObserver.AllCheckpointsPassed)
		{
			return;
		}

		Ctx.CurrentLevel.PauseTiming();
		Ctx.RecordFinish(time);
	}
}
