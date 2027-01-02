using AuthorTimeHunting.Cards;
using AuthorTimeHunting.Enums;
using AuthorTimeHunting.Util;

namespace AuthorTimeHunting.Gamemodes;

/// <summary>
///     The Start Window's rules for a run, written like a board game's rulebook from its settings: each rule says
///     what to do and why, and an example shows it with numbers. Keywords stand **in bold**, times as the clock
///     shows them.
/// </summary>
public static class RulebookText
{
	/// <summary>The keywords for where the levels come from.</summary>
	public const string RandomLevels = "random levels";

	public const string SetPlaylist = "set playlist";

	private const int _msPerMinute = 60000;

	/// <summary>The one skip of a run where no skip costs time.</summary>
	public static string AnySkip(RunSettings settings)
	{
		if (settings.LifeCount > 0)
		{
			return "Skip any level you do not like. Each one costs a **life**.";
		}

		return "Skip **any level**, as often as you like, at no cost.";
	}

	/// <summary>How often a level may be driven, and whether a tie wins it.</summary>
	public static string Attempts(RunSettings settings)
	{
		string ties = GamemodeRules.Ties(settings);

		return ties == null ? Tries(settings) : $"{Tries(settings)} {ties}";
	}

	public static string BadCard(RunSettings settings)
	{
		if (settings.Duel)
		{
			return "Take a level and throw **1** of **3** at your opponent.";
		}

		return $"Lose most of **{CardEffects.LevelsPerDeal}** levels and pick **1** of **3**. It makes the next levels harder.";
	}

	public static string BrokenIntro()
	{
		return "Some levels are not your fault. For those there is a button of its own: **Broken**.";
	}

	/// <summary>What Broken gives back, and that it is the player's own call.</summary>
	public static string BrokenResult(RunSettings settings)
	{
		string back = settings.Timed ? "and you **get your time back**" : "and the level does not count";

		return $"It costs nothing {back}. ATH cannot check a level, so be honest - it is your call.";
	}

	/// <summary>What the timer starts at, what fills it up, and that 00:00 ends the hunt.</summary>
	public static string Clock(RunSettings settings)
	{
		string clock = $"You start with **{Timer(settings.DurationMs)}**.";

		if (settings.TargetBonusMs > 0)
		{
			clock += $" Every level you win adds **{Timer(settings.TargetBonusMs)}**{Cap(settings)}.";
		}

		return settings.Overtime ?
			$"{clock} At **00:00** the hunt ends. But beware: mid-attempt, **overtime** begins." :
			$"{clock} At **00:00** the hunt ends - even mid-attempt.";
	}

	public static string ClockExample(RunSettings settings)
	{
		return settings.ClockStop switch
		{
			FinishPause.AllCheckpoints => "Example: you cross the finish but missed a checkpoint - the timer keeps running.",
			FinishPause.Never => "Example: you finish and wait at the line - the timer keeps running.",
			_ => "Example: you cross the finish but missed a checkpoint - the timer stops all the same.",
		};
	}

	/// <summary>The hunt's clock as a label: "60:00", "05:00 per Level" or "No Clock".</summary>
	public static string ClockName(RunSettings settings)
	{
		if (settings.Timed)
		{
			return Timer(settings.DurationMs);
		}

		return settings.LevelLimitMinutes > 0 ? $"{Timer(settings.LevelLimitMinutes * _msPerMinute)} per Level" : "No Clock";
	}

	/// <summary>What the clock is to the player, in a line.</summary>
	public static string ClockRole(RunSettings settings)
	{
		if (settings.Timed)
		{
			return "Your **opponent**. At zero, the hunt is over.";
		}

		return settings.LevelLimitMinutes > 0 ?
			"Your time on **every level**. At zero, the level is lost." :
			"Take all the time you need.";
	}

	/// <summary>When the clock runs: everything that is driving, including the mishaps and photo mode.</summary>
	public static string ClockRuns()
	{
		return "While you **drive**, **respawn** or **crash** - and in **photo mode** too.";
	}

