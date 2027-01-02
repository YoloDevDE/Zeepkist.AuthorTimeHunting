using System.Collections.Generic;
using AuthorTimeHunting.Cards;
using AuthorTimeHunting.UI.Toolkit;

namespace AuthorTimeHunting.Gamemodes;

/// <summary>
///     The rules of a run in short sentences, written from its settings, with the formatting of
///     <see cref="UiCardText" />.
/// </summary>
public static class GamemodeRules
{
	/// <summary>When the lobby moves on to the next level.</summary>
	public static string Advance(RunSettings settings)
	{
		return settings.Advance switch
		{
			LevelAdvance.SnipeWindow => Snipe(settings),
			LevelAdvance.FixedTimer => $"Every level runs **{settings.LevelMinutes} min|time**.",
			LevelAdvance.Quota => $"The next level comes once {Quota(settings)} have it{LevelLimit(settings)}.",
			LevelAdvance.SnipeOrQuota => $"{Snipe(settings)} It comes sooner once {Quota(settings)} have it.",
			_ => Manual(settings),
		};
	}

	/// <summary>How a level is lost. Null without a limit.</summary>
	public static string Attempts(RunSettings settings)
	{
		if (settings.AttemptLimit <= 0)
		{
			return null;
		}

		string attempts = settings.AttemptLimit == 1 ? "**1** attempt" : $"**{settings.AttemptLimit}** attempts";

		return $"You get {attempts} per level. Respawn after the last one and the level is lost: ATH skips it for you. " +
		       "The last one cannot be paused.";
	}

	public static string Bonus(RunSettings settings)
	{
		if (!settings.Timed || settings.TargetBonusMs <= 0)
		{
			return null;
		}

		string gain = $"Beat {Marked(settings.BonusMedal)} and you get **{Span(settings.TargetBonusMs)}|time** back on the " +
		              "clock, once a level";

		if (settings.ClockCapMs <= 0)
		{
			return gain + ".";
		}

		return $"{gain} - but it never holds more than **{Span(settings.ClockCapMs)}|time**.";
	}

	public static string Clock(RunSettings settings)
	{
		if (!settings.Timed)
		{
			return settings.LifeCount > 0 ?
				"There is **no clock** for the hunt. It runs until your lives are gone, or you end it." :
				"There is **no clock**. The hunt runs until it is through, or you end it.";
		}

		if (settings.TargetBonusMs > 0)
		{
			return $"You start with **{Span(settings.DurationMs)}|time** on the clock.";
		}

		return $"You have **{Span(settings.DurationMs)}|time**.";
	}

	public static string ClockEnd(RunSettings settings)
	{
		if (!settings.Timed)
		{
			return null;
		}

		if (!settings.Overtime)
		{
			return "When the clock hits zero, the hunt is over - even in the middle of an attempt.";
		}

		return $"When the clock hits zero mid-attempt, you are in **overtime**: finish under {Marked(settings.Goal)} to still " +
		       "take it. Once it is out of reach, or on a respawn, the hunt ends.";
	}

