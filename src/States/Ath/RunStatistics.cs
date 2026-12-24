using System;
using System.Collections.Generic;
using System.Linq;
using AuthorTimeHunting.Entities;

namespace AuthorTimeHunting.States.Ath;

/// <summary>
///     The numbers behind the end-of-run summary, derived read-only from the levels a run played.
/// </summary>
public class RunStatistics
{
	private const double _timeSinkThresholdInMinutes = 5;

	private const int _hauntingAuthorMinimumLevels = 2;

	private readonly IReadOnlyList<Level> _levels;

	public RunStatistics(IReadOnlyList<Level> levels)
	{
		_levels = levels ?? new List<Level>();
	}

	public int TotalAttempts => _levels.Sum(level => level.Attempt);

	public int OneShotAuthorTimes => OneShotLevels.Count;

	public List<Level> OneShotLevels => _levels.Where(level => level.TargetAcquired && level.Attempt == 1).ToList();

	/// <summary>The targets taken without a single crash or a wheel lost.</summary>
	public List<Level> SpotlessLevels =>
		_levels.Where(level => level.TargetAcquired && level.Crashes == 0 && level.WheelsLost == 0).ToList();

	/// <summary>The levels where the skip medal was the best the run got.</summary>
	public List<Level> RunnerUpLevels => _levels.Where(level => level.Status == LevelStatus.Second).ToList();

	public List<Level> PenaltySkippedLevels => _levels.Where(level => level.PenaltySkipped).ToList();

	public List<Level> BrokenLevels => _levels.Where(level => level.LevelBroken).ToList();

	/// <summary>The levels with a crash on them, the most crashes first.</summary>
	public List<Level> CrashedLevels =>
		_levels.Where(level => level.Crashes > 0).OrderByDescending(level => level.Crashes).ToList();

	/// <summary>The levels a wheel was lost on, the most wheels first.</summary>
	public List<Level> WheelLostLevels =>
		_levels.Where(level => level.WheelsLost > 0).OrderByDescending(level => level.WheelsLost).ToList();

	public int PenaltySkipCount => _levels.Count(level => level.PenaltySkipped);

	public double AverageAuthorTime
	{
		get
		{
			List<Level> playable = _levels.Where(level => !level.LevelBroken).ToList();
			return playable.Count == 0 ? 0 : playable.Average(level => level.AuthorTime);
		}
	}

	public double AverageAttemptsPerAuthorTime
	{
		get
		{
			List<Level> beaten = BeatenLevels();
			return beaten.Count == 0 ? 0 : beaten.Average(level => level.Attempt);
		}
	}

	public TimeSpan AverageTimePerAuthorTime
	{
		get
		{
			List<Level> beaten = BeatenLevels();

			if (beaten.Count == 0)
			{
				return TimeSpan.Zero;
			}

			return TimeSpan.FromTicks((long)beaten.Average(level => level.GetPlayDuration().Ticks));
		}
	}

	public TimeSpan TotalTimeWasted
	{
		get
		{
			TimeSpan total = TimeSpan.Zero;

			foreach (Level level in _levels)
			{
				total = total.Add(level.TimeWasted);
			}

			return total;
		}
	}

	public Level BiggestTimeSink =>
		_levels.Where(level => !level.LevelBroken && level.GetPlayDuration().TotalMinutes >= _timeSinkThresholdInMinutes)
			.OrderByDescending(level => level.GetPlayDuration()).FirstOrDefault();

	public Level EasiestBeatenLevel => _levels.Where(level => level.TargetAcquired).OrderBy(level => level.Attempt)
		.ThenBy(level => level.GetPlayDuration()).FirstOrDefault();

	public (string Author, List<Level> Levels) MostBeatenAuthor =>
		_levels.Where(level => level.TargetAcquired).GroupBy(level => level.Author)
			.Where(group => group.Count() >= _hauntingAuthorMinimumLevels)
			.Select(group => (Author: group.Key, Levels: group.ToList())).FirstOrDefault();

	/// <summary>The mapper whose levels came up most often, beaten, broken or skipped.</summary>
	public (string Author, List<Level> Levels) HauntingAuthor =>
		_levels.GroupBy(level => level.Author).Where(group => group.Count() >= _hauntingAuthorMinimumLevels)
			.OrderByDescending(group => group.Count())
			.Select(group => (Author: group.Key, Levels: group.ToList())).FirstOrDefault();

	/// <summary>The mapper whose levels got away most often, not taken at least twice.</summary>
	public (string Author, List<Level> Levels) MostMissedAuthor =>
		_levels.Where(level => !level.TargetAcquired && !level.LevelBroken).GroupBy(level => level.Author)
			.Where(group => group.Count() >= _hauntingAuthorMinimumLevels).OrderByDescending(group => group.Count())
			.Select(group => (Author: group.Key, Levels: group.ToList())).FirstOrDefault();

	public int TotalCrashes => _levels.Sum(level => level.Crashes);

	public int TotalWheelsLost => _levels.Sum(level => level.WheelsLost);

	/// <summary>The author time beaten by the least: the level whose best was closest to it.</summary>
	public Level ClosestAuthorTime => BeatenLevels().OrderBy(TargetMargin).FirstOrDefault();

	/// <summary>The author time beaten by the most.</summary>
	public Level BiggestAuthorMargin => BeatenLevels().OrderByDescending(TargetMargin).FirstOrDefault();

	/// <summary>The author time that took the least of the hour, from arriving on the level to taking it.</summary>
	public Level FastestAuthorTime =>
		BeatenLevels().OrderBy(level => level.GetPlayDuration()).FirstOrDefault();

	/// <summary>The target taken after the most attempts.</summary>
	public Level HardestTaken => BeatenLevels().OrderByDescending(level => level.Attempt).FirstOrDefault();

	/// <summary>The level that got away after the most attempts.</summary>
	public Level MostAttemptsMissed => _levels.Where(level => !level.TargetAcquired && !level.LevelBroken)
		.OrderByDescending(level => level.Attempt).FirstOrDefault();

	/// <summary>The finished level that missed the target by the least.</summary>
	public Level ClosestMiss => _levels
		.Where(level => !level.TargetAcquired && !level.LevelBroken && level.PersonalBestTime >= 0)
		.OrderBy(level => level.PersonalBestTime - level.TargetTime).FirstOrDefault();

	/// <summary>The most targets taken in a row, in the order the levels were played.</summary>
	public List<Level> LongestAuthorStreak
	{
		get
		{
			List<Level> longest = [];
			List<Level> current = [];

			foreach (Level level in _levels)
			{
				current = level.TargetAcquired ? [.. current, level] : [];
				longest = current.Count > longest.Count ? current : longest;
			}

			return longest;
		}
	}

	/// <summary>The fastest any checkpoint was driven through on the level's reference run, and on which level.</summary>
	public (Level Level, double Speed) TopSpeed =>
		_levels.Select(level => (Level: level, Speed: FastestCheckpoint(level)))
			.OrderByDescending(entry => entry.Speed).FirstOrDefault();

	/// <summary>Seconds the best run was under the hunt's target.</summary>
	public static double TargetMargin(Level level)
	{
		return level.TargetTime - level.PersonalBestTime;
	}

	private static double FastestCheckpoint(Level level)
	{
		IReadOnlyList<double> speeds = level.ReferenceSplits.Speeds;

		return speeds.Count == 0 ? 0d : speeds.Max();
	}

	private List<Level> BeatenLevels()
	{
		return _levels.Where(level => level.TargetAcquired).ToList();
	}
}
