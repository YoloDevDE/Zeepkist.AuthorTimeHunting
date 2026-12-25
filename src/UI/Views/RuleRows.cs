using System.Collections.Generic;
using AuthorTimeHunting.Gamemodes;
using AuthorTimeHunting.Util;

namespace AuthorTimeHunting.UI.Views;

/// <summary>A run's rules as short label and value rows, for the RULES card of the recap.</summary>
public static class RuleRows
{
	public static List<ReportRow> Of(RunSettings settings)
	{
		return
		[
			new ReportRow("Target", Target(settings)),
			new ReportRow("Clock", Clock(settings)),
			new ReportRow("Time gain", TimeGain(settings)),
			new ReportRow("Ends after", EndsAfter(settings)),
			new ReportRow("Levels", Levels(settings)),
			new ReportRow("Per skip", PerSkip(settings)),
			new ReportRow("Free skips", settings.Timed ? settings.FreeSkips.ToString() : "every skip")
		];
	}

	private static string Target(RunSettings settings)
	{
		return settings.TiesCount ? settings.GoalName : $"{settings.GoalName}, ties lose";
	}

	private static string Clock(RunSettings settings)
	{
		if (!settings.Timed)
		{
			return "none";
		}

		string overtime = settings.Overtime ? ", overtime" : "";
		return TimeFormatter.FormatDuration(settings.DurationMs) + overtime;
	}

	/// <summary>The time a medal puts back, the medal, and the cap: "+3:00 for Author Time, max 15:00".</summary>
	private static string TimeGain(RunSettings settings)
	{
		if (!settings.Timed || settings.TargetBonusMs <= 0)
		{
			return "-";
		}

		string cap = settings.ClockCapMs > 0 ? $", max {TimeFormatter.FormatDuration(settings.ClockCapMs)}" : "";

		return $"+{TimeFormatter.FormatDuration(settings.TargetBonusMs)} for {RunSettings.NameOf(settings.BonusMedal)}{cap}";
	}

	private static string EndsAfter(RunSettings settings)
	{
		if (settings.EndTargets > 0 && settings.EndLevels > 0)
		{
			return $"{settings.EndTargets} targets or {settings.EndLevels} levels";
		}

		if (settings.EndTargets > 0)
		{
			return $"{settings.EndTargets} targets";
		}

		return settings.EndLevels > 0 ? $"{settings.EndLevels} levels" : "-";
	}

	private static string Levels(RunSettings settings)
	{
		if (!settings.RandomPlaylist)
		{
			string order = settings.ShufflePlaylist ? ", random order" : "";

			return settings.PlaylistEnd switch
			{
				PlaylistEnd.StartOver => "Playlist, starts over",
				PlaylistEnd.Missed => "Playlist, missed ones again",
				_ => "Playlist"
			} + order;
		}

		string repeats = settings.RejectDuplicateLevels ? "" : ", repeats";

		return settings.Pool switch
		{
			LevelPool.NoRecords => "Random, uncharted",
			LevelPool.UnbeatenAuthor => "Random, unbeaten",
			LevelPool.WithMedals => "Random, with medals",
			_ => "Random"
		} + repeats;
	}

	private static string PerSkip(RunSettings settings)
	{
		if (!settings.Timed || settings.PenaltyTimeMs <= 0)
		{
			return "free";
		}

		return "-" + TimeFormatter.FormatDuration(settings.PenaltyTimeMs);
	}
}
