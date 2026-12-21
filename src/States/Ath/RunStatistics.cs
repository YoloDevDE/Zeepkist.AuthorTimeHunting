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

	public int OneShotAuthorTimes => _levels.Count(level => level.TargetAcquired && level.Attempt == 1);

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

	public int TotalCrashes => _levels.Sum(level => level.Crashes);

	public int TotalWheelsLost => _levels.Sum(level => level.WheelsLost);

	/// <summary>The author time beaten by the least: the level whose best was closest to it.</summary>
	public Level ClosestAuthorTime => BeatenLevels().OrderBy(TargetMargin).FirstOrDefault();

	/// <summary>The author time beaten by the most.</summary>
	public Level BiggestAuthorMargin => BeatenLevels().OrderByDescending(TargetMargin).FirstOrDefault();

	/// <summary>The author time that took the least of the hour, from arriving on the level to taking it.</summary>
	public Level FastestAuthorTime =>
		BeatenLevels().OrderBy(level => level.GetPlayDuration()).FirstOrDefault();

	/// <summary>The level that took the most attempts, author time or not.</summary>
	public Level MostAttempts => _levels.OrderByDescending(level => level.Attempt).FirstOrDefault();

	/// <summary>The most author times in a row, in the order the levels were played.</summary>
	public int LongestAuthorStreak
	{
		get
		{
			int longest = 0;
			int current = 0;

			foreach (Level level in _levels)
			{
				current = level.TargetAcquired ? current + 1 : 0;
				longest = Math.Max(longest, current);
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
