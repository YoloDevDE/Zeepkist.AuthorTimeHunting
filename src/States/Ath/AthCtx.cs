using System;
using System.Collections.Generic;
using System.Linq;
using AuthorTimeHunting.Cards;
using AuthorTimeHunting.Entities;
using AuthorTimeHunting.Gamemodes;
using AuthorTimeHunting.Service;
using AuthorTimeHunting.Util;
using ZeepkistClient;
using ZeepkistNetworking;

namespace AuthorTimeHunting.States.Ath;

/// <summary>
///     The state of a single run: played levels, remaining time budget and scratch values the states share.
/// </summary>
public class AthCtx
{
	private const int _retries = 3;

	/// <summary>How many quarter seconds before the end the clock ticks: the last minute.</summary>
	public const int ClockworkQuarters = 240;

	/// <summary>How many seconds before the end the clock beeps once a second.</summary>
	private const int _countdownSeconds = 10;

	/// <summary>How long a hunt that is over stays on the HUD before it closes by itself, in seconds.</summary>
	private const int _closingSeconds = 60;

	/// <summary>Half time sounds once a run, even if a time bonus lifts the clock back over the half.</summary>
	private bool _halfTimeAnnounced;

	/// <summary>The quarter second of the last clockwork tick, so each one sounds once.</summary>
	private int _lastClockworkQuarter;

	/// <summary>The whole second of the last countdown beep, so each one sounds once.</summary>
	private int _lastCountdownSecond = int.MaxValue;

	/// <summary>When the hunt, which is over, closes by itself. Null before, and in a duel, which goes back to its lobby.</summary>
	private DateTime? _closesAt;

	/// <summary>When the break on now started.</summary>
	private DateTime _pausedAt;

	/// <summary>When photo mode was entered, outside a break; null while it is not on.</summary>
	private DateTime? _photoSince;

	private bool _previousTimeAfterSkipRunningLowState;
	private bool _previousTimeRunningLowState;

	public AthCtx(RunSettings settings)
	{
		Settings = settings;
		LevelRules = settings;
		Duration = settings.DurationMs;
		DrawsLevels = settings.RandomPlaylist;
		AvaiableFreeSkips = settings.FreeSkips;
	}

	/// <summary>A run picked back up from its snapshot. The level it was left on waits in <see cref="ResumedLevel" />.</summary>
	public AthCtx(RunSnapshot saved) : this(saved.Settings)
	{
		AvaiableFreeSkips = saved.FreeSkips;
		Invalid = saved.Invalid;
		Cheated = saved.Cheated;
		ClockShiftMs = saved.ClockShiftMs;
		Cards.Restore(saved);
		Levels.AddRange(saved.Levels.Select(level => new Level(level, Settings.TiesCount)));
		ResumedLevel = saved.Unfinished == null ? null : new Level(saved.Unfinished, Settings.TiesCount);
		DrawsLevels |= Settings.DrawsAfterPlaylist && Levels.Count >= Settings.Playlist.Count;
	}

	public RunSettings Settings { get; }

	/// <summary>The rules on the current level: the hunt's, with its cards in play and the level's own target if it has one.</summary>
	public RunSettings LevelRules { get; private set; }

	/// <summary>The rules on the level after the current one, as far as its cards are picked by now.</summary>
	public RunSettings NextRules => Cards.RulesOn(LevelNumber + 1, Settings);

	/// <summary>The cards the player picked. Empty in a hunt without them.</summary>
	public CardHand Cards { get; } = new();

	/// <summary>The current level's number, 0 before the first. A broken level has none, so it uses up no card.</summary>
	public int LevelNumber => Levels.Count(level => !level.LevelBroken);

	/// <summary>The current level's own clock. Null before the first level, and in multiplayer.</summary>
	public LevelClock LevelClock { get; private set; }

	public int Duration { get; }

	/// <summary>How far Devmode moved the clock, in milliseconds. It is neither time gained nor lost.</summary>
	public int ClockShiftMs { get; private set; }

	/// <summary>Whether ATH draws the hunt's levels by now: always on random ones, else once the playlist is through.</summary>
	public bool DrawsLevels { get; set; }

	/// <summary>What a penalty skip of the current level would cost right now.</summary>
	public int PenaltyTimeInMilliseconds => PenaltyAt(GetRemainingTime().TotalMilliseconds);

