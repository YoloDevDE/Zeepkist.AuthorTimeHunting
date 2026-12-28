using System.Collections.Generic;

namespace AuthorTimeHunting.Gamemodes;

/// <summary>The rules of a run in plain sentences, written from its settings, as the Start Window lists them.</summary>
public static class GamemodeRules
{
	public static IReadOnlyList<string> Of(RunSettings settings)
	{
		List<string> rules = [Clock(settings)];

		AddIfAny(rules, Bonus(settings));
		AddIfAny(rules, ClockEnd(settings));
		AddIfAny(rules, EndAfter(settings));
		rules.Add(Levels(settings));
		AddIfAny(rules, PlaylistThrough(settings));
		rules.Add($"Beat {Target(settings.Goal)} and the next level {(settings.RandomPlaylist ? "is drawn" : "loads")}.");
		AddIfAny(rules, Ties(settings));
		AddIfAny(rules, Attempts(settings));
		rules.AddRange(Skips(settings));

		if (settings.RandomPlaylist && settings.RejectDuplicateLevels)
		{
			rules.Add("No level is played twice in the same run.");
		}

		AddIfAny(rules, Rerolls(settings));
		AddIfAny(rules, FinishStop(settings));
		AddIfAny(rules, NoPause(settings));

		return rules;
	}

	/// <summary>A medal as the object of "beat": "the author time", "gold", "the apex medal".</summary>
	public static string Target(HuntMedal medal)
	{
		return medal switch
		{
			HuntMedal.WorldRecord => "the world record",
			HuntMedal.Apex => "the apex medal",
			HuntMedal.Expert => "the expert medal",
			HuntMedal.Author => "the author time",
			HuntMedal.Silver => "silver",
			HuntMedal.Bronze => "bronze",
			HuntMedal.AnyTime => "any time",
			_ => "gold"
		};
	}

	/// <summary>What the target asks of a level, in a sentence or two.</summary>
	public static string Goal(RunSettings settings)
	{
		return settings.Goal switch
		{
			HuntMedal.WorldRecord => "Beat the fastest time anyone has driven on the level, as GTR knows it. Where GTR "
			                         + "has no record, the author time stands in.",
			HuntMedal.Apex => "Beat the apex medal GTR sets above the expert medal. Where GTR has none, the author time "
			                  + "stands in.",
			HuntMedal.Expert => "Beat the expert medal GTR sets above the author time. Where GTR has none, the author "
			                    + "time stands in.",
			HuntMedal.Author => "Beat the time the level's builder drove to publish it.",
			HuntMedal.AnyTime => "Finish the level, however slow. For levels nobody has driven yet, like uncharted ones.",
			_ => $"Beat the level's {Target(settings.Goal)} medal."
		};
	}

	public static string Clock(RunSettings settings)
	{
		if (!settings.Timed)
		{
			return "There is no clock. The hunt runs until it is through, or you end it.";
		}

		if (settings.TargetBonusMs > 0)
		{
			return $"You start with {Span(settings.DurationMs)}.";
		}

		return $"You get {Span(settings.DurationMs)}.";
	}

	public static string Bonus(RunSettings settings)
	{
		if (!settings.Timed || settings.TargetBonusMs <= 0)
		{
			return null;
		}

		string gain = $"Beat {Target(settings.BonusMedal)} and you get {Span(settings.TargetBonusMs)} back on the "
		              + "clock, once a level";

		if (settings.ClockCapMs <= 0)
		{
			return gain + ".";
		}

		return $"{gain} - but it never holds more than {Span(settings.ClockCapMs)}.";
	}

	public static string ClockEnd(RunSettings settings)
	{
		if (!settings.Timed)
		{
			return null;
		}

		if (!settings.Overtime)
		{
			return "When the clock hits zero, the hunt is over - even in the middle of a run.";
		}

		return $"When the clock hits zero mid-run, you are in overtime: finish under {Target(settings.Goal)} to still "
		       + "take it. Once it is out of reach, or on a respawn, the hunt ends.";
	}

	/// <summary>The counts that end the hunt, the first one reached: "The hunt ends after 10 targets or 20 levels."</summary>
	public static string EndAfter(RunSettings settings)
	{
		string targets = settings.EndTargets == 1 ? "the first target" : $"{settings.EndTargets} targets";
		string broken = settings.EndCountsBroken ? ", broken ones included" : "";
		string levels = (settings.EndLevels == 1 ? "the first level" : $"{settings.EndLevels} levels") + broken;

		if (settings.EndTargets > 0 && settings.EndLevels > 0)
		{
			return $"The hunt ends after {targets} or {levels}, whichever comes first.";
		}

		if (settings.EndTargets > 0)
		{
			return $"The hunt ends after {targets}.";
		}

		return settings.EndLevels > 0 ? $"The hunt ends after {levels}." : null;
	}