	/// <summary>The counts that end the hunt, the first one reached: "The hunt ends after 10 targets or 20 levels."</summary>
	public static string EndAfter(RunSettings settings)
	{
		string targets = settings.EndTargets == 1 ? "the first target" : $"**{settings.EndTargets}** targets";
		string broken = settings.EndCountsBroken ? ", broken ones included" : "";
		string levels = (settings.EndLevels == 1 ? "the first level" : $"**{settings.EndLevels}** levels") + broken;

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

	/// <summary>Which finish stops the clock. Null in multiplayer, where the lobby's clock never stops for one player.</summary>
	public static string FinishStop(RunSettings settings)
	{
		if (settings.Multiplayer)
		{
			return null;
		}

		return settings.ClockStop switch
		{
			FinishPause.AllCheckpoints => "Only a finish with every checkpoint stops the clock until you respawn.",
			FinishPause.Never => "The clock runs on at the finish too.",
			_ => "Crossing the finish stops the clock until you respawn, even with a checkpoint missed.",
		};
	}

	/// <summary>What the target asks of a level, in a sentence or two.</summary>
	public static string Goal(RunSettings settings)
	{
		return settings.Goal switch
		{
			HuntMedal.WorldRecord =>
				$"Beat the fastest time anyone has driven on the level, as GTR knows it. {WithoutRecord(settings)}",
			HuntMedal.Apex => $"Beat the apex medal GTR sets above the expert medal. {WithoutRecord(settings)}",
			HuntMedal.Expert => $"Beat the expert medal GTR sets above the author time. {WithoutRecord(settings)}",
			HuntMedal.Author => "Beat the time the level's builder drove to publish it.",
			HuntMedal.AnyTime => "Finish the level, however slow. For levels nobody has driven yet, like uncharted ones.",
			_ => $"Beat the level's {Target(settings.Goal)} medal.",
		};
	}

	/// <summary>How long a level can be driven before it is lost. Null without a limit.</summary>
	public static string LevelTime(RunSettings settings)
	{
		if (settings.LevelLimitMinutes == 0)
		{
			return null;
		}

		return
			$"You have **{settings.LevelLimitMinutes} min|time** per level. After that you may finish your attempt while the " +
			"target is in reach, then the level is lost.";
	}

	public static string Levels(RunSettings settings)
	{
		if (!settings.RandomPlaylist)
		{
			string order = settings.ShufflePlaylist ? "in a new random order every hunt" : "in its order";

			return $"The levels come from {Playlist(settings)}, {order}.";
		}

		string adventure = settings.MixesAdventure ? " The game's own **adventure levels** come up too." : "";

		return settings.Pool switch
		{
			LevelPool.NoRecords => "Random workshop levels without a single record on GTR.",
			LevelPool.Unbeaten => "Random workshop levels whose world record on GTR is still slower than " +
			                      $"{Marked(settings.UnbeatenMedal)}.",
			LevelPool.Beaten => "Random workshop levels on which somebody already has " +
			                    $"{Marked(settings.BeatenMedal)} on GTR.",
			_ => "Random workshop levels, drops included, none with an author time over **3 min|time**.",
		} + adventure;
	}

	/// <summary>How many levels can be lost, and what loses one. Null without a limit.</summary>
	public static string Lives(RunSettings settings)
	{
		if (settings.LifeCount == 0)
		{
			return null;
		}

		string lives = settings.LifeCount == 1 ? "**1** life" : $"**{settings.LifeCount}** lives";

		return $"You have {lives}. Leaving a level without its target costs one, and without lives the hunt is over.";
	}

	/// <summary>That the levels the player knows are left out. Null when they are not.</summary>
	public static string NewLevels(RunSettings settings)
	{
		return settings.LeavesOutDriven ? "Levels you already have a record on are left out." : null;
	}

	public static string NoPause(RunSettings settings)
	{
		return settings.PauseAllowed ? null : "There is **no ATH Pause**: the clock never stops for a break.";
	}

	/// <summary>Every rule under the heading of its part: the time, the levels and the skips.</summary>
	public static IReadOnlyList<string> Of(RunSettings settings)
	{
		List<string> rules = ["# Time", Clock(settings)];

		AddIfAny(rules, Bonus(settings));
		AddIfAny(rules, ClockEnd(settings));
		AddIfAny(rules, FinishStop(settings));
		AddIfAny(rules, NoPause(settings));
		AddIfAny(rules, EndAfter(settings));
		AddIfAny(rules, Lives(settings));
		rules.Add("# Levels");
		rules.Add(Levels(settings));
		AddIfAny(rules, Records(settings));
		AddIfAny(rules, NewLevels(settings));
		AddIfAny(rules, PlaylistThrough(settings));
		rules.Add(Beat(settings));
		AddIfAny(rules, Ties(settings));
		AddIfAny(rules, LevelTime(settings));
		AddIfAny(rules, Attempts(settings));
		if ((settings.RandomPlaylist || settings.DrawsAfterPlaylist) && settings.RejectDuplicateLevels)
		{
			rules.Add("No level is played twice in the same hunt.");
		}

		AddIfAny(rules, Rerolls(settings));
		rules.Add("# Skips");
		rules.AddRange(Skips(settings));

		if (settings.DealsCards)
		{
			rules.AddRange(["# Cards", .. Cards(settings)]);
		}

		if (!settings.Multiplayer)
		{
			return rules;
		}

		rules.Add(VoteSkip(settings));
		rules.Add("# Lobby");
		rules.Add(Advance(settings));

		return rules;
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
			PlaylistEnd.Missed => "After its last level the playlist starts over with only the levels you missed, until " +
			                      "every one is taken.",
			PlaylistEnd.RandomLevels => "After its last level the hunt goes on with random workshop levels.",
			PlaylistEnd.AdventureLevels => "After its last level the hunt goes on with the game's adventure levels, in random " +
			                               "order.",
			_ => "Its last level ends the hunt.",
		};
	}

