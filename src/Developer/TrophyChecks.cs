using System;
using System.Collections.Generic;
using System.Linq;
using AuthorTimeHunting.Entities;
using AuthorTimeHunting.Gamemodes;
using AuthorTimeHunting.Service;
using AuthorTimeHunting.States.Ath;
using AuthorTimeHunting.Trophies;
using AuthorTimeHunting.Util;

namespace AuthorTimeHunting.Developer;

/// <summary>
///     What the Trophy Debug window shows for each trophy: the numbers RunAwards and LobbyAwards hand it out by, and the
///     live ones that lead there.
/// </summary>
public static class TrophyChecks
{
	private static readonly Dictionary<TrophyKind, Func<TrophyProbe, List<TrophyCheck>>> _checks = Build();

	/// <summary>The limits every trophy has, then its own numbers, then whether the hunt would hand it out right now.</summary>
	public static List<TrophyCheck> Of(TrophyKind kind, AthCtx ctx)
	{
		TrophyProbe probe = new(ctx);

		return
		[
			TrophyProbe.Is("Handed out if the hunt ended now", RunAwards.Build(ctx).Any(award => award.Kind == kind)),
			TrophyProbe.Is("The hunt is valid", !ctx.Invalid),
			TrophyProbe.Is(
				$"These rules can earn it ({string.Join(", ", kind.Tags)})",
				kind.CountsIn(ctx.LobbyMovesOn, ctx.Settings)
			),
			.. _checks[kind](probe),
		];
	}

	private static void AddDriving(Dictionary<TrophyKind, Func<TrophyProbe, List<TrophyCheck>>> checks)
	{
		checks[TrophyCatalog.AbsoluteOiia] = probe =>
		[
			TrophyProbe.AtLeast("Time spun", probe.Stats.TotalSpinSeconds, RunAwards.SpinSeconds, " s"),
			TrophyProbe.AtLeast("Spin", probe.Driving?.SpinDegrees ?? 0d, DrivingSample.OiiaDegreesPerSecond, " deg/s"),
		];
		checks[TrophyCatalog.TopGun] = probe =>
		[
			TrophyProbe.AtLeast("Top speed", probe.Stats.FastestLevel?.TopSpeedKmh ?? 0d, RunAwards.SoundBarrierKmh, " km/h"),
			TrophyProbe.AtLeast("Speed", probe.Driving?.SpeedKmh ?? 0d, RunAwards.SoundBarrierKmh, " km/h"),
		];
		checks[TrophyCatalog.UnderArrest] = probe =>
		[
			TrophyProbe.AtLeast("Time with arms up", probe.Stats.TotalArmsUpSeconds, RunAwards.ArmsUpSeconds, " s"),
			TrophyProbe.Is("Arms up", probe.Driving?.ArmsUp == true),
		];
		checks[TrophyCatalog.FrequentFlyer] = probe =>
		[
			TrophyProbe.AtLeast("Time in the air", probe.Stats.TotalAirSeconds, RunAwards.FrequentFlyerSeconds, " s"),
			TrophyProbe.Is("In the air", probe.Driving?.Airborne == true),
		];
		checks[TrophyCatalog.WheelieKing] = probe =>
		[
			TrophyProbe.AtLeast(
				"Longest on two wheels",
				probe.Stats.LongestTwoWheelLevel?.LongestTwoWheelSeconds ?? 0d,
				RunAwards.WheelieSeconds,
				" s"
			),
			new TrophyCheck(
				"Wheels on the ground",
				$"{probe.Driving?.GroundedWheels ?? 0}",
				"2",
				probe.Driving?.GroundedWheels == 2
			),
		];
		checks[TrophyCatalog.NoHands] = probe =>
		[
			TrophyProbe.Any("Levels finished hands-free", probe.Stats.HandsFreeLevels),
			TrophyProbe.Is("Nothing touched in this attempt", !probe.Level.AttemptTouched),
		];
		checks[TrophyCatalog.DejaVu] = probe =>
		[
			TrophyProbe.Any("Levels with a deja vu", probe.Stats.DejaVuLevels),
			TrophyProbe.AtLeast("Author time here", probe.Level.AuthorTime, Level.DejaVuSeconds, " s"),
			TrophyProbe.Is(
				$"A finish to match here: {TimeFormatter.FormatTime(probe.Level.FastestFinish)}",
				probe.Level.FastestFinish >= 0f
			),
			new TrophyCheck(
				"Last finish off the fastest before it",
				$"{probe.Level.LastFinishGapMs?.ToString() ?? "-"} ms",
				"0 ms",
				probe.Level.LastFinishGapMs == 0
			),
			TrophyProbe.Is("That fastest finish was driven by hand", probe.Level.FastestFinishByHand),
			TrophyProbe.Is("Nobody finished it without steering", !probe.Level.DrivesItself),
			TrophyProbe.AtLeast("Input in this attempt", InputPercent(probe.Level), Level.DejaVuInputShare * 100d, "%"),
			TrophyProbe.AtLeast(
				"Steers in this attempt",
				SteersPerSecond(probe.Level),
				Level.DejaVuSteersPerSecond,
				" per s"
			),
		];
		checks[TrophyCatalog.CatPerson] = probe =>
		[
			TrophyProbe.Any("Levels with a cat met", probe.Stats.CatLevels),
			TrophyProbe.AtMost("Nearest cat", probe.Driving?.CatMeters ?? double.PositiveInfinity, Level.CatMeters, " m"),
		];
		checks[TrophyCatalog.CatAstrophe] = probe => [TrophyProbe.Any("Levels with a cat run over", probe.Stats.CatHitLevels)];
		checks[TrophyCatalog.Toboggan] = probe =>
		[
			TrophyProbe.Any("Finishes without a wheel", probe.Stats.WheellessFinishes),
			new TrophyCheck("Wheels left", $"{GameStateObserver.WheelsLeft}", "0", GameStateObserver.WheelsLeft == 0),
		];
		checks[TrophyCatalog.JackOfAllTradesTwo] = probe => [Surfaces(probe, GameSurfaces.All.ToList(), surface => surface)];
		checks[TrophyCatalog.JackOfAllTrades] = probe =>
		[
			Surfaces(probe, GameSurfaces.All.Select(GameSurfaces.Merged).Distinct().ToList(), GameSurfaces.Merged),
		];
	}