	public static string PlaylistThrough(RunSettings settings)
	{
		if (settings.RandomPlaylist)
		{
			return null;
		}

		return settings.PlaylistEnd switch
		{
			PlaylistEnd.StartOver => "After its last level the playlist starts over.",
			PlaylistEnd.Missed => "After its last level the playlist starts over with only the levels you missed, until "
			                      + "every one is taken.",
			_ => "Its last level ends the hunt."
		};
	}

	public static string Ties(RunSettings settings)
	{
		return settings.TiesCount ? null : $"A tie with {Target(settings.Goal)} is not enough: beat it.";
	}

	/// <summary>How a level is lost. Null without a limit.</summary>
	public static string Attempts(RunSettings settings)
	{
		if (settings.AttemptLimit <= 0)
		{
			return null;
		}

		string attempts = Count(settings.AttemptLimit, "attempt");

		return $"You get {attempts} per level. Respawn after the last one and the level is lost: ATH skips it for you. "
		       + "The last one cannot be paused.";
	}

	public static string Levels(RunSettings settings)
	{
		if (!settings.RandomPlaylist)
		{
			string order = settings.ShufflePlaylist ? "in a new random order every run" : "in its order";

			return $"The levels come from {Playlist(settings)}, {order}.";
		}

		return settings.Pool switch
		{
			LevelPool.NoRecords => "Random workshop levels without a single record on GTR.",
			LevelPool.Unbeaten => "Random workshop levels whose world record on GTR is still slower than "
			                      + $"{Target(settings.UnbeatenMedal)}.",
			LevelPool.WithMedals when settings.Goal == HuntMedal.WorldRecord =>
				"Random workshop levels that GTR has a world record and medals for.",
			LevelPool.WithMedals => $"Random workshop levels that GTR has {RunSettings.NameOf(settings.Goal).ToLower()} "
			                        + "medals for.",
			_ => "Random workshop levels, drops included, none of them longer than a three-minute author time."
		};
	}

	public static IEnumerable<string> Skips(RunSettings settings)
	{
		if (!settings.SkipsCost)
		{
			return ["Every skip is free."];
		}

		string penalty = PenaltyText.Long(settings);
		string freeMedal = settings.HasSkipMedal ?
			$"Consolation Skip: beat only {Target(settings.SkipMedal)} and you may skip on for free." :
			"There is no Consolation Skip: no medal under the target skips for free.";

		return settings.FreeSkips switch
		{
			0 => [freeMedal, $"Any other skip costs {penalty} off the clock."],
			1 => [$"{freeMedal} So may the first skip of the run.", $"Any skip after that costs {penalty} off the clock."],
			_ =>
			[
				$"{freeMedal} So may {settings.FreeSkips} skips of your choice.",
				$"Any skip after that costs {penalty} off the clock."
			]
		};
	}

	/// <summary>How often the first level may be drawn anew, for a singleplayer hunt on random levels only.</summary>
	public static string Rerolls(RunSettings settings)
	{
		if (!settings.RandomPlaylist || settings.Multiplayer)
		{
			return null;
		}

		return settings.Rerolls switch
		{
			0 => "The first level drawn is the one you play.",
			1 => "You may reroll the first level once.",
			_ => $"You may reroll the first level {settings.Rerolls} times."
		};
	}

	/// <summary>Which finish stops the clock. Null in multiplayer, where the lobby's clock never stops for one player.</summary>
	public static string FinishStop(RunSettings settings)
	{
		if (settings.Multiplayer)
		{
			return null;
		}

		return settings.FinishPause switch
		{
			FinishPause.AllCheckpoints => "Only a finish with every checkpoint stops the clock until you respawn.",
			FinishPause.Never => "The clock runs on at the finish too.",
			_ => "Crossing the finish stops the clock until you respawn, even with a checkpoint missed."
		};
	}

	public static string NoPause(RunSettings settings)
	{
		return settings.PauseAllowed ? null : "There is no ATH Pause: the clock never stops for a break.";
	}

	/// <summary>A span of time in whole units: "15 minutes", "90 seconds", "1 hour 30 minutes", "24 hours".</summary>
	public static string Span(int milliseconds)
	{
		int seconds = milliseconds / 1000;

		if (seconds % 60 != 0)
		{
			return Count(seconds, "second");
		}

		int minutes = seconds / 60;

		if (minutes < 60)
		{
			return Count(minutes, "minute");
		}

		string hours = Count(minutes / 60, "hour");

		return minutes % 60 == 0 ? hours : $"{hours} {Count(minutes % 60, "minute")}";
	}

	private static void AddIfAny(List<string> rules, string rule)
	{
		if (rule == null)
		{
			return;
		}

		rules.Add(rule);
	}

	private static string Playlist(RunSettings settings)
	{
		return settings.PlaylistName == null ? "the playlist you pick" : $"'{settings.PlaylistName}'";
	}

	/// <summary>"1 minute", "2 minutes".</summary>
	private static string Count(int count, string unit)
	{
		return count == 1 ? $"1 {unit}" : $"{count} {unit}s";
	}
}
