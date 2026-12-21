using System.Collections.Generic;
using System.Linq;
using AuthorTimeHunting.Gamemodes;

namespace AuthorTimeHunting.UI.Views;

/// <summary>A run's recap as a few lines of Discord markdown, to paste next to its picture.</summary>
public static class ShareText
{
	/// <summary>How many highlights the text names, the first ones.</summary>
	private const int _maxAwards = 3;

	public static string Of(RunReportView report)
	{
		List<string> lines =
		[
			$"**Author Time Hunting** - {report.PlayerName}",
			ModeLine(report),
			$"**{report.AuthorMedals}x** {report.TargetName} - **{report.GoldMedals}x** "
			+ $"{RunSettings.NameOf(report.SkipMedal)} - **{report.Penalties}x** penalty",
			$"Driven {Row(report, "Driven")} - {Row(report, "Levels Played")} levels - {Row(report, "Attempts")} attempts",
			.. report.Awards.Take(_maxAwards).Select(award => $"> **{award.Title}:** {award.Value} - {award.Caption}")
		];

		return string.Join("\n", lines.Where(line => line != null));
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
		return report.Sections.SelectMany(section => section.Rows).Where(row => row.Label == label)
			.Select(row => row.Value).DefaultIfEmpty("-").First();
	}
}