	public Level CurrentLevel { get; set; }

	/// <summary>The level a resumed run was left on, until the first level loads and carries it on.</summary>
	public Level ResumedLevel { get; private set; }

	public List<Level> Levels { get; } = [];

	public int Retries { get; set; } = _retries;

	public int ConsecutiveDuplicateCount { get; set; }

	public int ConsecutiveBrokenCount { get; set; }

	public int AvaiableFreeSkips { get; set; }

	/// <summary>The same for the HUD: null in a hunt that never had any.</summary>
	public int? FreeSkipsLeft => Settings.SkipsCost && Settings.FreeSkips > 0 ? AvaiableFreeSkips : null;

	/// <summary>
	///     Whether the run took more targets than any finished run before it under the same rules, worked out once
	///     as it is archived - before it is in the history to compare with.
	/// </summary>
	public bool NewBest { get; set; }

	/// <summary>A Devmode cheat touched the run: it stays out of the real history and trophies.</summary>
	public bool Cheated { get; set; }

	/// <summary>Something else than ATH added a level to a hunt on random levels: the run earns no trophies.</summary>
	public bool Invalid { get; set; }

	public bool IsPaused { get; private set; }

	/// <summary>The longest ATH Pause of the run, in seconds.</summary>
	public double LongestBreakSeconds { get; private set; }

	/// <summary>All the time spent in photo mode in the run, the breaks aside, in seconds.</summary>
	public double PhotoSeconds { get; private set; }

	/// <summary>The clock ran out mid-attempt. The attempt still counts; a respawn ends the run.</summary>
	public bool Overtime { get; set; }

	/// <summary>
	///     What overtime has left: the target's time less the attempt's. Null without an attempt in overtime, and on a level
	///     any finish takes.
	/// </summary>
	public TimeSpan? OvertimeLeft
	{
		get
		{
			if (!Overtime || IsOver || CurrentLevel == null || !CurrentLevel.IsTiming || CurrentLevel.HasNoTarget
			    || CurrentLevel.TargetTime >= TimeFormatter.NoLimit)
			{
				return null;
			}

			double driven = Math.Max(0d, GameStateObserver.RunTime);

			return TimeSpan.FromSeconds(Math.Max(0d, CurrentLevel.TargetTime - driven));
		}
	}

	/// <summary>How long the hunt that is over stays, or null while it does not close by itself.</summary>
	public TimeSpan? ClosesIn => _closesAt == null ? null : _closesAt.Value - DateTime.UtcNow;

	public bool IsClosed => ClosesIn <= TimeSpan.Zero;

	/// <summary>The duel is lost, and the player still has the level they are on: its target counts for their own hunt.</summary>
	public bool DuelLost { get; set; }

	/// <summary>Whether nothing but the current level is left, so the HUD says overtime in place of the clock.</summary>
	public bool OnFinalLevel => Overtime || DuelLost;

	/// <summary>The run is a player's part in a Community Medal Hunt: the lobby moves on to the next level, not the player.</summary>
	public bool LobbyMovesOn { get; set; }

	/// <summary>The player ended a multiplayer hunt with more medals than anyone else in it.</summary>
	public bool CarriedLobby { get; set; }

	/// <summary>Nothing is left to hunt for, like in a duel already lost: the hunt ends before the next level.</summary>
	public bool EndedEarly { get; set; }

	/// <summary>The run is over and saved. The hunt stays open for the recap until it is ended or restarted.</summary>
	public bool IsOver { get; set; }

	/// <summary>The hunt is over, but its recap waits until the attempt on the track is through.</summary>
	public bool AwaitsRecap { get; set; }

	/// <summary>How many seconds until the recap comes up by itself, or null while it does not count down.</summary>
	public int? RecapIn { get; set; }

	/// <summary>The recap has been up once: from then on it opens at once, without counting up or sounds.</summary>
	public bool RecapShown { get; set; }

	public LevelStatus LastRunMedalStatus { get; set; } = LevelStatus.Unknown;
	public bool LastRunMedalWasNew { get; set; }

	/// <summary>The best medal the rules care about that the last finish took for the first time on its level, or null.</summary>
	public HuntMedal? LastRunNewMedal { get; private set; }

