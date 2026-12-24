using System.Collections.Generic;
using System.Linq;
using AuthorTimeHunting.Entities;
using AuthorTimeHunting.Gamemodes;
using AuthorTimeHunting.States.Ath;
using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.Util;
using UnityEngine;

namespace AuthorTimeHunting.UI.Views;

/// <summary>
///     The trophies of a run, the way a party game hands out its prizes at the end: what went well first, then the
///     fun prizes for what went wrong. Only what actually happened gets one.
/// </summary>
public static class RunAwards
{
	/// <summary>Fewer attempts than this on one level is not worth a prize for stubbornness.</summary>
	private const int _stubbornAttempts = 5;

	/// <summary>A target taken after this many attempts was not given up on.</summary>
	private const int _neverGiveUpAttempts = 10;

	/// <summary>Fewer than this is luck, not a habit.</summary>
	private const int _habit = 2;

	public static IReadOnlyList<RunAward> Build(AthCtx ctx)
	{
		RunStatistics stats = new(ctx.Levels);
		string goal = RunSettings.NameOf(ctx.Settings.Goal).ToLowerInvariant();
		List<RunAward> awards = [];

		AddOvertime(awards, ctx, goal);
		AddFirstTry(awards, stats);
		AddStreak(awards, stats);
		AddMargins(awards, stats, goal);
		AddSpeedrun(awards, stats, goal);
		AddTopSpeed(awards, stats);
		AddSpotless(awards, stats);
		AddNeverGiveUp(awards, stats);
		AddFanClub(awards, stats);

		AddSoClose(awards, stats, goal);
		AddRunnerUp(awards, stats, ctx.Settings);
		AddTimeSink(awards, stats);
		AddStubborn(awards, stats);
		AddSkipHappy(awards, stats);
		AddWrittenOff(awards, stats);
		AddHaunted(awards, stats);
		AddCrashes(awards, stats);
		AddWheels(awards, stats);

		return awards;
	}

	private static void AddOvertime(List<RunAward> awards, AthCtx ctx, string goal)
	{
		Level level = ctx.CurrentLevel;

		if (!ctx.Overtime || level == null || !level.TargetAcquired)
		{
			return;
		}

		awards.Add(Trophy("OVERTIME HERO", "0:00", $"{goal} taken after the clock ran out", level,
			Color.Zeepkist.Medal.AuthorText));
	}

	private static void AddFirstTry(List<RunAward> awards, RunStatistics stats)
	{
		List<Level> levels = stats.OneShotLevels;

		if (levels.Count == 0)
		{
			return;
		}

		awards.Add(new RunAward("FIRST TRY", UiNumbers.Text(levels.Count), "taken on the very first attempt", "",
			Uids(levels), Color.Style.Status.Positive, false));
	}

	private static void AddStreak(List<RunAward> awards, RunStatistics stats)
	{
		List<Level> streak = stats.LongestAuthorStreak;

		if (streak.Count < _habit)
		{
			return;
		}

		awards.Add(new RunAward("HOT STREAK", UiNumbers.Text(streak.Count), "levels taken in a row", "", Uids(streak),
			Color.Style.Status.Positive, false));
	}

	/// <summary>The closest target taken, and the one beaten by the most when that is another level.</summary>
	private static void AddMargins(List<RunAward> awards, RunStatistics stats, string goal)
	{
		Level closest = stats.ClosestAuthorTime;

		if (closest == null)
		{
			return;
		}

		awards.Add(Trophy("PHOTO FINISH", Margin(closest), $"under the {goal}", closest,
			Color.Zeepkist.Medal.AuthorText));

		Level biggest = stats.BiggestAuthorMargin;

		if (ReferenceEquals(biggest, closest))
		{
			return;
		}

		awards.Add(Trophy("CRUSHED IT", Margin(biggest), $"under the {goal}", biggest, Color.Style.Status.Positive));
	}

	private static void AddSpeedrun(List<RunAward> awards, RunStatistics stats, string goal)
	{
		Level level = stats.FastestAuthorTime;

		if (level == null)
		{
			return;
		}

		awards.Add(Trophy("SPEEDRUNNER", level.GetPlayDuration().ToFormattedString(), $"from arriving to the {goal}",
			level, Color.Style.Status.Positive));
	}

	private static void AddTopSpeed(List<RunAward> awards, RunStatistics stats)
	{
		(Level level, double speed) = stats.TopSpeed;

		if (level == null || speed <= 0d)
		{
			return;
		}

		awards.Add(Trophy("TOP SPEED", $"{UiNumbers.Text((int)speed)} km/h", "through a checkpoint", level,
			Color.Style.Text.Yours));
	}

	private static void AddSpotless(List<RunAward> awards, RunStatistics stats)
	{
		List<Level> levels = stats.SpotlessLevels;

		if (levels.Count < _habit)
		{
			return;
		}

		awards.Add(new RunAward("SPOTLESS", UiNumbers.Text(levels.Count), "taken without a crash or a lost wheel", "",
			Uids(levels), Color.Style.Status.Positive, false));
	}