	private static void AddLevels(Dictionary<TrophyKind, Func<TrophyProbe, List<TrophyCheck>>> checks)
	{
		checks[TrophyCatalog.FirstHunt] = _ =>
		[
			TrophyProbe.Is(
				"Not in the collection yet",
				Plugin.Instance.Services.Trophies.Records.All(record => record.Title != TrophyCatalog.FirstHunt.Title)
			),
		];
		checks[TrophyCatalog.Marathon] = probe =>
		[
			TrophyProbe.AtLeast("Levels", probe.Ctx.Levels.Count, RunAwards.MarathonLevels, ""),
		];
		checks[TrophyCatalog.Globetrotter] = probe =>
		[
			TrophyProbe.AtLeast("Authors", probe.Stats.LevelPerAuthor.Count, RunAwards.GlobetrotterAuthors, ""),
		];
		checks[TrophyCatalog.Archaeologist] = probe =>
		[
			TrophyProbe.Any("Old levels", probe.Stats.LevelsMadeBefore(DateTime.Today.AddYears(-RunAwards.ArchaeologyYears))),
		];
		checks[TrophyCatalog.OwnMap] = probe =>
		[
			TrophyProbe.Is("The pool is Any", probe.Ctx.Settings.Pool == LevelPool.Any),
			TrophyProbe.Any("Own levels", probe.Stats.OwnLevels),
		];
		checks[TrophyCatalog.WorthIt] = probe =>
		[
			TrophyProbe.Any("Long levels skipped for free", probe.Stats.LongFreeSkips(RunAwards.WorthItSeconds)),
			TrophyProbe.AtLeast("Author time here", probe.Level.AuthorTime, RunAwards.WorthItSeconds, " s"),
			TrophyProbe.AtLeast("Free skips left", probe.Ctx.AvaiableFreeSkips, 1, ""),
		];
		checks[TrophyCatalog.Sightseer] = probe =>
		[
			TrophyProbe.AtLeast("Photo mode, counted as it closes", probe.Ctx.PhotoSeconds, RunAwards.SightseerSeconds, " s"),
		];
		checks[TrophyCatalog.Sleeptime] = probe =>
		[
			TrophyProbe.AtLeast(
				"Longest break, counted as it ends",
				probe.Ctx.LongestBreakSeconds,
				RunAwards.SleeptimeSeconds,
				" s"
			),
		];
		checks[TrophyCatalog.StayHydrated] = probe =>
		[
			TrophyProbe.AtLeast(
				"Longest break, counted as it ends",
				probe.Ctx.LongestBreakSeconds,
				RunAwards.HydratedSeconds,
				" s"
			),
		];
		checks[TrophyCatalog.NightOwl] = _ =>
		[
			new TrophyCheck(
				"Time of day",
				DateTime.Now.ToString("HH:mm"),
				$"before {RunAwards.NightOwlUntilHour}:00",
				DateTime.Now.Hour < RunAwards.NightOwlUntilHour
			),
		];
	}