	public double LastRunTime { get; private set; } = -1;

	/// <summary>The time of a finish with checkpoints missed, which counts for nothing, or below 0 without one.</summary>
	public double InvalidRunTime { get; private set; } = -1;

	/// <summary>How many checkpoints that finish missed.</summary>
	public int MissedCheckpoints { get; private set; }

	/// <summary>Whether the attempt went through the finish, whether it counts or not.</summary>
	public bool HasFinish => LastRunTime >= 0 || InvalidRunTime >= 0;

	/// <summary>The player's best time on the level before the last finish, in the hunt or ever, or below 0 without one.</summary>
	public double BestBefore { get; private set; } = -1;

	/// <summary>The targets the player took. What only the team took in a multiplayer hunt does not count.</summary>
	public int AuthorMedals => Levels.Count(level => level.TargetBeaten);

	public int GoldMedals => Levels.Count(level => level.Status == LevelStatus.Second);

	public int Penalties => Levels.Count(level => level.Status == LevelStatus.Failed);

	/// <summary>How many more levels can be lost. Only means something with a <see cref="RunSettings.LifeCount" />.</summary>
	public int LivesLeft => Math.Max(0, Settings.LifeCount + Cards.ExtraLives - Penalties);

	/// <summary>Whether losing another level ends the hunt.</summary>
	public bool OnLastLife => Settings.LifeCount > 0 && LivesLeft <= 1;

	/// <summary>Whether a skip without any medal costs neither time nor a life.</summary>
	public bool NextSkipIsFree => Settings.SkipsCost ? AvaiableFreeSkips > 0 : Settings.LifeCount == 0;

	/// <summary>Whether the Hunt Bar counts the level's time down, as the hunt has no clock of its own.</summary>
	public bool CountsLevelDown => !Settings.Timed && LevelRules.LevelLimitMinutes > 0;

	/// <summary>What the clock has used up: the time played and every skip penalty.</summary>
	public int SpentMs => (int)GetTotalLevelPlayDuration().TotalMilliseconds + GetAccumulatedPenaltyTime();

	/// <summary>
	///     Whether the hunt was ended early, its duel is lost, the lives are gone, or the targets or the levels the hunt was
	///     set to end after are in. The level being played counts.
	/// </summary>
	public bool HasReachedEnd =>
		EndedEarly || DuelLost
		           || (Settings.LifeCount > 0 && LivesLeft == 0)
		           || (Settings.EndTargets > 0 && AuthorMedals >= Settings.EndTargets)
		           || (Settings.EndLevels > 0 && Levels.Count(CountsForEnd) >= Settings.EndLevels);

	/// <summary>
	///     Whether the level's last attempt has begun, by number or by time: the next respawn loses the level. A lost duel has
	///     no limits any more.
	/// </summary>
	public bool OnLastAttempt =>
		!DuelLost && (LevelClock?.IsUp == true
		              || (LevelRules.AttemptLimit > 0 && CurrentLevel.Attempt >= LevelRules.AttemptLimit));

	public bool IsTimeRunningLow =>
		Settings.Timed && GetRemainingTime().TotalMilliseconds <= PenaltyTimeInMilliseconds;

	public bool IsTimeAfterSkipRunningLow
	{
		get
		{
			double left = GetRemainingTime().TotalMilliseconds;
			double leftAfterSkip = left - PenaltyAt(left);

			return Settings.Timed && leftAfterSkip <= PenaltyAt(leftAfterSkip);
		}
	}

	/// <summary>The last seconds of the hour, the ones the clock beeps through.</summary>
	public bool IsInFinalSeconds => Settings.Timed && GetRemainingTime().TotalSeconds <= _countdownSeconds;

	public int GetAccumulatedPenaltyTime()
	{
		return Levels.Where(level => level.Status == LevelStatus.Failed).Sum(PenaltyOf);
	}

	/// <summary>
	///     What the level's penalty skip took off the clock. A run resumed from an older version only knows the fixed
	///     part.
	/// </summary>
	public int PenaltyOf(Level level)
	{
		return level.PenaltyMs < 0 ? Settings.PenaltyTimeMs : level.PenaltyMs;
	}

