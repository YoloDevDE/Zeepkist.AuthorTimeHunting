using System.Collections.Generic;
using System.Linq;
using AuthorTimeHunting.Gamemodes;
using AuthorTimeHunting.Util;

namespace AuthorTimeHunting.History;

/// <summary>A run's rules as short label and value rows, for the RULES card of the recap.</summary>
public static class RuleRows
{
	public const string PlayersLabel = "Players";

	public const string TargetLabel = "Target";

	public const string ClockLabel = "Clock";

	public const string TimeGainLabel = "Time gain";

	public const string EndsAfterLabel = "Ends after";

	public const string LevelsLabel = "Levels";

	public const string AttemptsLabel = "Attempts per Level";

	public const string PerSkipLabel = "Per skip";

	public const string FreeSkipsLabel = "Free skips";

	public static List<ReportRow> Of(RunSettings settings)
	{
		return
		[
			new ReportRow(TargetLabel, Target(settings)),
			new ReportRow(ClockLabel, Clock(settings)),
			new ReportRow(TimeGainLabel, TimeGain(settings)),
			new ReportRow(EndsAfterLabel, EndsAfter(settings)),
			new ReportRow(LevelsLabel, Levels(settings)),
			new ReportRow(AttemptsLabel, settings.AttemptLimit > 0 ? settings.AttemptLimit.ToString() : "unlimited"),
			new ReportRow(PerSkipLabel, PerSkip(settings)),
			new ReportRow(FreeSkipsLabel, settings.SkipsCost ? settings.FreeSkips.ToString() : "every skip")
		];
	}

	/// <summary>The rules that say something, for tiles under a heading that names the target already.</summary>
	public static List<ReportRow> Shown(RunSettings settings)
	{
		return Of(settings).Where(row => row.Value != "-" && row.Label != TargetLabel).ToList();
	}

	/// <summary>The medal to beat, and what counts when nobody has it or a time ties it.</summary>
	public static string Target(RunSettings settings)
	{
		string ties = GamemodeRules.Ties(settings) == null ? "" : ", ties lose";

		return settings.GoalName + WithoutRecord(settings) + ties;
	}

	private static string WithoutRecord(RunSettings settings)
	{
		if (settings.AnyTimeSetsRecord)
		{
			return ", any time if none";
		}

		return settings.LeavesOutUnrecorded ? ", records only" : "";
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
			return $"{settings.EndTargets} targets or {EndLevels(settings)}";
		}

		if (settings.EndTargets > 0)
		{
			return $"{settings.EndTargets} targets";
		}

		return settings.EndLevels > 0 ? EndLevels(settings) : "-";
	}

	private static string EndLevels(RunSettings settings)
	{
		return $"{settings.EndLevels} levels{(settings.EndCountsBroken ? ", broken too" : "")}";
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
			LevelPool.NoRecords => "Random, no records",
			LevelPool.Unbeaten => $"Random, unbeaten {RunSettings.LabelOf(settings.UnbeatenMedal)}",
			LevelPool.Beaten => $"Random, beaten {RunSettings.LabelOf(settings.BeatenMedal)}",
			_ => "Random"
		} + repeats;
	}

	private static string PerSkip(RunSettings settings)
	{
		if (!settings.SkipsCost)
		{
			return "free";
		}

		return "-" + PenaltyText.Short(settings);
	}
}
