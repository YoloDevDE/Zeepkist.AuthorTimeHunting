using AuthorTimeHunting.Util;

namespace AuthorTimeHunting.Gamemodes;

/// <summary>
///     The Start Window's rules for a run, written like a board game's rulebook from its settings: each rule says
///     what to do and why, and an example shows it with numbers. Keywords stand **in bold**, times as the clock
///     shows them.
/// </summary>
public static class RulebookText
{
	/// <summary>What to win: as many levels as the clock allows, all of a playlist, or as many as you like.</summary>
	public static string Goal(RunSettings settings)
	{
		if (settings.Timed && settings.TargetBonusMs > 0)
		{
			return "Keep the hunt **alive** as long as you can. Every level you win buys you time.";
		}

		if (settings.Timed)
		{
			return "Win **as many levels** as you can before the clock runs out.";
		}

		if (!settings.RandomPlaylist)
		{
			return $"Win **every level** of {Playlist(settings)}.";
		}

		return "Win **as many levels** as you like.";
	}

	/// <summary>The target and where it comes from. GTR's medals fall back to the author time where it has none.</summary>
	public static string Target(RunSettings settings)
	{
		return settings.Goal switch
		{
			HuntMedal.Author => "Beat the **author time** to win a level: the time its builder drove to publish it.",
			HuntMedal.Expert => "Beat the **expert medal** to win a level. GTR sets it a step above the author time.",
			HuntMedal.Apex => "Beat the **apex medal** to win a level: the top medal GTR sets, above the expert medal.",
			HuntMedal.WorldRecord => "Beat the **world record** to win a level: the fastest time anyone has driven."
			                         + (settings.AnyTimeSetsRecord ? " Where there is none yet, any finish wins it." : ""),
			HuntMedal.AnyTime => "**Finish** a level to win it. The time does not matter.",
			_ => $"Beat the **{Keyword(settings.Goal)}** to win a level."
		};
	}

	/// <summary>What the clock starts at, what fills it up, and that 00:00 ends the hunt.</summary>
	public static string Clock(RunSettings settings)
	{
		if (!settings.Timed)
		{
			string end = GamemodeRules.EndAfter(settings) ?? GamemodeRules.PlaylistThrough(settings);

			return "There is **no clock**. The hunt goes on until you end it." + (end == null ? "" : " " + end);
		}

		string clock = $"You start with **{Timer(settings.DurationMs)}**.";

		if (settings.TargetBonusMs > 0)
		{
			clock += $" Every level you win adds **{Timer(settings.TargetBonusMs)}**{Cap(settings)}.";
		}

		return settings.Overtime ?
			$"{clock} At **00:00** the hunt ends. But beware: mid-run, **overtime** begins." :
			$"{clock} At **00:00** the hunt ends - even mid-run.";
	}

	/// <summary>When the clock runs: everything that is driving, including the mishaps and photo mode.</summary>
	public static string ClockRuns()
	{
		return "While you **drive**, **respawn** or **crash** - and in **photo mode** too.";
	}

	/// <summary>When the clock stops: the finish the rules count, loading, and ATH Pause where it is allowed.</summary>
	public static string ClockStops(RunSettings settings)
	{
		string pause = settings.PauseAllowed ? " and **ATH Pause**" : "";

		return settings.FinishPause switch
		{
			FinishPause.AllCheckpoints =>
				$"The moment you **cross the finish** with **every checkpoint**. During **loading**{pause}.",
			FinishPause.Never => $"Not at the finish. Only during **loading**{pause}.",
			_ => $"The moment you **cross the finish**, however you got there. During **loading**{pause}."
		};
	}

	public static string ClockExample(RunSettings settings)
	{
		return settings.FinishPause switch
		{
			FinishPause.AllCheckpoints =>
				"Example: you cross the finish but missed a checkpoint - the clock keeps running.",
			FinishPause.Never => "Example: you finish and wait at the line - the clock keeps running.",
			_ => "Example: you cross the finish but missed a checkpoint - the clock stops all the same."
		};
	}

	/// <summary>Where a level comes from.</summary>
	public static string Source(RunSettings settings)
	{
		if (!settings.RandomPlaylist)
		{
			string order = settings.ShufflePlaylist ? "**in a new random order every run**" : "**in its order**";

			return $"The levels come from {Playlist(settings)}, one after another {order}.";
		}

		return settings.Pool switch
		{
			LevelPool.NoRecords => "ATH picks a **random** workshop level that **nobody has driven** yet - no ghosts, no "
			                       + "records.",
			LevelPool.Unbeaten => $"ATH picks a **random** workshop level whose {Keyword(settings.UnbeatenMedal)} **nobody "
			                      + "has beaten** yet.",
			LevelPool.Beaten => $"ATH picks a **random** workshop level whose {Keyword(settings.BeatenMedal)} **somebody "
			                    + "already has** on GTR.",
			_ => "ATH picks a **random** workshop level with an author time of **00:00 to 03:00**."
		};
	}

	/// <summary>How often a level may be driven, and what wins it.</summary>
	public static string Attempts(RunSettings settings)
	{
		string ties = GamemodeRules.Ties(settings);
		string attempts = $"{Tries(settings)} Beat the **{Keyword(settings.Goal)}** to win it.";

		return ties == null ? attempts : $"{attempts} {ties}";
	}

	/// <summary>What happens once a level is won.</summary>
	public static string Next(RunSettings settings)
	{
		const string next = "Then the **next level** loads.";

		return settings.RandomPlaylist && settings.RejectDuplicateLevels ? next + " No level comes up twice." : next;
	}

	public static string LevelExample(RunSettings settings)
	{
		if (settings.Goal == HuntMedal.AnyTime)
		{
			return "Example: you finish in 02:13.400 - slow, but the level is won.";
		}

		return $"Example: the {Keyword(settings.Goal)} is 00:42.150, you finish in 00:41.800 - the level is won.";
	}

