using System.Collections.Generic;
using System.Linq;
using AuthorTimeHunting.Cards;
using AuthorTimeHunting.Gamemodes;
using AuthorTimeHunting.Util;

namespace AuthorTimeHunting.History;

/// <summary>A run's rules as short label and value rows, for the RULES card of the recap.</summary>
public static class RuleRows
{
	private const int _msPerMinute = 60000;

	public const string PlayersLabel = "Players";

	public const string TargetLabel = "Target";

	public const string ClockLabel = "Clock";

	public const string TimeGainLabel = "Time gain";

	public const string EndsAfterLabel = "Ends after";

	public const string LivesLabel = "Lives";

	public const string CardsLabel = "Cards";

	public const string LevelsLabel = "Levels";

	public const string LevelTimeLabel = "Time per Level";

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
			new ReportRow(LivesLabel, settings.LifeCount > 0 ? settings.LifeCount.ToString() : "-"),
			new ReportRow(CardsLabel, CardsText(settings)),
			new ReportRow(LevelsLabel, Levels(settings)),
			new ReportRow(LevelTimeLabel, LevelTime(settings)),
			new ReportRow(AttemptsLabel, settings.AttemptLimit > 0 ? settings.AttemptLimit.ToString() : "unlimited"),
			new ReportRow(PerSkipLabel, PerSkip(settings)),
			new ReportRow(FreeSkipsLabel, FreeSkips(settings))
		];
	}

	private static string FreeSkips(RunSettings settings)
	{
		if (settings.SkipsCost)
		{
			return settings.FreeSkips.ToString();
		}

		return settings.LifeCount > 0 ? "-" : "every skip";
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
				PlaylistEnd.RandomLevels => "Playlist, then random",
				PlaylistEnd.AdventureLevels => "Playlist, then adventure",
				_ => "Playlist"
			} + order;
		}

		string adventure = settings.MixesAdventure ? ", adventure" : "";
		string repeats = settings.RejectDuplicateLevels ? "" : ", repeats";
		string extras = adventure + repeats + Records(settings) + Lengths(settings);

		return settings.Pool switch
		{
			LevelPool.NoRecords => "Random, no records",
			LevelPool.Unbeaten => $"Random, unbeaten {RunSettings.LabelOf(settings.UnbeatenMedal)}",
			LevelPool.Beaten => $"Random, beaten {RunSettings.LabelOf(settings.BeatenMedal)}",
			_ => "Random"
		} + extras;
	}

	private static string CardsText(RunSettings settings)
	{
		if (!settings.DealsCards)
		{
			return "-";
		}

		return settings.Duel ? "1 of 3 after a level" : $"1 of 3 after {CardEffects.LevelsPerDeal} levels";
	}

	private static string LevelTime(RunSettings settings)
	{
		return settings.LevelLimitMinutes > 0 ? TimeFormatter.FormatDuration(settings.LevelLimitMinutes * _msPerMinute) : "-";
	}

	/// <summary>What the records leave out: ", new to you, 10-50 records", or nothing.</summary>
	private static string Records(RunSettings settings)
	{
		string fresh = settings.LeavesOutDriven ? ", new to you" : "";

		if (!settings.HasRecordRange || (settings.LeastRecords == 0 && settings.MostRecords == 0))
		{
			return fresh;
		}

		string range = settings.MostRecords > 0 ? $"{settings.LeastRecords}-{settings.MostRecords}" : $"{settings.LeastRecords}+";

		return $"{fresh}, {range} records";
	}

	/// <summary>The author times a card allows: ", up to 30s", ", 60s or more", or nothing.</summary>
	private static string Lengths(RunSettings settings)
	{
		if (settings.MostAuthorSeconds > 0)
		{
			return $", up to {settings.MostAuthorSeconds}s";
		}

		return settings.LeastAuthorSeconds > 0 ? $", {settings.LeastAuthorSeconds}s or more" : "";
	}

	private static string PerSkip(RunSettings settings)
	{
		if (!settings.SkipsCost && settings.LifeCount > 0)
		{
			return "1 life";
		}

		if (!settings.SkipsCost)
		{
			return "free";
		}

		return "-" + PenaltyText.Short(settings);
	}
}
