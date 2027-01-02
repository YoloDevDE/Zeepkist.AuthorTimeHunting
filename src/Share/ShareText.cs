using System.Collections.Generic;
using System.Linq;
using AuthorTimeHunting.Gamemodes;
using AuthorTimeHunting.History;
using AuthorTimeHunting.Trophies;

namespace AuthorTimeHunting.Share;

/// <summary>A run's recap as a few lines of Discord markdown, to paste next to its picture.</summary>
public static class ShareText
{
	/// <summary>How many highlights the text names, the first ones.</summary>
	private const int _maxAwards = 3;

	public static string Of(RunReportView report)
	{
		List<string> lines =
		[
			$"**Author Time Hunting** - {report.PlayerName}", ModeLine(report),
			$"**{report.AuthorMedals}x** {report.TargetName}{SkipMedals(report)} - **{report.Penalties}x** penalty",
			$"Driven {Row(report, "Driven")} - {Row(report, "Levels Played")} levels - {Row(report, "Attempts")} attempts",
			TierLine(report),
			.. report.Awards.Take(_maxAwards)
				.Select(award => award.ForSharing())
				.Select(award => $"> **{award.Kind.SharedTitle}:** {award.Value} - {award.Caption}"),
		];

		return string.Join("\n", lines.Where(line => line != null));
	}

	/// <summary>
	///     The trophy collection as a few lines of Discord markdown: how many are collected, and how many of each tier,
	///     the rarest first. Never how one is earned.
	/// </summary>
	public static string OfCollection(string playerName, IReadOnlyList<TrophyKind> earned, string collection)
	{
		IEnumerable<string> tiers = earned.GroupBy(kind => kind.Tier)
			.OrderByDescending(tier => tier.Key)
			.Select(tier => $"**{tier.Count()}** {tier.Key}");

		return string.Join("\n", $"**Author Time Hunting** - {playerName}", collection, "Trophies: " + string.Join(" - ", tiers));
	}

	/// <summary>The mode and its code, or nothing for a report without a mode.</summary>
	private static string ModeLine(RunReportView report)
	{
		if (string.IsNullOrEmpty(report.Mode))
		{
			return null;
		}

		return string.IsNullOrEmpty(report.RuleCode) ? report.Mode : $"{report.Mode} - `{report.RuleCode}`";
	}

	/// <summary>The value of the report row called <paramref name="label" />, "-" when it has none.</summary>
	private static string Row(RunReportView report, string label)
	{
		return report.Sections.SelectMany(section => section.Rows)
			.Where(row => row.Label == label)
			.Select(row => row.Value)
			.DefaultIfEmpty("-")
			.First();
	}

	private static string SkipMedals(RunReportView report)
	{
		return report.HasSkipMedal ? $" - **{report.GoldMedals}x** {RunSettings.NameOf(report.SkipMedal)}" : "";
	}

	/// <summary>How many trophies of each tier the run earned, the rarest first; nothing without any.</summary>
	private static string TierLine(RunReportView report)
	{
		if (report.Trophies.Count == 0)
		{
			return null;
		}

		IEnumerable<string> tiers = report.Trophies.GroupBy(award => award.Kind.Tier)
			.OrderByDescending(tier => tier.Key)
			.Select(tier => $"**{tier.Count()}** {tier.Key}");

		return "Trophies: " + string.Join(" - ", tiers);
	}
}
