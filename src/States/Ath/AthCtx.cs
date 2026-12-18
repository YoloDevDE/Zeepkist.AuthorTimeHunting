using System;
using System.Collections.Generic;
using System.Linq;
using AuthorTimeHunting.Entities;
using AuthorTimeHunting.Gamemodes;
using AuthorTimeHunting.Service;

namespace AuthorTimeHunting.States.Ath;

/// <summary>
///     The state of a single run: played levels, remaining time budget and scratch values the states share.
/// </summary>
public class AthCtx
{
	private const int _retries = 3;

	/// <summary>How many seconds before the end the clock beeps once a second.</summary>
	private const int _countdownSeconds = 10;

	/// <summary>The whole second of the last countdown beep, so each one sounds once.</summary>
	private int _lastCountdownSecond = int.MaxValue;

	private bool _previousTimeAfterSkipRunningLowState;
	private bool _previousTimeRunningLowState;

	public AthCtx(RunSettings settings)
	{
		Settings = settings;
		Duration = settings.DurationMs;
		PenaltyTimeInMilliseconds = settings.PenaltyTimeMs;
		AvaiableFreeSkips = settings.FreeSkips;
	}

	public RunSettings Settings { get; }

	public int Duration { get; }

	public int PenaltyTimeInMilliseconds { get; }

	/// <summary>Milliseconds added to the run's clock by hand, from the debug panel. Negative takes time away.</summary>
	public int TimeAdjustment { get; set; }

	public Level CurrentLevel { get; set; }

	public List<Level> Levels { get; } = [];

	public int Retries { get; set; } = _retries;

	public int ConsecutiveDuplicateCount { get; set; }

	public int ConsecutiveBrokenCount { get; set; }

	public int AvaiableFreeSkips { get; set; }

	public bool IsPaused { get; set; }

	/// <summary>The clock ran out mid-attempt. The attempt still counts; a respawn ends the run.</summary>
	public bool Overtime { get; set; }

	/// <summary>The run is over and saved. The hunt stays open for the recap until it is ended or restarted.</summary>
	public bool IsOver { get; set; }

	/// <summary>The recap has been up once: from then on it opens at once, without counting up or sounds.</summary>
	public bool RecapShown { get; set; }

	public LevelStatus LastRunMedalStatus { get; set; } = LevelStatus.Unknown;
	public bool LastRunMedalWasNew { get; set; }
	public double LastRunTime { get; set; } = -1;

	public int AuthorMedals => Levels.Count(level => level.Status == LevelStatus.Author);

	public int GoldMedals => Levels.Count(level => level.Status == LevelStatus.Gold);

	public int Penalties => Levels.Count(level => level.Status == LevelStatus.Failed);

	public bool IsTimeRunningLow => GetRemainingTime().TotalMilliseconds <= PenaltyTimeInMilliseconds;

	public bool IsTimeAfterSkipRunningLow => GetRemainingTime().TotalMilliseconds <= 2 * PenaltyTimeInMilliseconds;

	/// <summary>The last seconds of the hour, the ones the clock beeps through.</summary>
	public bool IsInFinalSeconds => GetRemainingTime().TotalSeconds <= _countdownSeconds;

	public int GetAccumulatedPenaltyTime()
	{
		return PenaltyTimeInMilliseconds * Penalties;
	}

	public TimeSpan GetTotalLevelPlayDuration()
	{
		return TimeSpan.FromMilliseconds(Levels.Where(level => !level.LevelBroken)
			.Sum(level => level.GetPlayDuration().TotalMilliseconds));
	}

	public TimeSpan GetRemainingTime()
	{
		return TimeSpan.FromMilliseconds(Duration + TimeAdjustment -
		                                 (GetTotalLevelPlayDuration().TotalMilliseconds + GetAccumulatedPenaltyTime()));
	}

	public TimeSpan GetRemainingTimeWithoutPunishments()
	{
		return TimeSpan.FromMilliseconds(Duration + TimeAdjustment - GetTotalLevelPlayDuration().TotalMilliseconds);
	}

	public bool IsTimeOver()
	{
		return GetRemainingTime() <= TimeSpan.Zero;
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

	public void InitializingNewLevel(LevelScriptableObject levelScriptableObject)
	{
		Level level = new(levelScriptableObject);
		CurrentLevel = level;
		Levels.Add(level);

		LastRunTime = -1;
		LastRunMedalStatus = LevelStatus.Unknown;
		LastRunMedalWasNew = false;

		CurrentLevel.Start();

		SeedSplits(level);
	}

	public void ResetRetries()
	{
		Retries = _retries;
	}

	/// <summary>
	///     Seeds splits from the game's replay file - the only reference a hunt has on the first attempt.
	/// </summary>
	private static void SeedSplits(Level level)
	{
		level.TrackSplits(GameStateObserver.ReplaySplits(level.LevelUid));
		level.SealAttempt();
	}
}