	private static void AddLobby(Dictionary<TrophyKind, Func<TrophyProbe, List<TrophyCheck>>> checks)
	{
		checks[TrophyCatalog.BlockParty] = probe =>
		[
			TrophyProbe.AtLeast("Most players", probe.MostPlayers, LobbyAwards.Party, ""),
		];
		checks[TrophyCatalog.FriendsForever] = probe =>
		[
			TrophyProbe.AtLeast("Most players", probe.MostPlayers, LobbyAwards.Friends, ""),
		];
		checks[TrophyCatalog.FullHouse] = probe =>
		[
			PlayersHere(probe),
			TrophyProbe.Any("Levels everyone took", probe.LobbyLevels.Where(level => level.TakenByAll).ToList()),
		];
		checks[TrophyCatalog.Sniper] = probe =>
		[
			PlayersHere(probe),
			TrophyProbe.AtLeast(
				"Levels taken after someone",
				probe.LobbyLevels.Count(level => level.MedalPlace > 1),
				LobbyAwards.Habit,
				""
			),
		];
		checks[TrophyCatalog.FirstBlood] = probe =>
		[
			PlayersHere(probe),
			TrophyProbe.AtLeast(
				"Levels taken first",
				probe.LobbyLevels.Count(level => level.MedalPlace == 1),
				LobbyAwards.Habit,
				""
			),
		];
		checks[TrophyCatalog.TheCarry] = probe =>
		[
			TrophyProbe.Any("Levels with enough players", probe.LobbyLevels),
			TrophyProbe.Is("Most medals of the lobby (known at the end)", probe.Ctx.CarriedLobby),
		];
	}

	private static void AddMishaps(Dictionary<TrophyKind, Func<TrophyProbe, List<TrophyCheck>>> checks)
	{
		checks[TrophyCatalog.AnyPercent] = probe =>
		[
			TrophyProbe.Any("Finishes with a checkpoint missed", probe.Stats.InvalidFinishes),
		];
		checks[TrophyCatalog.Daredevil] = probe =>
		[
			TrophyProbe.Any("Targets after the crashes", probe.Stats.TakenAfterCrashes(RunAwards.DaredevilCrashes)),
			TrophyProbe.AtLeast("Crashes here", probe.Level.Crashes, RunAwards.DaredevilCrashes, ""),
		];
		checks[TrophyCatalog.HateAtFirstSight] = probe =>
		[
			TrophyProbe.Any("Levels skipped at once", probe.Stats.SkippedEarly(RunAwards.FirstSightSeconds)),
			TrophyProbe.AtMost("Time here", probe.Level.GetPlayDuration().TotalSeconds, RunAwards.FirstSightSeconds, " s"),
		];
		checks[TrophyCatalog.Stubborn] = probe =>
		[
			TrophyProbe.AtLeast(
				"Most attempts without the target",
				probe.Stats.MostAttemptsMissed?.Attempt ?? 0,
				RunAwards.StubbornAttempts,
				""
			),
		];
		checks[TrophyCatalog.Haunted] = probe =>
		[
			TrophyProbe.AtLeast(
				"Most levels of one author missed",
				TrophyProbe.Biggest(
					probe.Ctx.Levels.Where(level => !level.TargetBeaten && !level.LevelBroken),
					level => level.Author
				),
				RunStatistics.HauntingAuthorMinimumLevels,
				""
			),
		];
		checks[TrophyCatalog.Flatliner] = probe =>
		[
			TrophyProbe.AtLeast("Misses in a row", probe.Stats.LongestMissStreak.Count, RunAwards.FlatlineMisses, ""),
		];
		checks[TrophyCatalog.TimeSink] = probe =>
		[
			TrophyProbe.AtLeast(
				"Longest on one level",
				probe.Ctx.Levels.Where(level => !level.LevelBroken)
					.Select(level => level.GetPlayDuration().TotalMinutes)
					.DefaultIfEmpty(0d)
					.Max(),
				RunStatistics.TimeSinkThresholdInMinutes,
				" min"
			),
		];
		checks[TrophyCatalog.SkipHappy] = probe =>
		[
			TrophyProbe.AtLeast("Penalty skips", probe.Stats.PenaltySkipCount, RunAwards.Habit, ""),
		];
		checks[TrophyCatalog.WrittenOff] = probe => [TrophyProbe.Any("Broken levels", probe.Stats.BrokenLevels)];
		checks[TrophyCatalog.Crashes] = probe => [TrophyProbe.AtLeast("Crashes", probe.Stats.TotalCrashes, 1, "")];
		checks[TrophyCatalog.Wheels] = probe => [TrophyProbe.AtLeast("Wheels lost", probe.Stats.TotalWheelsLost, 1, "")];
	}