	/// <summary>Why skipping is allowed, and how ATH picks a skip, for the chain of skips drawn under it.</summary>
	public static string SkipIntro(RunSettings settings)
	{
		const string intro = "You do not have to win every level.";

		if (!settings.SkipsCost)
		{
			return intro;
		}

		return $"{intro} A skip always takes the **cheapest** one you have, from left to right:";
	}

	/// <summary>Why Broken stands apart from the chain: a button of its own, for what ATH cannot check.</summary>
	public static string BrokenApart()
	{
		return "**Broken** in brackets is your own call, only for the exceptions on its card - ATH cannot check whether "
		       + "a level was cheated.";
	}

	public static string FreeSkip(RunSettings settings)
	{
		if (settings.FreeSkips == 1)
		{
			return "Your **first skip** costs nothing. Save it for a truly hopeless level.";
		}

		return $"Your **first {settings.FreeSkips} skips** cost nothing. Save them for truly hopeless levels.";
	}

	public static string ConsolationSkip(RunSettings settings)
	{
		return $"Missed the target, but you have **{Keyword(settings.SkipMedal)}**? You move on **for free**.";
	}

	public static string PenaltySkip(RunSettings settings)
	{
		return $"Any other skip costs **{PenaltyText.Short(settings)}** of your clock.";
	}

	/// <summary>The skip that ends the hunt: a Penalty Skip the clock cannot pay for, or any skip in overtime.</summary>
	public static string FinalSkip(RunSettings settings)
	{
		string doom = "A Penalty Skip your clock cannot pay for **ends the hunt**.";

		return settings.Overtime ? doom + " So does any skip in overtime." : doom;
	}

	/// <summary>The one skip of a run where every skip is free.</summary>
	public static string AnySkip()
	{
		return "Skip **any level**, as often as you like, at no cost.";
	}

	/// <summary>Broken, for what cannot or should not be driven: Kacky and ZDL levels are a rule of play here.</summary>
	public static string Broken(RunSettings settings)
	{
		const string broken = "The level **cannot be finished**, its author time is **cheated**, or it is a **Kacky** "
		                      + "or **ZDL** level.";

		return settings.Timed ? $"{broken} You move on and **get your time back**." : $"{broken} You move on.";
	}

	/// <summary>When a Penalty Skip pays off, for a run that has one. Null without.</summary>
	public static string SkipExample(RunSettings settings)
	{
		if (!settings.SkipsCost)
		{
			return null;
		}

		string stuck = settings.FreeSkips > 0 ? "your Free Skip is gone, you only have bronze." : "you only have bronze.";

		return $"Example: {stuck} A Penalty Skip costs {PenaltyText.Short(settings)} - worth it if the level would "
		       + "take you longer.";
	}

	public static string SkipWays()
	{
		return "Every way skips the same - ATH picks the skip for you. Use whichever is at hand:";
	}

	public static string ChatSkip()
	{
		return "Type **/fs** to skip, like the game's own skip, or **/ath broken** for Broken.";
	}

	public static string HudSkip()
	{
		return "Press **Skip** or **Broken** on the Run Bar.";
	}

	public static string MenuSkip()
	{
		return "Press **Start** on the controller or **Escape**: the pause menu has **ATH Skip** and **ATH Broken**.";
	}

	/// <summary>Overtime, for a timed run that has it. Null without.</summary>
	public static string Overtime(RunSettings settings)
	{
		if (!settings.Timed || !settings.Overtime)
		{
			return null;
		}

		return $"If the clock reaches **00:00** mid-run, finish that run: beat the **{Keyword(settings.Goal)}** and the "
		       + "level still counts. A respawn ends the hunt.";
	}

	public static string Pause(RunSettings settings)
	{
		if (!settings.PauseAllowed)
		{
			return "**No ATH Pause** in this hunt: the clock never stops for a break.";
		}

		string held = settings.Timed ? "stops the clock" : "pauses the hunt";

		return $"**Pause** in the pause menu or on the Run Bar {held}. The hunt waits until you are back.";
	}

	/// <summary>
	///     A medal as the rules name it, lower case, to match its look in the palette: "author time", "gold",
	///     "expert medal", "world record".
	/// </summary>
	public static string Keyword(HuntMedal medal)
	{
		return medal switch
		{
			HuntMedal.Author => "author time",
			HuntMedal.WorldRecord => "world record",
			HuntMedal.AnyTime => "finish",
			HuntMedal.Gold or HuntMedal.Silver or HuntMedal.Bronze => RunSettings.NameOf(medal).ToLowerInvariant(),
			_ => RunSettings.NameOf(medal).ToLowerInvariant() + " medal"
		};
	}

	/// <summary>A time as the clock shows it: "60:00", "05:00", "01:00:00".</summary>
	public static string Timer(int milliseconds)
	{
		return TimeFormatter.FormatDuration(milliseconds);
	}

	private static string Tries(RunSettings settings)
	{
		return settings.AttemptLimit switch
		{
			0 => "Drive it **as often as you like** - respawning is free.",
			1 => "You get **one attempt**. Respawn, and ATH skips the level.",
			_ => $"You get **{settings.AttemptLimit} attempts**. Respawn after the last, and ATH skips the level."
		};
	}

	private static string Cap(RunSettings settings)
	{
		if (settings.ClockCapMs <= 0)
		{
			return "";
		}

		return $", up to **{Timer(settings.ClockCapMs)}** at most";
	}

	private static string Playlist(RunSettings settings)
	{
		return settings.PlaylistName == null ? "the playlist you picked" : $"**'{settings.PlaylistName}'**";
	}
}