	public TimeSpan GetTotalLevelPlayDuration()
	{
		return TimeSpan.FromMilliseconds(Levels.Where(level => !level.LevelBroken)
			.Sum(level => level.GetPlayDuration().TotalMilliseconds));
	}

	public int GetAccumulatedTimeBonus()
	{
		return Levels.Sum(level => level.TimeBonusMs);
	}

	public TimeSpan GetRemainingTime()
	{
		return TimeSpan.FromMilliseconds(GetBudget() -
		                                 (GetTotalLevelPlayDuration().TotalMilliseconds + GetAccumulatedPenaltyTime()));
	}

	/// <summary>What the run's clock shows: the time left, or on a run without a clock the time played.</summary>
	public TimeSpan GetClockTime()
	{
		return Settings.Timed ? GetRemainingTime() : GetTotalLevelPlayDuration();
	}

	/// <summary>What the Hunt Bar's clock shows: the level's time left where that is what counts, else the hunt's clock.</summary>
	public TimeSpan GetHudTime()
	{
		if (!CountsLevelDown)
		{
			return GetClockTime();
		}

		return LevelClock == null ? TimeSpan.FromMinutes(LevelRules.LevelLimitMinutes) : LevelClock.Left;
	}

	public TimeSpan GetRemainingTimeWithoutPunishments()
	{
		return TimeSpan.FromMilliseconds(GetBudget() -
		                                 GetTotalLevelPlayDuration().TotalMilliseconds);
	}

	/// <summary>The clock's whole budget: the start time plus every time bonus. Spent and left add up to it.</summary>
	public int GetBudget()
	{
		return Duration + GetAccumulatedTimeBonus() + ClockShiftMs;
	}

	/// <summary>
	///     Sets the clock on the Hunt Bar for Devmode, and the hunt goes on from there by itself: what lies ahead of the clock
	///     now comes, also a second time, and what it was moved past does not.
	/// </summary>
	public void SetClock(TimeSpan left)
	{
		if (CountsLevelDown)
		{
			CurrentLevel.Refund(left - LevelClock.Left);
			LevelClock = new LevelClock(CurrentLevel, LevelRules.LevelLimitMinutes);
			return;
		}

		ClockShiftMs += (int)(left - GetRemainingTime()).TotalMilliseconds;
		_halfTimeAnnounced = left.TotalMilliseconds <= Duration / 2d;
		_previousTimeRunningLowState = IsTimeRunningLow;
		_previousTimeAfterSkipRunningLowState = IsTimeAfterSkipRunningLow;
		_lastCountdownSecond = int.MaxValue;
	}

	/// <summary>What a level did to the clock: a broken level's time back, a bonus, a penalty skip's cost.</summary>
	public double GetTimeChange(Level level)
	{
		if (!Settings.Timed)
		{
			return 0d;
		}

		if (level.LevelBroken)
		{
			return level.GetPlayDuration().TotalMilliseconds;
		}

		return level.PenaltySkipped ? -PenaltyOf(level) : level.TimeBonusMs;
	}

	/// <summary>Puts the time gain back on the clock, as far as its cap allows.</summary>
	public void AddTimeBonus(Level level)
	{
		if (Settings.ClockCapMs <= 0)
		{
			level.TimeBonusMs = Settings.TargetBonusMs;
			return;
		}

		int room = Settings.ClockCapMs - (int)GetRemainingTime().TotalMilliseconds;
		level.TimeBonusMs = Math.Max(0, Math.Min(Settings.TargetBonusMs, room));
	}

	/// <summary>Whether the level's target was taken on any visit in the run.</summary>
	public bool HasTaken(string levelUid)
	{
		return Levels.Any(level => level.TargetAcquired && level.LevelUid == levelUid);
	}

	/// <summary>The hunt is over: from now on it closes by itself. A duel does not.</summary>
	public void StartClosing()
	{
		if (Settings.Duel)
		{
			return;
		}

		_closesAt = DateTime.UtcNow.AddSeconds(_closingSeconds);
	}

	public bool IsTimeOver()
	{
		return Settings.Timed && GetRemainingTime() <= TimeSpan.Zero;
	}

	public bool CheckAndNotifyTimeRunningLow()
	{
		bool currentState = IsTimeRunningLow;
		bool shouldNotify = currentState && !_previousTimeRunningLowState;
		_previousTimeRunningLowState = currentState;
		return shouldNotify;
	}