	private static void AddRecords(Dictionary<TrophyKind, Func<TrophyProbe, List<TrophyCheck>>> checks)
	{
		checks[TrophyCatalog.Yahtzee] = probe =>
		[
			TrophyProbe.Any("Levels of a Yahtzee", probe.Stats.YahtzeeLevels), LastMedals(probe.Ctx.Levels),
		];
		checks[TrophyCatalog.BountyHunter] = probe =>
		[
			TrophyProbe.AtLeast(
				"Most records of one player",
				TrophyProbe.Biggest(probe.Stats.WorldRecordLevels, level => level.Board.WorldRecordHolderId),
				RunStatistics.BountyRecords,
				""
			),
			RecordHere(probe),
		];
		checks[TrophyCatalog.Kleptomancy] = probe =>
		[
			TrophyProbe.AtLeast(
				"Players robbed",
				probe.Stats.WorldRecordLevels.Select(level => level.Board.WorldRecordHolderId).Distinct().Count(),
				RunStatistics.KleptomancyRecords,
				""
			),
			RecordHere(probe),
		];
		checks[TrophyCatalog.Riolu] = probe =>
		[
			TrophyProbe.Any("Slow world records", probe.Stats.RioluLevels), RecordHere(probe),
			TrophyProbe.AtMost("Top speed of this attempt", probe.Level.AttemptTopSpeedKmh, Level.RioluTopKmh, " km/h"),
		];
		checks[TrophyCatalog.BigThree] = probe =>
		[
			TrophyProbe.Any("Levels faster than all three", probe.Stats.BigThreeLevels),
			TrophyProbe.Is("All three have a time here", probe.Board?.BigThree.Count > 0),
		];
		checks[TrophyCatalog.SkyHigh] = SkyHigh;
		checks[TrophyCatalog.AboveGoal] = probe =>
		[
			TrophyProbe.Any("Levels past the target medal", probe.Stats.LevelsPast(probe.Ctx.Settings.Goal)),
		];
		checks[TrophyCatalog.Unbeaten] = probe =>
		[
			TrophyProbe.Any("Author times nobody had", probe.Stats.UnbeatenLevels),
			TrophyProbe.Is(
				"Nobody has it here",
				probe.Board?.Uncharted == false && probe.Board.WorldRecordTime > probe.Level.AuthorTime
			),
		];
		checks[TrophyCatalog.Pioneer] = probe =>
		[
			TrophyProbe.Is("The pool is not No records", probe.Ctx.Settings.Pool != LevelPool.NoRecords),
			TrophyProbe.Any("Levels without a record finished", probe.Stats.UnchartedLevels),
			TrophyProbe.Is("No record here", probe.Board?.Uncharted == true),
		];
	}