	/// <summary>When the clock stops: the finish the rules count, loading, and ATH Pause where it is allowed.</summary>
	public static string ClockStops(RunSettings settings)
	{
		string pause = settings.PauseAllowed ? " and **ATH Pause**" : ". There is **no ATH Pause** in this hunt";

		return settings.ClockStop switch
		{
			FinishPause.AllCheckpoints =>
				$"The moment you **cross the finish** with **every checkpoint**. During **loading**{pause}.",
			FinishPause.Never => $"Not at the finish. Only during **loading**{pause}.",
			_ => $"The moment you **cross the finish**, however you got there. During **loading**{pause}.",
		};
	}

	public static string ConsolationSkip(RunSettings settings)
	{
		if (settings.SkipMedal == HuntMedal.AnyTime)
		{
			return "Missed the target, but you did **finish** the level? You move on **for free**.";
		}

		string article = GamemodeRules.Target(settings.SkipMedal).StartsWith("the ") ? "the " : "";

		return $"Missed the target, but you have {article}**{Keyword(settings.SkipMedal)}**? You move on **for free**.";
	}

	/// <summary>The skip that ends the hunt: a Penalty Skip the clock cannot pay for, or any skip in overtime.</summary>
	public static string FinalSkip(RunSettings settings)
	{
		string doom = "A Penalty Skip that costs more time than you have left **ends the hunt**.";

		return settings.Overtime ? doom + " So does any skip in overtime." : doom;
	}

	/// <summary>What happens in a hunt, roughly, and what ends it early.</summary>
	public static string Flow(RunSettings settings)
	{
		string untimed = settings.LifeCount > 0 ? "until your lives are gone" : "until you are done";
		string until = settings.Timed ? "until the timer hits zero" : untimed;
		string end = GamemodeRules.EndAfter(settings);
		string flow = $"ATH gives you one level after another. Get the target, go to the next level, and keep going {until}.";

		return end == null ? flow : $"{flow} {end}";
	}

	public static string FreeSkip(RunSettings settings)
	{
		if (settings.FreeSkips == 1)
		{
			return "Your **first skip** costs nothing. Save it for a truly hopeless level.";
		}

		return $"Your **first {settings.FreeSkips} skips** cost nothing. Save them for truly hopeless levels.";
	}

	/// <summary>What giving up a level costs, and that running out of attempts does the same where they are limited.</summary>
	public static string GiveUp(RunSettings settings)
	{
		if (settings.LifeCount > 0)
		{
			return "When you **give up** a level or run out of time or attempts on it, you lose a **life**.";
		}

		string penalty = settings.SkipsCost ? ", and maybe a penalty on top" : "";
		string cost = settings.Timed ? $"you **lose time**: what you spent on it{penalty}." : "it does not count for you.";
		string giveUp = $"When you **give up** a level, {cost}";

		return settings.AttemptLimit > 0 ? giveUp + " The same happens when you run out of attempts." : giveUp;
	}

	/// <summary>The hunt in one sentence: what to get, how much of it, in what time and on which levels.</summary>
	public static string Goal(RunSettings settings)
	{
		string levels = settings.RandomPlaylist ? $"on **{RandomLevels}**" : $"from {Playlist(settings)}";
		string medals = settings.HuntsRandomTargets ? "targets" : Medals(settings.Goal);

		if (settings.LifeCount > 0)
		{
			return $"Your goal: get as many **{medals}** as you can {levels} before you run out of **lives**.";
		}

		if (settings.Timed && settings.TargetBonusMs > 0)
		{
			return $"Your goal: get as many **{medals}** as you can {levels}. You start with " +
			       $"**{Timer(settings.DurationMs)}**, and you can win more time.";
		}

		if (settings.Timed)
		{
			return $"Your goal: get as many **{medals}** as you can in **{Timer(settings.DurationMs)}** {levels}.";
		}

		if (!settings.RandomPlaylist)
		{
			string target = settings.HuntsRandomTargets ? "target" : Keyword(settings.Goal);

			return $"Your goal: get the **{target}** on every level {levels}. There is **no clock**.";
		}

		return $"Your goal: get as many **{medals}** as you like {levels}. There is **no clock**.";
	}

