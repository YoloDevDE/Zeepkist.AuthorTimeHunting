using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using AuthorTimeHunting.History;
using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.Util;

namespace AuthorTimeHunting.Trophies;

/// <summary>The stats over every hunt in the history: what they add up to, and the best any of them did.</summary>
public static class CareerStats
{
	/// <summary>The totals first, then the bests. Empty while the history has no hunt.</summary>
	public static List<RunAward> From(IReadOnlyList<RunRecord> records)
	{
		if (records.Count == 0)
		{
			return [];
		}

		List<RunLevelRecord> levels = records.SelectMany(record => record.Levels ?? []).ToList();
		List<RunAwardRecord> awards = records.SelectMany(record => record.Awards ?? []).ToList();
		List<RunAward> stats =
		[
			Total(TrophyCatalog.Hunts, UiNumbers.Text(records.Count), "hunts played"),
			Total(TrophyCatalog.LevelsPlayed, UiNumbers.Text(records.Sum(record => record.LevelsPlayed)), "levels"),
			Total(TrophyCatalog.TargetsTaken, UiNumbers.Text(records.Sum(record => record.AuthorMedals)), "targets"),
			Total(TrophyCatalog.TotalAttempts, UiNumbers.Text(records.Sum(record => record.TotalAttempts)), "attempts"),
			Total(
				TrophyCatalog.TimeDriven,
				TimeSpan.FromMilliseconds(records.Sum(record => record.DrivenMs)).ToFormattedString(),
				"on the road"
			),
			Total(TrophyCatalog.TotalCrashes, UiNumbers.Text(levels.Sum(level => level.Crashes)), "crashes"),
		];

		AddDistance(stats, awards);
		AddBestHunt(stats, records);
		AddWins(stats, levels);
		AddBest(stats, awards, TrophyCatalog.TopSpeed);
		AddBest(stats, awards, TrophyCatalog.LongestAirtime);

		return stats;
	}

	/// <summary>The stat of <paramref name="kind" /> with the highest number, as that hunt saved it.</summary>
	private static void AddBest(List<RunAward> stats, List<RunAwardRecord> awards, TrophyKind kind)
	{
		RunAwardRecord best = awards.Where(award => award.Title == kind.Title)
			.OrderByDescending(award => Number(award.Value))
			.FirstOrDefault();

		if (best == null)
		{
			return;
		}

		stats.Add(
			new RunAward(
				kind,
				best.Value,
				"best of every hunt",
				best.Detail,
				best.LevelUids ?? [],
				TrophyCatalog.ColorOf(TrophyTier.Stats)
			)
		);
	}

	private static void AddBestHunt(List<RunAward> stats, IReadOnlyList<RunRecord> records)
	{
		RunRecord best = records.Where(record => !record.Invalid)
			.OrderByDescending(record => record.AuthorMedals)
			.FirstOrDefault();

		if (best == null || best.AuthorMedals == 0)
		{
			return;
		}

		stats.Add(
			new RunAward(
				TrophyCatalog.BestHunt,
				UiNumbers.Text(best.AuthorMedals),
				$"{UiNumbers.Noun(best.AuthorMedals, "target")} in one hunt",
				best.EndedAt.ToString("yyyy-MM-dd"),
				[],
				TrophyCatalog.ColorOf(TrophyTier.Stats)
			)
		);
	}

	/// <summary>The distance stats of every hunt added up. Nothing before any hunt kept its distance.</summary>
	private static void AddDistance(List<RunAward> stats, List<RunAwardRecord> awards)
	{
		double km = awards.Where(award => award.Title == TrophyCatalog.Distance.Title).Sum(award => Number(award.Value));

		if (km <= 0d)
		{
			return;
		}

		stats.Add(Total(TrophyCatalog.TotalDistance, $"{km.ToString("0.0", CultureInfo.InvariantCulture)} km", "driven"));
	}

	/// <summary>The closest and the biggest win of every level ever beaten.</summary>
	private static void AddWins(List<RunAward> stats, List<RunLevelRecord> levels)
	{
		List<RunLevelRecord> beaten = levels.Where(level => level.PersonalBest >= 0 && level.TargetTime < TimeFormatter.NoLimit)
			.Where(level => Margin(level) > 0d)
			.ToList();

		if (beaten.Count == 0)
		{
			return;
		}

		stats.Add(Win(TrophyCatalog.ClosestWin, beaten.OrderBy(Margin).First()));
		stats.Add(Win(TrophyCatalog.BiggestWin, beaten.OrderByDescending(Margin).First()));
	}

	/// <summary>How far under its target the level's best run was; the author time for a run saved before targets.</summary>
	private static double Margin(RunLevelRecord level)
	{
		double target = level.TargetTime > 0d ? level.TargetTime : level.AuthorTime;

		return target - level.PersonalBest;
	}

	/// <summary>The number a stat's value starts with, like 12.3 of "12.3 km". 0 when it has none.</summary>
	private static double Number(string value)
	{
		string first = (value ?? "").Split(' ')[0];

		return double.TryParse(first, NumberStyles.Float, CultureInfo.InvariantCulture, out double number) ? number : 0d;
	}

	private static RunAward Total(TrophyKind kind, string value, string caption)
	{
		return new RunAward(kind, value, caption, "over every hunt", [], TrophyCatalog.ColorOf(TrophyTier.Stats));
	}

	private static RunAward Win(TrophyKind kind, RunLevelRecord level)
	{
		return new RunAward(
			kind,
			TimeFormatter.FormatDelta(-Margin(level)),
			"under the target",
			level.Name,
			[level.Uid],
			TrophyCatalog.ColorOf(TrophyTier.Stats)
		);
	}
}