	private static void AddTargets(Dictionary<TrophyKind, Func<TrophyProbe, List<TrophyCheck>>> checks)
	{
		checks[TrophyCatalog.FlawlessRun] = probe =>
		[
			TrophyProbe.Is("No level skipped", !probe.Ctx.Levels.Any(level => level.Skipped && !level.LevelBroken)),
			TrophyProbe.AtLeast("Targets", probe.Stats.FlawlessLevels.Count, RunAwards.FlawlessTargets, ""),
		];
		checks[TrophyCatalog.Purist] = probe =>
		[
			TrophyProbe.AtLeast("Targets, 0 after a skip", probe.Stats.PuristLevels.Count, RunAwards.PuristTargets, ""),
		];
		checks[TrophyCatalog.Spotless] = probe =>
		[
			TrophyProbe.AtLeast("Targets without a crash", probe.Stats.SpotlessLevels.Count, RunAwards.SpotlessTargets, ""),
			TrophyProbe.AtMost("Crashes here", probe.Level.Crashes, 0, ""),
			TrophyProbe.AtMost("Wheels lost here", probe.Level.WheelsLost, 0, ""),
		];
		checks[TrophyCatalog.NewBest] = probe =>
		[
			TrophyProbe.AtLeast("Targets", probe.Ctx.AuthorMedals, 1, ""),
			TrophyProbe.Is("A new best (known at the end)", probe.Ctx.NewBest),
		];
		checks[TrophyCatalog.PhotoFinish] = probe =>
		[
			TrophyProbe.Any("Photo finishes", probe.Stats.PhotoFinishLevels),
			Margin("Closest target", probe.Stats.ClosestAuthorTime),
		];
		checks[TrophyCatalog.CrushedIt] = probe =>
		[
			TrophyProbe.Any("Targets crushed", probe.Stats.CrushedLevels), Share(probe.Level),
		];
		checks[TrophyCatalog.Overtime] = probe =>
		[
			TrophyProbe.Is("Overtime", probe.Ctx.Overtime && !probe.Ctx.DuelLost),
			TrophyProbe.Is("Target taken here", probe.Level.TargetBeaten),
		];
		checks[TrophyCatalog.ConsolationPrize] = probe =>
		[
			TrophyProbe.Is("Duel lost", probe.Ctx.DuelLost), TrophyProbe.Is("Target taken here", probe.Level.TargetBeaten),
		];
		checks[TrophyCatalog.Comeback] = probe =>
		[
			TrophyProbe.Any("Targets in the last seconds", probe.Stats.TakenInLastMilliseconds(RunAwards.ComebackMs)),
			TrophyProbe.AtMost("Clock", probe.Ctx.GetRemainingTime().TotalSeconds, RunAwards.ComebackMs / 1000d, " s"),
		];
		checks[TrophyCatalog.NeverGiveUp] = probe =>
		[
			TrophyProbe.AtLeast(
				"Most attempts on a target",
				probe.Stats.HardestTaken?.Attempt ?? 0,
				RunAwards.NeverGiveUpAttempts,
				""
			),
			TrophyProbe.AtLeast("Attempts here", probe.Level.Attempt, RunAwards.NeverGiveUpAttempts, ""),
		];
		checks[TrophyCatalog.GgEz] = probe =>
		[
			TrophyProbe.Any("Targets on attempt 1", probe.Stats.OneShotLevels),
			TrophyProbe.AtMost("Attempt here", probe.Level.Attempt, 1, ""),
		];
		checks[TrophyCatalog.LoveAtFirstSight] = probe =>
		[
			TrophyProbe.Any("Levels loved", probe.Stats.LovedLevels(RunAwards.LoveFinishes)),
			TrophyProbe.Is("Taken on attempt 1 here", probe.Stats.OneShotLevels.Contains(probe.Level)),
			TrophyProbe.AtLeast("Finishes after it here", probe.Level.LaterFinishes, RunAwards.LoveFinishes, ""),
		];
		checks[TrophyCatalog.FanClub] = probe =>
		[
			TrophyProbe.AtLeast(
				"Most targets of one author",
				TrophyProbe.Biggest(probe.Ctx.Levels.Where(level => level.TargetBeaten), level => level.Author),
				RunStatistics.FanClubLevels,
				""
			),
		];
		checks[TrophyCatalog.RunnerUp] = probe =>
		[
			TrophyProbe.Is("The rules have a Consolation Skip", probe.Ctx.Settings.HasSkipMedal),
			TrophyProbe.Any("Levels with only that medal", probe.Stats.RunnerUpLevels),
		];
	}

	/// <summary>The trophies that come in tiers, each with its own number to reach.</summary>
	private static void AddTiers(Dictionary<TrophyKind, Func<TrophyProbe, List<TrophyCheck>>> checks)
	{
		foreach ((int targets, TrophyKind kind) in RunAwards.Streaks)
		{
			checks[kind] = probe => [TrophyProbe.AtLeast("Targets in a row", probe.Stats.LongestAuthorStreak.Count, targets, "")];
		}

		foreach ((int checkpoints, TrophyKind kind) in RunAwards.CheckpointCounters)
		{
			checks[kind] = probe =>
			[
				TrophyProbe.Any("Levels finished with that many", probe.Stats.FinishedWithCheckpoints(checkpoints)),
				TrophyProbe.AtLeast("Checkpoints here", probe.Level.Checkpoints, checkpoints, ""),
			];
		}

		foreach ((int seconds, TrophyKind kind) in RunAwards.Sightreads)
		{
			checks[kind] = probe =>
			[
				TrophyProbe.Any("Levels sightread", probe.Stats.SightreadLevels(seconds)),
				TrophyProbe.Is("New to you here", probe.Board?.NewToYou == true),
				TrophyProbe.AtLeast("Author time here", probe.Level.AuthorTime, seconds, " s"),
				TrophyProbe.AtMost("Attempt here", probe.Level.Attempt, 1, ""),
			];
		}
	}