	/// <summary>Whether the clock has just turned yellow: one more penalty and the next one ends the run.</summary>
	public bool CheckAndNotifyTimeAfterSkipRunningLow()
	{
		bool currentState = IsTimeAfterSkipRunningLow;
		bool shouldNotify = currentState && !_previousTimeAfterSkipRunningLowState;
		_previousTimeAfterSkipRunningLowState = currentState;
		return shouldNotify;
	}

	/// <summary>Whether the clock has just dropped to half its start time, for the first time this run.</summary>
	public bool CheckAndNotifyHalfTime()
	{
		if (_halfTimeAnnounced || !Settings.Timed || GetRemainingTime().TotalMilliseconds > Duration / 2d)
		{
			return false;
		}

		_halfTimeAnnounced = true;

		return true;
	}

	/// <summary>
	///     The quarter seconds left when the clock has just passed one of its last minute's quarter seconds, else 0.
	///     A multiple of 4 is a whole second.
	/// </summary>
	public int CheckClockworkTick()
	{
		int quarter = (int)Math.Ceiling(GetRemainingTime().TotalSeconds * 4d);

		if (!Settings.Timed || quarter <= 0 || quarter > ClockworkQuarters || quarter == _lastClockworkQuarter)
		{
			return 0;
		}

		_lastClockworkQuarter = quarter;

		return quarter;
	}

	/// <summary>Whether the clock has just passed one of its last ten whole seconds.</summary>
	public bool CheckAndNotifyCountdownTick()
	{
		int second = (int)Math.Ceiling(GetRemainingTime().TotalSeconds);

		if (second <= 0 || second > _countdownSeconds || second >= _lastCountdownSecond)
		{
			return false;
		}

		_lastCountdownSecond = second;

		return true;
	}

	/// <summary><paramref name="drawn" /> is what the level pool knew of it, or null.</summary>
	public void InitializingNewLevel(LevelScriptableObject levelScriptableObject, LevelItem drawn)
	{
		Level resumed = TakeResumedLevel(levelScriptableObject.UID);
		RunSettings rules = NextRules;
		Level level = resumed ?? StartNewLevel(levelScriptableObject, drawn, rules);

		LevelRules = rules.HuntsRandomTargets || rules.DealsCards ? rules.WithGoal(level.Goal) : rules;
		LevelClock = new LevelClock(level, rules.LevelLimitMinutes);
		CurrentLevel = level;
		Levels.Add(level);

		ForgetFinish();
		LastRunMedalStatus = LevelStatus.Unknown;
		LastRunMedalWasNew = false;

		LogLevel();
		SeedSplits(level);
	}

	/// <summary>
	///     A level of a Community Medal Hunt, hunted for the times the host decided. 0 for <paramref name="skip" /> is
	///     no free skip medal.
	/// </summary>
	public void StartSharedLevel(LevelScriptableObject levelScriptableObject, double target, double skip)
	{
		Level level =
			new(levelScriptableObject, target, skip, 0d, levelScriptableObject.WorkshopID, Settings.TiesCount)
			{
				Shared = true, Goal = Settings.Goal
			};

		level.Start();
		level.BestBeforeHunt = GameStateObserver.ReplayTime(level.LevelUid);
		CurrentLevel = level;
		Levels.Add(level);
		ForgetFinish();
		LastRunMedalStatus = LevelStatus.Unknown;
		LastRunMedalWasNew = false;
		LogLevel();
	}

	/// <summary>
	///     Books a finish on the current level: its time, the medal it took and whether that medal is new, and the
	///     time gain the first run under the gain's medal earns.
	/// </summary>
	public void RecordFinish(float time)
	{
		LevelStatus previousStatus = CurrentLevel.Status;
		LevelStatus ownStatus = OwnStatus();
		bool hadBonus = CurrentLevel.HasBonus;
		HuntMedal? before = RelevantMedal();

		BestBefore = CurrentLevel.BestEver;
		CurrentLevel.RecordRun(time);

		HuntMedal? after = RelevantMedal();

		LastRunNewMedal = after == before ? null : after;
		LevelStatus runMedalStatus = CurrentLevel.MedalFor(time);

		LastRunTime = time;
		LastRunMedalStatus = runMedalStatus;
		LastRunMedalWasNew = MedalRank(runMedalStatus) > MedalRank(ownStatus);
		NoteClockAtTarget(previousStatus);
		Logger.LogInfo($"AthCtx: Finished '{CurrentLevel.Name}' in {TimeFormatter.FormatTime(time)} on attempt "
		               + $"{CurrentLevel.Attempt}: {runMedalStatus}{(LastRunMedalWasNew ? " (new)" : "")}. {ClockText()}.");

		if (hadBonus || !CurrentLevel.HasBonus)
		{
			return;
		}

		AddTimeBonus(CurrentLevel);
		Logger.LogInfo($"AthCtx: {CurrentLevel.TimeBonusMs / 1000} s back on the clock. {ClockText()}.");
	}

