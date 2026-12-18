using System.Collections.Generic;
using AuthorTimeHunting.Entities;
using AuthorTimeHunting.States.Ath;
using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.Util;
using UnityEngine;

namespace AuthorTimeHunting.UI.Views;

/// <summary>
///     The highlights of a run, the way a party game hands out its prizes at the end: what went well first, then
///     the ones to laugh about. Only what actually happened gets one.
/// </summary>
public static class RunAwards
{
	/// <summary>Fewer attempts than this on one level is not worth a prize for stubbornness.</summary>
	private const int _stubbornAttempts = 5;

	public static IReadOnlyList<RunAward> Build(AthCtx ctx)
	{
		RunStatistics stats = new(ctx.Levels);
		List<RunAward> awards = [];

		AddOvertime(awards, ctx);
		AddFirstTry(awards, stats);
		AddMargins(awards, stats);
		AddSpeedrun(awards, stats);
		AddStreak(awards, stats);
		AddTopSpeed(awards, stats);
		AddFanClub(awards, stats);
		AddTimeSink(awards, stats);
		AddStubborn(awards, stats);
		AddCrashes(awards, stats);
		AddWheels(awards, stats);

		return awards;
	}

	private static void AddOvertime(List<RunAward> awards, AthCtx ctx)
	{
		Level level = ctx.CurrentLevel;

		if (!ctx.Overtime || level == null || !level.AuthorTimeAcquired)
		{
			return;
		}

		awards.Add(new RunAward("OVERTIME HERO", "0:00", "author time taken after the clock ran out", level.Name,
			level.LevelUid, Color.Zeepkist.Medal.AuthorText));
	}

	private static void AddFirstTry(List<RunAward> awards, RunStatistics stats)
	{
		int count = stats.OneShotAuthorTimes;

		if (count == 0)
		{
			return;
		}

		awards.Add(new RunAward("FIRST TRY", UiNumbers.Text(count),
			count == 1 ? "author time on the first attempt" : "author times on the first attempt", "", "",
			Color.Style.Status.Positive));
	}

	/// <summary>The closest author time, and the one beaten by the most when that is another level.</summary>
	private static void AddMargins(List<RunAward> awards, RunStatistics stats)
	{
		Level closest = stats.ClosestAuthorTime;

		if (closest == null)
		{
			return;
		}

		awards.Add(new RunAward("PHOTO FINISH", Margin(closest), "under the author time", closest.Name,
			closest.LevelUid, Color.Zeepkist.Medal.AuthorText));

		Level biggest = stats.BiggestAuthorMargin;

		if (ReferenceEquals(biggest, closest))
		{
			return;
		}

		awards.Add(new RunAward("CRUSHED IT", Margin(biggest), "under the author time", biggest.Name,
			biggest.LevelUid, Color.Style.Status.Positive));
	}

	private static void AddSpeedrun(List<RunAward> awards, RunStatistics stats)
	{
		Level level = stats.FastestAuthorTime;

		if (level == null)
		{
			return;
		}

		awards.Add(new RunAward("SPEEDRUNNER", level.GetPlayDuration().ToFormattedString(),
			"from arriving to the author time", level.Name, level.LevelUid, Color.Style.Status.Positive));
	}

	private static void AddStreak(List<RunAward> awards, RunStatistics stats)
	{
		int streak = stats.LongestAuthorStreak;

		if (streak < 2)
		{
			return;
		}

		awards.Add(new RunAward("HOT STREAK", UiNumbers.Text(streak), "author times in a row", "", "",
			Color.Style.Status.Positive));
	}

	private static void AddTopSpeed(List<RunAward> awards, RunStatistics stats)
	{
		(Level level, double speed) = stats.TopSpeed;

		if (level == null || speed <= 0d)
		{
			return;
		}

		awards.Add(new RunAward("TOP SPEED", $"{UiNumbers.Text((int)speed)} km/h", "through a checkpoint",
			level.Name, level.LevelUid, Color.Style.Text.Yours));
	}

	private static void AddFanClub(List<RunAward> awards, RunStatistics stats)
	{
		(string author, List<Level> levels) = stats.MostBeatenAuthor;

		if (levels == null || levels.Count == 0)
		{
			return;
		}

		awards.Add(new RunAward("FAN CLUB", $"{UiNumbers.Text(levels.Count)}x", "author times on levels by", author, "",
			Color.Style.Text.AuthorName));
	}

	private static void AddTimeSink(List<RunAward> awards, RunStatistics stats)
	{
		Level level = stats.BiggestTimeSink;

		if (level == null)
		{
			return;
		}

		awards.Add(new RunAward("TIME SINK", level.GetPlayDuration().ToFormattedString(), "spent on one level",
			level.Name, level.LevelUid, Color.Style.Status.Bad));
	}

	private static void AddStubborn(List<RunAward> awards, RunStatistics stats)
	{
		Level level = stats.MostAttempts;

		if (level == null || level.Attempt < _stubbornAttempts)
		{
			return;
		}

		awards.Add(new RunAward("STUBBORN", UiNumbers.Text(level.Attempt), "attempts on one level", level.Name,
			level.LevelUid, Color.Style.Status.Warning));
	}

	private static void AddCrashes(List<RunAward> awards, RunStatistics stats)
	{
		int crashes = stats.TotalCrashes;

		if (crashes == 0)
		{
			return;
		}

		awards.Add(new RunAward("CRASH TEST DUMMY", UiNumbers.Text(crashes), crashes == 1 ? "crash" : "crashes", "", "",
			Color.Style.Status.Bad));
	}

	private static void AddWheels(List<RunAward> awards, RunStatistics stats)
	{
		int wheels = stats.TotalWheelsLost;

		if (wheels == 0)
		{
			return;
		}

		awards.Add(new RunAward("WHEEL COLLECTOR", UiNumbers.Text(wheels),
			wheels == 1 ? "wheel left behind" : "wheels left behind", "", "", Color.Style.Status.Warning));
	}

	private static string Margin(Level level)
	{
		return TimeFormatter.FormatDelta(-RunStatistics.AuthorMargin(level));
	}
}