	private static Dictionary<TrophyKind, Func<TrophyProbe, List<TrophyCheck>>> Build()
	{
		Dictionary<TrophyKind, Func<TrophyProbe, List<TrophyCheck>>> checks = new();

		AddTargets(checks);
		AddRecords(checks);
		AddDriving(checks);
		AddLevels(checks);
		AddMishaps(checks);
		AddLobby(checks);
		AddTiers(checks);

		return checks;
	}

	/// <summary>How much of the attempt so far had any input.</summary>
	private static double InputPercent(Level level)
	{
		double driven = GameStateObserver.RunTime;

		return driven <= 0d ? 0d : level.AttemptHandsOnSeconds / driven * 100d;
	}

	/// <summary>The best medals of the last five levels, which have to be five different ones.</summary>
	private static TrophyCheck LastMedals(List<Level> levels)
	{
		List<Level> played = levels.Where(level => !level.LevelBroken).ToList();
		IEnumerable<string> medals = played.Skip(Math.Max(0, played.Count - 5)).Select(MedalOf);

		return new TrophyCheck("Last 5 levels", string.Join(" ", medals), "all five", false);
	}

	private static TrophyCheck Margin(string label, Level level)
	{
		if (level == null)
		{
			return new TrophyCheck(label, "none", $"<= {RunStatistics.PhotoFinishMs} ms", false);
		}

		return TrophyProbe.AtMost(
			label,
			Math.Round(RunStatistics.TargetMargin(level) * 1000d),
			RunStatistics.PhotoFinishMs,
			" ms"
		);
	}

	private static string MedalOf(Level level)
	{
		HuntMedal? medal = level.BestMedal();

		return medal == null ? "-" : medal.Value.ToString();
	}

	private static TrophyCheck PlayersHere(TrophyProbe probe)
	{
		return TrophyProbe.AtLeast("Players here", probe.Level.LobbySize, LobbyAwards.Friends, "");
	}

	private static TrophyCheck RecordHere(TrophyProbe probe)
	{
		return TrophyProbe.Is("World record beaten here", probe.Stats.WorldRecordLevels.Contains(probe.Level));
	}

	private static TrophyCheck Share(Level level)
	{
		double needed = RunStatistics.CrushedShare * 100d;

		if (level.PersonalBestTime < 0 || level.AuthorTime <= 0d)
		{
			return new TrophyCheck("Best attempt at the author time", "none", $"<= {needed}%", false);
		}

		return TrophyProbe.AtMost(
			"Best attempt at the author time",
			level.PersonalBestTime / level.AuthorTime * 100d,
			needed,
			"%"
		);
	}

	private static List<TrophyCheck> SkyHigh(TrophyProbe probe)
	{
		int index = RunSettings.LadderIndex(probe.Ctx.Settings.Goal) - RunAwards.SkyHighSteps;

		if (index < 0)
		{
			return [TrophyProbe.Is("A medal far enough above the target", false)];
		}

		HuntMedal medal = RunSettings.Ladder[index];

		return [TrophyProbe.Any($"Levels past the {RunSettings.NameOf(medal)}", probe.Stats.LevelsBeating(medal))];
	}

	private static double SteersPerSecond(Level level)
	{
		double driven = GameStateObserver.RunTime;

		return driven <= 0d ? 0d : level.AttemptSteers / driven;
	}

	private static TrophyCheck Surfaces(TrophyProbe probe, List<string> all, Func<string, string> name)
	{
		HashSet<string> touched = new(probe.Stats.SurfacesTouched.Select(name));
		List<string> missing = all.Where(surface => !touched.Contains(surface)).ToList();
		string value = missing.Count == 0 ? "all" : "missing " + string.Join(", ", missing);

		return new TrophyCheck("Surfaces", value, $"{all.Count}", missing.Count == 0);
	}
}