	/// <summary>A finish with checkpoints missed. Nothing is booked, it is only shown.</summary>
	public void NoteInvalidFinish(float time, int missed)
	{
		InvalidRunTime = time;
		MissedCheckpoints = missed;
		Logger.LogInfo(
			$"AthCtx: Finished '{CurrentLevel.Name}' in {TimeFormatter.FormatTime(time)} without {missed} checkpoints.");
	}

	/// <summary>A new attempt has no finish yet.</summary>
	public void ForgetFinish()
	{
		LastRunTime = -1;
		InvalidRunTime = -1;
	}

	/// <summary>
	///     The best medal the player's own runs took on this level, of those the rules care about: the target, the free
	///     skip's and the time gain's.
	/// </summary>
	private HuntMedal? RelevantMedal()
	{
		List<HuntMedal> taken = [];
		LevelStatus status = OwnStatus();

		if (status == LevelStatus.Target)
		{
			taken.Add(LevelRules.Goal);
		}

		if (status == LevelStatus.Second)
		{
			taken.Add(LevelRules.SkipMedal);
		}

		if (Settings.TargetBonusMs > 0 && CurrentLevel.HasBonus)
		{
			taken.Add(LevelRules.BonusMedal);
		}

		return taken.OrderBy(RunSettings.LadderIndex).Select(medal => (HuntMedal?)medal).FirstOrDefault();
	}

	/// <summary>The medal the player's own runs took on this level. Its status also counts what a teammate took.</summary>
	private LevelStatus OwnStatus()
	{
		float best = CurrentLevel.PersonalBestTime;

		return best >= 0f ? CurrentLevel.MedalFor(best) : LevelStatus.Unknown;
	}

	public void StartBreak()
	{
		IsPaused = true;
		_pausedAt = DateTime.UtcNow;
	}

	public void EndBreak()
	{
		IsPaused = false;
		NoteBreak((DateTime.UtcNow - _pausedAt).TotalSeconds);
	}

	public void NoteBreak(double seconds)
	{
		LongestBreakSeconds = Math.Max(LongestBreakSeconds, seconds);
	}

	/// <summary>Photo mode came on. A break holds the game in it too; that time is the break's.</summary>
	public void EnterPhotoMode()
	{
		_photoSince = IsPaused ? null : DateTime.UtcNow;
	}

	public void ExitPhotoMode()
	{
		PhotoSeconds += _photoSince.HasValue ? (DateTime.UtcNow - _photoSince.Value).TotalSeconds : 0d;
		_photoSince = null;
	}

	public void ResetRetries()
	{
		Retries = _retries;
	}

	private void LogLevel()
	{
		Logger.LogInfo($"AthCtx: Level {Levels.Count} is '{CurrentLevel.Name}' (UID {CurrentLevel.LevelUid}), target "
		               + $"{TimeFormatter.FormatTime(CurrentLevel.TargetTime)}, consolation "
		               + $"{TimeFormatter.FormatTime(CurrentLevel.SkipTime)}. {ClockText()}.");
	}

	private string ClockText()
	{
		return $"{TimeFormatter.FormatDuration((int)GetClockTime().TotalMilliseconds)} {(Settings.Timed ? "left" : "played")}";
	}