	public static string GoodCard(RunSettings settings)
	{
		if (settings.Duel)
		{
			return "Lose a level while you are behind and pick **1** of **3** for yourself.";
		}

		return $"Take most of **{CardEffects.LevelsPerDeal}** levels and pick **1** of **3**. It makes the next levels easier.";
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
			_ => RunSettings.NameOf(medal).ToLowerInvariant() + " medal",
		};
	}

	/// <summary>How long a random level is: its author time is the measure.</summary>
	public static string Length()
	{
		return "The author time is between **0 and 3 minutes**. That tells you how long a level takes.";
	}

	public static string LevelExample(RunSettings settings)
	{
		if (settings.Goal == HuntMedal.AnyTime)
		{
			return "Example: you finish in 02:13.400 - slow, but the level is won.";
		}

		return $"Example: {GamemodeRules.Target(settings.Goal)} is 00:42.150, you finish in 00:41.800 - the level is won.";
	}

	/// <summary>Where the levels come from, in a line.</summary>
	public static string LevelsRole(RunSettings settings)
	{
		return settings.RandomPlaylist ? "Workshop levels, picked by ATH." : $"The levels {PlaylistOf(settings)}.";
	}

	/// <summary>How many levels can be lost.</summary>
	public static string Lives()
	{
		return "Every level you lose costs one. Without any left, the hunt is over.";
	}

	/// <summary>A medal in the plural: "author medals", "world records", "finishes".</summary>
	public static string Medals(HuntMedal medal)
	{
		return medal switch
		{
			HuntMedal.WorldRecord => "world records",
			HuntMedal.AnyTime => "finishes",
			HuntMedal.Author => "author medals",
			HuntMedal.Gold or HuntMedal.Silver or HuntMedal.Bronze => Keyword(medal) + " medals",
			_ => Keyword(medal) + "s",
		};
	}

	public static string MenuLeft()
	{
		return "Open the **ATH Menu**: start a new hunt, look at your History or change the settings.";
	}

	public static string MenuRight()
	{
		return "**Skip** and **Broken** for this level. Under them you pause, restart or end the hunt.";
	}

	/// <summary>What brings the next level after a won one: Autoskip, or the lobby in multiplayer.</summary>
	public static string NextLevel(RunSettings settings, AutoskipMode autoskip)
	{
		if (settings.Multiplayer)
		{
			return "The whole lobby goes to the next level **together**.";
		}

		return settings.AutoskipFor(autoskip) switch
		{
			AutoskipMode.OnRespawn => "Level won? Your **next respawn** brings the next one. To stay, pick Grind This Level.",
			AutoskipMode.OnSuccess => "Level won? The next one comes **by itself**, right after the finish.",
			_ => "Level won? Press **Skip** when you want the next one.",
		};
	}

	/// <summary>Why the timer is there at all, for a timed run.</summary>
	public static string Opponent()
	{
		return "The **timer** is your **opponent**. It wants you to get as few **targets** as possible.";
	}

	/// <summary>Overtime, for a timed run that has it. Null without.</summary>
	public static string Overtime(RunSettings settings)
	{
		if (!settings.Timed || !settings.Overtime)
		{
			return null;
		}

		return
			"At **00:00** you may finish the attempt you are in. Get the **target** and the level still counts. A respawn or " +
			"leaving the game ends the hunt.";
	}

	public static string PauseMenu()
	{
		return "Press **Start** on the controller or **Escape** on the keyboard. ATH stands beside the game's pause menu:";
	}

	public static string PenaltySkip(RunSettings settings)
	{
		return $"Any other skip costs **{PenaltyText.Short(settings)}** of your time. Worth it if the level would take " +
		       "you longer.";
	}

	public static string PlaylistOrder(RunSettings settings)
	{
		return settings.ShufflePlaylist ?
			"The order is **new in every hunt**." :
			"You play them **in the order** of the playlist.";
	}

	/// <summary>What is special about the levels of the hunt's pool. Null when any level will do.</summary>
	public static string Pool(RunSettings settings)
	{
		return settings.Pool switch
		{
			LevelPool.NoRecords => "Only levels that **nobody has driven** yet - no ghosts, no records.",
			LevelPool.Unbeaten => $"Only levels whose **{Keyword(settings.UnbeatenMedal)}** **nobody has beaten** yet.",
			LevelPool.Beaten => $"Only levels whose **{Keyword(settings.BeatenMedal)}** **somebody already has**, so you know " +
			                    "it can be done.",
			_ => null,
		};
	}

	public static string ScoreExample(RunSettings settings)
	{
		return $"Example: you win 20 levels and give up 6 - your result is 20 {Medals(settings.Goal)}.";
	}

	/// <summary>Why skipping is allowed, and which skip ATH picks.</summary>
	public static string SkipIntro(RunSettings settings)
	{
		const string intro = "You do not have to win every level. Giving one up is called a **skip**.";

		return settings.SkipsCost ? $"{intro} ATH always takes the **cheapest** one you have:" : intro;
	}

	/// <summary>The ways to skip without the pause menu.</summary>
	public static string SkipWays()
	{
		return "The Hunt Bar has **Skip** and **Broken** too. In the chat, type **/fs** or **/ath broken**.";
	}

	/// <summary>Where the levels come from.</summary>
	public static string Source(RunSettings settings)
	{
		string adventure = settings.MixesAdventure ? " and the game's adventure" : "";

		return settings.RandomPlaylist ?
			$"ATH picks **{RandomLevels}** from the Steam Workshop{adventure}. You never know what comes next." :
			$"The levels come from {Playlist(settings)}, one after another.";
	}

	/// <summary>The target and where it comes from. GTR's medals fall back to the author time where it has none.</summary>
	public static string Target(RunSettings settings)
	{
		if (settings.HuntsRandomTargets)
		{
			return "Every level has its **own** target, from bronze up to the world record. ATH draws it.";
		}

		return settings.Goal switch
		{
			HuntMedal.Author => "The **author time** is the time the level's builder drove to validate it, like in " +
			                    "Trackmania. Beat it, and the medal is yours.",
			HuntMedal.Expert => "Beat the **expert medal** to win a level. GTR sets it a step above the author time.",
			HuntMedal.Apex => "Beat the **apex medal** to win a level: the top medal GTR sets, above the expert medal.",
			HuntMedal.WorldRecord => "Beat the **world record** to win a level: the fastest time anyone has driven." +
			                         (settings.AnyTimeSetsRecord ? " Where there is none yet, any finish wins it." : ""),
			HuntMedal.AnyTime => "**Finish** a level to win it. The time does not matter.",
			_ => $"Beat the time of the **{Keyword(settings.Goal)}** medal to win a level.",
		};
	}

	/// <summary>What a target is, and which one this hunt has.</summary>
	public static string Targets(RunSettings settings)
	{
		if (settings.HuntsRandomTargets)
		{
			return
				"Every hunt has a target: a medal, the world record or just the finish. In this hunt it is **another one on every level**.";
		}

		return "Every hunt has a target: a medal, the world record or just the finish. In this hunt it is: " +
		       $"**{Keyword(settings.Goal)}**.";
	}

	/// <summary>A time as the clock shows it: "60:00", "05:00", "01:00:00".</summary>
	public static string Timer(int milliseconds)
	{
		return TimeFormatter.FormatDuration(milliseconds);
	}

	/// <summary>When a level is won.</summary>
	public static string Won()
	{
		return "Once you have the **target**, you have **won** the level.";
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
		return settings.PlaylistName == null ? $"your **{SetPlaylist}**" : $"the **{SetPlaylist}** **'{settings.PlaylistName}'**";
	}

	private static string PlaylistOf(RunSettings settings)
	{
		return settings.PlaylistName == null ? "you picked" : $"of **'{settings.PlaylistName}'**";
	}

	private static string Tries(RunSettings settings)
	{
		if (settings.LevelLimitMinutes > 0 && settings.AttemptLimit == 0)
		{
			return $"Drive it as often as you like in **{Timer(settings.LevelLimitMinutes * _msPerMinute)}**.";
		}

		return settings.AttemptLimit switch
		{
			0 => "Drive it **as often as you like** - respawning is free.",
			1 => "You get **one attempt**. Respawn, and ATH skips the level.",
			_ => $"You get **{settings.AttemptLimit} attempts**. Respawn after the last, and ATH skips the level.",
		};
	}
}