	/// <summary>How many players a quota needs: "3 players", "25% of the lobby, at least 3 players".</summary>
	public static string Quota(RunSettings settings)
	{
		if (settings.QuotaPlayers > 0)
		{
			return $"**{settings.QuotaPlayers}** players";
		}

		string share = $"**{settings.QuotaPercent}%** of the lobby";

		return settings.QuotaLeast > 0 ? $"{share}, but at least **{settings.QuotaLeast}** players," : share;
	}

	/// <summary>How many records the random levels have. Null for any number.</summary>
	public static string Records(RunSettings settings)
	{
		if (!settings.HasRecordRange || (settings.LeastRecords == 0 && settings.MostRecords == 0))
		{
			return null;
		}

		if (settings.MostRecords == 0)
		{
			return $"Only levels with **{settings.LeastRecords}** records or more on GTR come up.";
		}

		if (settings.LeastRecords == 0)
		{
			return $"Only levels with **{settings.MostRecords}** records or fewer on GTR come up.";
		}

		return $"Only levels with **{settings.LeastRecords}** to **{settings.MostRecords}** records on GTR come up.";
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
			1 => "You may reroll the first level **once**.",
			_ => $"You may reroll the first level **{settings.Rerolls}** times.",
		};
	}

	public static IEnumerable<string> Skips(RunSettings settings)
	{
		if (!settings.SkipsCost && settings.LifeCount > 0)
		{
			return [ConsolationSkip(settings), "Any other skip costs a **life**, broken levels aside."];
		}

		if (!settings.SkipsCost)
		{
			return ["Every skip is **free**."];
		}

		string cost = PenaltyText.Long(settings).Replace(" and ", "|time** and **");
		string penalty = $"**Penalty Skip**: any other skip costs **{cost}|time** off the clock.";
		string freeMedal = ConsolationSkip(settings);

		return settings.FreeSkips switch
		{
			0 => [freeMedal, penalty],
			1 => [freeMedal, "**Free Skip**: the first skip of the hunt costs nothing.", penalty],
			_ => [freeMedal, $"**Free Skip**: **{settings.FreeSkips}** skips of your choice cost nothing.", penalty],
		};
	}

	/// <summary>A span of time, short: "15 min", "90s", "1h 30 min", "24h".</summary>
	public static string Span(int milliseconds)
	{
		int seconds = milliseconds / 1000;

		if (seconds % 60 != 0)
		{
			return $"{seconds}s";
		}

		int minutes = seconds / 60;

		if (minutes < 60)
		{
			return $"{minutes} min";
		}

		string hours = $"{minutes / 60}h";

		return minutes % 60 == 0 ? hours : $"{hours} {minutes % 60} min";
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
			_ => "gold",
		};
	}

	/// <summary>Who hunts with whom in multiplayer: "1 Team", "2 Teams of 3", "Teams of 2", "Every player for themselves".</summary>
	public static string Teams(RunSettings settings)
	{
		if (!settings.ScoresPoints)
		{
			return "1 Team";
		}

		if (!settings.HasTeams)
		{
			return settings.Teams > 0 ? $"{settings.Teams} players against each other" : "Every player for themselves";
		}

		if (settings.Teams <= 0)
		{
			return $"Teams of {settings.TeamSize}";
		}

		return settings.TeamSize > 0 ? $"{settings.Teams} Teams of {settings.TeamSize}" : $"{settings.Teams} Teams";
	}

	/// <summary>That a tie loses. Null when it counts, or when any time does.</summary>
	public static string Ties(RunSettings settings)
	{
		return settings.TiesCount || settings.Goal == HuntMedal.AnyTime ?
			null :
			$"A tie with {Marked(settings.Goal)} is not enough: beat it.";
	}

	/// <summary>Whether the lobby can vote a level away, when it cannot, and what the host can do alone.</summary>
	public static string VoteSkip(RunSettings settings)
	{
		if (!settings.VoteSkip)
		{
			return $"There is **no Vote Skip**. {HostSkips(settings)}";
		}

		List<string> limits = [];

		if (settings.VoteSkipMinutes > 0)
		{
			limits.Add($"in the first **{settings.VoteSkipMinutes} min|time** of a level");
		}

		if (settings.HasSnipe && !settings.VoteSkipInSnipe)
		{
			limits.Add("during a snipe");
		}

		if (settings.SkipsCost && !settings.VoteSkipForPenalty)
		{
			limits.Add("while the skip costs time");
		}

		string vote = "**Vote Skip**: the lobby can vote a level away";

		string but = limits.Count == 0 ? "" : $", but not {string.Join(" or ", limits)}";

		return $"{vote}{but}. {HostSkips(settings)}";
	}

	private static void AddIfAny(List<string> rules, string rule)
	{
		if (rule == null)
		{
			return;
		}

		rules.Add(rule);
	}

	/// <summary>What takes a level: the hunt's medal, or the one drawn for it.</summary>
	private static string Beat(RunSettings settings)
	{
		string next = settings.RandomPlaylist ? "is drawn" : "loads";

		if (settings.HuntsRandomTargets)
		{
			return $"Every level has a **random medal** as its target. Beat it and the next level {next}.";
		}

		return $"Beat {Marked(settings.Goal)} and the next level {next}.";
	}

	/// <summary>When a hunt with cards deals them, and how long they count.</summary>
	private static string[] Cards(RunSettings settings)
	{
		if (settings.Duel)
		{
			return
			[
				"Take a level and throw **1** of **3** bad cards at your opponent. Who is behind throws the worst ones.",
				"Lose a level while you are behind and pick **1** of **3** good cards for yourself.",
			];
		}

		return
		[
			$"Cards come after every **{CardEffects.LevelsPerDeal}** levels. Take most of them and pick **1** of **3** good ones, " +
			"else **1** of **3** bad ones.",
			"A card counts for the next level or the next few. Broken levels use none up.",
			$"Every **{CardEffects.LevelsPerMedal}** levels the target gets one medal harder.",
		];
	}

	private static string ConsolationSkip(RunSettings settings)
	{
		if (!settings.HasSkipMedal)
		{
			return "There is **no Consolation Skip**: no medal under the target skips for free.";
		}

		if (settings.SkipMedal == HuntMedal.AnyTime)
		{
			return "**Consolation Skip**: finish the level in **any time** and you may skip on for free.";
		}

		return $"**Consolation Skip**: beat only {Marked(settings.SkipMedal)} and you may skip on for free.";
	}

	private static string HostSkips(RunSettings settings)
	{
		if (settings.HostSkip == HostSkip.ByVote && settings.VoteSkip)
		{
			return "The host has one vote like everyone.";
		}

		if (settings.HostSkip != HostSkip.Always && settings.HasSnipe)
		{
			return "The host can skip alone, but not during a snipe.";
		}

		return "The host can skip alone.";
	}

	private static string LevelLimit(RunSettings settings)
	{
		return settings.LevelMinutes > 0 ? $", or after **{settings.LevelMinutes} min|time**" : "";
	}

	private static string Manual(RunSettings settings)
	{
		if (!settings.VoteSkip)
		{
			return "The next level comes when the host skips.";
		}

		if (settings.HostSkip == HostSkip.ByVote)
		{
			return "The next level comes when the lobby votes to skip.";
		}

		return "The next level comes when the host skips or the lobby votes to.";
	}

	/// <summary><see cref="Target" /> in the medal's color.</summary>
	private static string Marked(HuntMedal medal)
	{
		return medal switch
		{
			HuntMedal.WorldRecord => "the **world record**",
			HuntMedal.Apex => "the **apex medal**",
			HuntMedal.Expert => "the **expert medal**",
			HuntMedal.Author => "the **author time**",
			_ => $"**{Target(medal)}**",
		};
	}

	private static string Playlist(RunSettings settings)
	{
		return settings.PlaylistName == null ? "the playlist you pick" : $"'{settings.PlaylistName}'";
	}

	private static string Snipe(RunSettings settings)
	{
		if (settings.SnipeSeconds == 0)
		{
			return "The first medal ends the level, then the next one comes.";
		}

		return
			$"Once someone has it, everyone else has **{settings.SnipeSeconds}s|time** to snipe it, then the next level comes.";
	}

	/// <summary>What happens to a level GTR has no such medal for.</summary>
	private static string WithoutRecord(RunSettings settings)
	{
		if (settings.AnyTimeSetsRecord)
		{
			return "Where nobody has a time yet, any finish sets it and takes the level.";
		}

		return settings.DrawsOnlyWithGoal ?
			"Levels where GTR has none are left out." :
			"Where a level has none, the next slower medal counts.";
	}
}