	/// <summary>
	///     The level a resumed run was left on, if it is the one that loaded. Either way the resume is used up; a
	///     level that did not come back stays in the run as broken, so its attempts and its time on the clock stay.
	/// </summary>
	private Level TakeResumedLevel(string levelUid)
	{
		Level resumed = ResumedLevel;
		ResumedLevel = null;

		if (resumed == null)
		{
			return null;
		}

		if (resumed.LevelUid != levelUid)
		{
			Logger.LogWarning($"AthCtx: The run was left on '{resumed.Name}' (UID {resumed.LevelUid}, workshop "
			                  + $"{resumed.WorkshopId}), but UID {levelUid} loaded. It stays in the run as broken.");
			resumed.WriteOff("The level did not load again");
			Levels.Add(resumed);

			return null;
		}

		return resumed;
	}

	private Level StartNewLevel(LevelScriptableObject levelScriptableObject, LevelItem drawn, RunSettings rules)
	{
		Level level = NewLevel(levelScriptableObject, drawn, rules.On(levelScriptableObject.UID, drawn));
		level.PenaltyTime = Settings.PenaltyMedalTime(levelScriptableObject);
		level.Start();

		return level;
	}

	/// <summary>What a skip would cost with <paramref name="leftMs" /> on the clock.</summary>
	private int PenaltyAt(double leftMs)
	{
		return Settings.PenaltyAt(CurrentLevel?.PenaltyTime ?? 0d, leftMs, GetTotalLevelPlayDuration().TotalMilliseconds);
	}

	/// <summary>Whether the level counts for a hunt that ends after a number of levels.</summary>
	private bool CountsForEnd(Level level)
	{
		return !level.LevelBroken || (Settings.EndCountsBroken && !level.AutoBroken);
	}

	/// <summary>A level the pool knows nothing about is hunted for its author time, with gold as the free skip.</summary>
	private Level NewLevel(LevelScriptableObject level, LevelItem drawn, RunSettings rules)
	{
		double target = rules.HuntTimeOf(rules.Goal, level, drawn);
		double skip = rules.SkipTimeOf(level, drawn);
		double bonus = rules.HuntTimeOf(rules.BonusMedal, level, drawn);
		ulong workshopId = WorkshopIdOf(level, drawn);

		if (target > 0d && skip > 0d)
		{
			return new Level(level, target, skip, bonus, workshopId, Settings.TiesCount) { Goal = rules.Goal };
		}

		Logger.LogWarning($"AthCtx: No {rules.GoalName} known for '{level.Name}', hunting its author time.");

		return new Level(level, level.TimeAuthor, level.TimeGold, bonus, workshopId, Settings.TiesCount);
	}

	/// <summary>
	///     The game leaves the workshop id of a level loaded in a lobby at 0, and a resume cannot bring such a level
	///     back. The level pool knows it for a level it drew, the lobby's playlist, which served the level, for any.
	/// </summary>
	private static int MedalRank(LevelStatus status)
	{
		return status switch
		{
			LevelStatus.Target => 2,
			LevelStatus.Second => 1,
			_ => 0
		};
	}

	private static ulong WorkshopIdOf(LevelScriptableObject level, LevelItem drawn)
	{
		if (level.WorkshopID != 0)
		{
			return level.WorkshopID;
		}

		if (drawn != null && drawn.WorkshopId != 0)
		{
			return drawn.WorkshopId;
		}

		OnlineZeeplevel entry = ZeepkistNetwork.CurrentLobby?.Playlist?.FirstOrDefault(listed => listed.UID == level.UID);

		if (entry == null)
		{
			Logger.LogWarning($"AthCtx: '{level.Name}' has no workshop id, a resume cannot bring it back.");
			return 0;
		}

		return entry.WorkshopID;
	}

	/// <summary>
	///     Seeds splits from the game's replay file - the only reference a hunt has on the first attempt.
	/// </summary>
	private static void SeedSplits(Level level)
	{
		level.BestBeforeHunt = GameStateObserver.ReplayTime(level.LevelUid);
		level.TrackSplits(GameStateObserver.ReplaySplits(level.LevelUid));
		level.SealAttempt();
	}

	/// <summary>The target just taken for the first time: what the clock had left, for a comeback.</summary>
	private void NoteClockAtTarget(LevelStatus previousStatus)
	{
		if (previousStatus == LevelStatus.Target || !CurrentLevel.TargetAcquired || !Settings.Timed || Overtime)
		{
			return;
		}

		CurrentLevel.ClockAtTargetMs = (int)GetRemainingTime().TotalMilliseconds;
	}
}