	private static void AddNeverGiveUp(List<RunAward> awards, RunStatistics stats)
	{
		Level level = stats.HardestTaken;

		if (level == null || level.Attempt < _neverGiveUpAttempts)
		{
			return;
		}

		awards.Add(Trophy("NEVER GIVE UP", UiNumbers.Text(level.Attempt), "attempts, and taken in the end", level,
			Color.Style.Status.Positive));
	}

	private static void AddFanClub(List<RunAward> awards, RunStatistics stats)
	{
		(string author, List<Level> levels) = stats.MostBeatenAuthor;

		if (levels == null || levels.Count == 0)
		{
			return;
		}

		awards.Add(new RunAward("FAN CLUB", $"{UiNumbers.Text(levels.Count)}x", "levels taken by", author, Uids(levels),
			Color.Style.Text.AuthorName, false));
	}

	private static void AddSoClose(List<RunAward> awards, RunStatistics stats, string goal)
	{
		Level level = stats.ClosestMiss;

		if (level == null)
		{
			return;
		}

		awards.Add(Fun("SO CLOSE", TimeFormatter.FormatDelta(level.PersonalBestTime - level.TargetTime),
			$"short of the {goal}", level, Color.Style.Status.Warning));
	}

	private static void AddRunnerUp(List<RunAward> awards, RunStatistics stats, RunSettings settings)
	{
		List<Level> levels = stats.RunnerUpLevels;

		if (levels.Count == 0 || !settings.HasSkipMedal)
		{
			return;
		}

		awards.Add(new RunAward("RUNNER-UP", UiNumbers.Text(levels.Count),
			$"levels with {settings.SkipName.ToLowerInvariant()} and nothing more", "", Uids(levels),
			Color.Zeepkist.Medal.Gold, true));
	}

	private static void AddTimeSink(List<RunAward> awards, RunStatistics stats)
	{
		Level level = stats.BiggestTimeSink;

		if (level == null)
		{
			return;
		}

		awards.Add(Fun("TIME SINK", level.GetPlayDuration().ToFormattedString(), "spent on one level", level,
			Color.Style.Status.Bad));
	}

	private static void AddStubborn(List<RunAward> awards, RunStatistics stats)
	{
		Level level = stats.MostAttemptsMissed;

		if (level == null || level.Attempt < _stubbornAttempts)
		{
			return;
		}

		awards.Add(Fun("STUBBORN", UiNumbers.Text(level.Attempt), "attempts, and it still got away", level,
			Color.Style.Status.Warning));
	}

	private static void AddSkipHappy(List<RunAward> awards, RunStatistics stats)
	{
		List<Level> levels = stats.PenaltySkippedLevels;

		if (levels.Count < _habit)
		{
			return;
		}

		awards.Add(new RunAward("SKIP HAPPY", UiNumbers.Text(levels.Count), "skips that cost time", "", Uids(levels),
			Color.Style.Status.Penalty, true));
	}

	private static void AddWrittenOff(List<RunAward> awards, RunStatistics stats)
	{
		List<Level> levels = stats.BrokenLevels;

		if (levels.Count == 0)
		{
			return;
		}

		awards.Add(new RunAward("WRITTEN OFF", UiNumbers.Text(levels.Count),
			levels.Count == 1 ? "level written off as broken" : "levels written off as broken", "", Uids(levels),
			Color.Style.Status.Warning, true));
	}

	private static void AddHaunted(List<RunAward> awards, RunStatistics stats)
	{
		(string author, List<Level> levels) = stats.MostMissedAuthor;

		if (levels == null)
		{
			return;
		}

		awards.Add(new RunAward("HAUNTED", $"{UiNumbers.Text(levels.Count)}x", "levels got away, all by", author,
			Uids(levels), Color.Style.Text.AuthorName, true));
	}

	private static void AddCrashes(List<RunAward> awards, RunStatistics stats)
	{
		int crashes = stats.TotalCrashes;

		if (crashes == 0)
		{
			return;
		}

		awards.Add(new RunAward("CRASH TEST DUMMY", UiNumbers.Text(crashes), crashes == 1 ? "crash" : "crashes", "",
			Uids(stats.CrashedLevels), Color.Style.Status.Bad, true));
	}

	private static void AddWheels(List<RunAward> awards, RunStatistics stats)
	{
		int wheels = stats.TotalWheelsLost;

		if (wheels == 0)
		{
			return;
		}

		awards.Add(new RunAward("WHEEL COLLECTOR", UiNumbers.Text(wheels),
			wheels == 1 ? "wheel left behind" : "wheels left behind", "", Uids(stats.WheelLostLevels),
			Color.Style.Status.Warning, true));
	}

	private static RunAward Trophy(string title, string value, string caption, Level level, Color32 colour)
	{
		return new RunAward(title, value, caption, level.Name, [level.LevelUid], colour, false);
	}

	private static RunAward Fun(string title, string value, string caption, Level level, Color32 colour)
	{
		return new RunAward(title, value, caption, level.Name, [level.LevelUid], colour, true);
	}

	private static List<string> Uids(IEnumerable<Level> levels)
	{
		return levels.Select(level => level.LevelUid).ToList();
	}

	private static string Margin(Level level)
	{
		return TimeFormatter.FormatDelta(-RunStatistics.TargetMargin(level));
	}
}
