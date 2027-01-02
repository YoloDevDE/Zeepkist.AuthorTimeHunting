using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using AuthorTimeHunting.Entities;
using AuthorTimeHunting.Gamemodes;
using AuthorTimeHunting.Service;
using AuthorTimeHunting.States.Ath;
using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.Util;
using UnityEngine;

namespace AuthorTimeHunting.Trophies;

/// <summary>
///     The trophies of a run, the way a party game hands out its prizes at the end: what went well first, then the
///     fun prizes for what went wrong, then the run's stats. Only what actually happened gets one, and only a hunt on
///     random levels gets any but the ones for being there: a playlist could be picked for them.
/// </summary>
public static class RunAwards
{
	/// <summary>Fewer attempts than this on one level is not worth a prize for stubbornness.</summary>
	public const int StubbornAttempts = 25;

	/// <summary>A target taken after this many attempts was not given up on.</summary>
	public const int NeverGiveUpAttempts = 30;

	/// <summary>How many targets a purist or a clean run needs.</summary>
	public const int PuristTargets = 15;

	public const int SpotlessTargets = 10;

	/// <summary>How far above the hunt's goal a medal is a long way up.</summary>
	public const int SkyHighSteps = 3;

	/// <summary>Fewer than this is luck, not a habit.</summary>
	public const int Habit = 3;

	/// <summary>The speed of sound, in km/h.</summary>
	public const double SoundBarrierKmh = 1235d;

	/// <summary>How long the arms have to be up in one hunt, and how long the zeepkist has to spin.</summary>
	public const double ArmsUpSeconds = 180d;

	public const double SpinSeconds = 60d;

	/// <summary>A level skipped this soon after arriving on it was not given a chance.</summary>
	public const double FirstSightSeconds = 10d;

	/// <summary>How often a level taken at once has to be finished again to be loved.</summary>
	public const int LoveFinishes = 10;

	/// <summary>A target taken with this little left on the clock is a comeback.</summary>
	public const int ComebackMs = 10000;

	/// <summary>How many levels make a marathon, misses in a row a flatline, and crashes on one level a daredevil.</summary>
	public const int MarathonLevels = 50;

	public const int FlatlineMisses = 3;

	public const int DaredevilCrashes = 10;

	/// <summary>A hunt finished before this hour of the night, after midnight, kept an owl's hours.</summary>
	public const int NightOwlUntilHour = 5;

	/// <summary>A break this long, in seconds, was for a drink; this long, for a nap.</summary>
	public const double HydratedSeconds = 30d;

	public const double SleeptimeSeconds = 300d;

	/// <summary>How long in photo mode makes a sightseer, and in the air a frequent flyer, in seconds.</summary>
	public const double SightseerSeconds = 300d;

	public const double FrequentFlyerSeconds = 300d;

	/// <summary>How long on two wheels in one go makes a wheelie king, and how many authors a globetrotter.</summary>
	public const double WheelieSeconds = 10d;

	public const int GlobetrotterAuthors = 10;

	/// <summary>How long a level's author time is, in seconds, for a free skip on it to be worth it.</summary>
	public const double WorthItSeconds = 90d;

	/// <summary>How many targets a flawless run needs, every level of it taken.</summary>
	public const int FlawlessTargets = 25;

	/// <summary>A level made this many years ago is a find.</summary>
	public const int ArchaeologyYears = 5;

	/// <summary>A share that rounds to nothing yet is not nothing: it was driven, just a little.</summary>
	private const string _underOnePercent = "<1%";

	/// <summary>The hot streaks, each with the targets in a row it needs - like killstreaks.</summary>
	public static readonly (int Targets, TrophyKind Kind)[] Streaks =
	[
		(25, TrophyCatalog.StreakFive), (15, TrophyCatalog.StreakFour), (7, TrophyCatalog.StreakThree),
		(5, TrophyCatalog.StreakTwo), (3, TrophyCatalog.Streak),
	];

	/// <summary>The checkpoint counters, each with the checkpoints a finished level needs for it.</summary>
	public static readonly (int Checkpoints, TrophyKind Kind)[] CheckpointCounters =
	[
		(50, TrophyCatalog.CheckpointCounterFive), (20, TrophyCatalog.CheckpointCounterFour),
		(15, TrophyCatalog.CheckpointCounterThree), (10, TrophyCatalog.CheckpointCounterTwo),
		(5, TrophyCatalog.CheckpointCounter),
	];

	/// <summary>The sightreads, each with the author time, in seconds, a level needs for it.</summary>
	public static readonly (int Seconds, TrophyKind Kind)[] Sightreads =
	[
		(90, TrophyCatalog.SightreadFive), (60, TrophyCatalog.SightreadFour), (30, TrophyCatalog.SightreadThree),
		(10, TrophyCatalog.SightreadTwo), (0, TrophyCatalog.Sightread),
	];

	/// <summary>An invalid run has its stats, but no trophies.</summary>
	public static IReadOnlyList<RunAward> Build(AthCtx ctx)
	{
		List<RunAward> awards = [];

		AddFirstHunt(awards);
		LobbyAwards.AddAttendance(awards, ctx.Levels);

		RunStatistics stats = new(ctx.Levels);
		string goal = RunSettings.NameOf(ctx.Settings.Goal).ToLowerInvariant();

		AddTrophies(awards, stats, ctx, goal);
		LobbyAwards.AddEarned(awards, ctx);
		AddFunPrizes(awards, stats, ctx, goal);
		AddStats(awards, stats, goal);

		return awards.Where(award => !ctx.Invalid || award.Kind.Tier == TrophyTier.Stats)
			.Where(award => award.Kind.CountsIn(ctx.LobbyMovesOn, ctx.Settings))
			.ToList();
	}

	private static void AddAboveGoal(List<RunAward> awards, RunStatistics stats, HuntMedal medal, string goal)
	{
		List<Level> levels = stats.LevelsPast(medal);

		if (levels.Count == 0)
		{
			return;
		}

		awards.Add(OnLevels(TrophyCatalog.AboveGoal, $"beaten past the {goal}", "", levels));
	}

	private static void AddAbsoluteOiia(List<RunAward> awards, RunStatistics stats)
	{
		double seconds = stats.TotalSpinSeconds;

		if (seconds < SpinSeconds)
		{
			return;
		}

		awards.Add(
			new RunAward(
				TrophyCatalog.AbsoluteOiia,
				Duration(seconds),
				"spinning: oiia oiia",
				"",
				Uids(stats.SpinLevels),
				TrophyCatalog.ColorOf(TrophyCatalog.AbsoluteOiia.Tier)
			)
		);
	}

	private static void AddAnyPercent(List<RunAward> awards, RunStatistics stats)
	{
		List<Level> levels = stats.InvalidFinishes;

		if (levels.Count == 0)
		{
			return;
		}

		awards.Add(
			OnLevels(
				TrophyCatalog.AnyPercent,
				levels.Count == 1 ? "finish with a checkpoint missed" : "finishes with a checkpoint missed",
				"",
				levels
			)
		);
	}

	private static void AddArchaeologist(List<RunAward> awards, RunStatistics stats)
	{
		List<Level> levels = stats.LevelsMadeBefore(DateTime.Today.AddYears(-ArchaeologyYears));

		if (levels.Count == 0)
		{
			return;
		}

		awards.Add(
			OnLevels(TrophyCatalog.Archaeologist, $"{UiNumbers.Noun(levels.Count, "level")} older than 5 years", "", levels)
		);
	}

	private static void AddBigThree(List<RunAward> awards, RunStatistics stats)
	{
		List<Level> levels = stats.BigThreeLevels;

		if (levels.Count == 0)
		{
			return;
		}

		awards.Add(
			OnLevels(
				TrophyCatalog.BigThree,
				$"{UiNumbers.Noun(levels.Count, "level")} faster than Kernkob, justMaki and ZOMAN",
				"",
				levels
			)
		);
	}

	private static void AddBountyHunter(List<RunAward> awards, RunStatistics stats)
	{
		(string holder, List<Level> levels) = stats.MostRobbedHolder;

		if (levels == null)
		{
			return;
		}

		awards.Add(
			OnLevels(TrophyCatalog.BountyHunter, $"{UiNumbers.Noun(levels.Count, "world record")} taken from", holder, levels)
		);
	}

	private static void AddCatAstrophe(List<RunAward> awards, RunStatistics stats)
	{
		List<Level> levels = stats.CatHitLevels;

		if (levels.Count == 0)
		{
			return;
		}

		awards.Add(
			OnLevels(TrophyCatalog.CatAstrophe, $"{UiNumbers.Noun(levels.Count, "level")} with a cat run over", "", levels)
		);
	}

	private static void AddCatPerson(List<RunAward> awards, RunStatistics stats)
	{
		List<Level> levels = stats.CatLevels;

		if (levels.Count == 0)
		{
			return;
		}

		awards.Add(
			OnLevels(TrophyCatalog.CatPerson, $"{UiNumbers.Noun(levels.Count, "level")} with a cat to say hello to", "", levels)
		);
	}

	/// <summary>
	///     Every checkpoint counter up to the biggest the hunt reached, each on the levels finished for it, so no tier
	///     of it is missing from the collection.
	/// </summary>
	private static void AddCheckpointCounter(List<RunAward> awards, RunStatistics stats)
	{
		foreach ((int checkpoints, TrophyKind kind) in CheckpointCounters)
		{
			List<Level> levels = stats.FinishedWithCheckpoints(checkpoints);

			if (levels.Count == 0)
			{
				continue;
			}

			awards.Add(
				OnLevels(
					kind,
					$"{UiNumbers.Noun(levels.Count, "level")} finished with {checkpoints} checkpoints or more",
					"",
					levels
				)
			);
		}
	}

	private static void AddComeback(List<RunAward> awards, RunStatistics stats)
	{
		List<Level> levels = stats.TakenInLastMilliseconds(ComebackMs);

		if (levels.Count == 0)
		{
			return;
		}

		awards.Add(
			OnLevels(
				TrophyCatalog.Comeback,
				$"{UiNumbers.Noun(levels.Count, "target")} in the clock's last 10 seconds",
				"",
				levels
			)
		);
	}

	/// <summary>The level a lost duel leaves the player is the hunt's last.</summary>
	private static void AddConsolationPrize(List<RunAward> awards, AthCtx ctx, string goal)
	{
		Level level = ctx.CurrentLevel;

		if (!ctx.DuelLost || level == null || !level.TargetBeaten)
		{
			return;
		}

		awards.Add(
			OnLevel(
				TrophyCatalog.ConsolationPrize,
				"1",
				$"{goal} taken after the duel was lost",
				level,
				Color.Zeepkist.Medal.AuthorText
			)
		);
	}

	private static void AddCrashes(List<RunAward> awards, RunStatistics stats)
	{
		int crashes = stats.TotalCrashes;

		if (crashes == 0)
		{
			return;
		}

		awards.Add(
			new RunAward(
				TrophyCatalog.Crashes,
				UiNumbers.Text(crashes),
				crashes == 1 ? "crash" : "crashes",
				"",
				Uids(stats.CrashedLevels),
				Color.Style.Status.Bad
			)
		);
	}

	private static void AddCrushedIt(List<RunAward> awards, RunStatistics stats)
	{
		List<Level> levels = stats.CrushedLevels;

		if (levels.Count == 0)
		{
			return;
		}

		awards.Add(
			OnLevels(TrophyCatalog.CrushedIt, $"{UiNumbers.Noun(levels.Count, "target")} 20% under the author time", "", levels)
		);
	}

	private static void AddDaredevil(List<RunAward> awards, RunStatistics stats)
	{
		List<Level> levels = stats.TakenAfterCrashes(DaredevilCrashes);

		if (levels.Count == 0)
		{
			return;
		}

		awards.Add(
			OnLevels(
				TrophyCatalog.Daredevil,
				$"{UiNumbers.Noun(levels.Count, "target")} taken after 10 crashes or more",
				"",
				levels
			)
		);
	}

	private static void AddDejaVu(List<RunAward> awards, RunStatistics stats)
	{
		List<Level> levels = stats.DejaVuLevels;

		if (levels.Count == 0)
		{
			return;
		}

		awards.Add(
			OnLevels(
				TrophyCatalog.DejaVu,
				$"{UiNumbers.Noun(levels.Count, "level")} finished in the same best time twice",
				"",
				levels
			)
		);
	}

	private static void AddDistance(List<RunAward> awards, RunStatistics stats)
	{
		double meters = stats.TotalDistanceMeters;

		if (meters <= 0d)
		{
			return;
		}

		string km = (meters / 1000d).ToString("0.0", CultureInfo.InvariantCulture);

		awards.Add(
			new RunAward(
				TrophyCatalog.Distance,
				$"{km} km",
				"driven in this hunt",
				"",
				[],
				TrophyCatalog.ColorOf(TrophyTier.Stats)
			)
		);
	}

	private static void AddFanClub(List<RunAward> awards, RunStatistics stats)
	{
		(string author, List<Level> levels) = stats.MostBeatenAuthor;

		if (levels == null || levels.Count == 0)
		{
			return;
		}

		awards.Add(
			new RunAward(
				TrophyCatalog.FanClub,
				$"{UiNumbers.Text(levels.Count)}x",
				"levels taken by",
				author,
				Uids(levels),
				Color.Style.Text.AuthorName
			)
		);
	}

	private static void AddFewestCheckpoints(List<RunAward> awards, RunStatistics stats)
	{
		Level level = stats.FewestCheckpoints;

		if (level == null)
		{
			return;
		}

		awards.Add(
			OnLevel(
				TrophyCatalog.FewestCheckpoints,
				UiNumbers.Text(level.Checkpoints),
				$"{UiNumbers.Noun(level.Checkpoints, "checkpoint")} on one level",
				level,
				TrophyCatalog.ColorOf(TrophyTier.Stats)
			)
		);
	}

	private static void AddFewestTries(List<RunAward> awards, RunStatistics stats)
	{
		Level level = stats.EasiestBeatenLevel;

		if (level == null)
		{
			return;
		}

		awards.Add(
			OnLevel(
				TrophyCatalog.FewestTries,
				UiNumbers.Text(level.Attempt),
				level.Attempt == 1 ? "attempt for one target" : "attempts for one target",
				level,
				TrophyCatalog.ColorOf(TrophyTier.Stats)
			)
		);
	}

	/// <summary>The very first hunt, wherever and however it was played: the collection has nothing yet.</summary>
	private static void AddFirstHunt(List<RunAward> awards)
	{
		if (Plugin.Instance.Services.Trophies.Records.Any(record => record.Title == TrophyCatalog.FirstHunt.Title))
		{
			return;
		}

		awards.Add(
			new RunAward(
				TrophyCatalog.FirstHunt,
				"1",
				"welcome to the hunt",
				"",
				[],
				TrophyCatalog.ColorOf(TrophyCatalog.FirstHunt.Tier)
			)
		);
	}

	private static void AddFlatliner(List<RunAward> awards, RunStatistics stats)
	{
		List<Level> levels = stats.LongestMissStreak;

		if (levels.Count < FlatlineMisses)
		{
			return;
		}

		awards.Add(OnLevels(TrophyCatalog.Flatliner, "levels missed in a row", "", levels));
	}

	private static void AddFlawlessRun(List<RunAward> awards, RunStatistics stats)
	{
		List<Level> levels = stats.FlawlessLevels;

		if (levels.Count < FlawlessTargets)
		{
			return;
		}

		awards.Add(OnLevels(TrophyCatalog.FlawlessRun, "levels taken, not one skipped", "", levels));
	}

	private static void AddFrequentFlyer(List<RunAward> awards, RunStatistics stats)
	{
		double seconds = stats.TotalAirSeconds;

		if (seconds < FrequentFlyerSeconds)
		{
			return;
		}

		awards.Add(Timed(TrophyCatalog.FrequentFlyer, seconds, "in the air"));
	}

	private static void AddFunPrizes(List<RunAward> awards, RunStatistics stats, AthCtx ctx, string goal)
	{
		AddAbsoluteOiia(awards, stats);
		AddCatAstrophe(awards, stats);
		AddHateAtFirstSight(awards, stats);
		AddOwnMap(awards, stats, ctx.Settings);
		AddConsolationPrize(awards, ctx, goal);
		AddStubborn(awards, stats);
		AddHaunted(awards, stats);
		AddFlatliner(awards, stats);
		AddStayHydrated(awards, ctx);
		AddSleeptime(awards, ctx);
		AddRunnerUp(awards, stats, ctx.Settings);
		AddTimeSink(awards, stats);
		AddSkipHappy(awards, stats);
		AddWrittenOff(awards, stats);
		AddCrashes(awards, stats);
		AddWheels(awards, stats);
	}

	private static void AddGgEz(List<RunAward> awards, RunStatistics stats)
	{
		List<Level> levels = stats.OneShotLevels;

		if (levels.Count == 0)
		{
			return;
		}

		awards.Add(
			new RunAward(
				TrophyCatalog.GgEz,
				UiNumbers.Text(levels.Count),
				"taken on the very first attempt",
				"",
				Uids(levels),
				Color.Style.Status.Positive
			)
		);
	}

	private static void AddGlobetrotter(List<RunAward> awards, RunStatistics stats)
	{
		List<Level> levels = stats.LevelPerAuthor;

		if (levels.Count < GlobetrotterAuthors)
		{
			return;
		}

		awards.Add(OnLevels(TrophyCatalog.Globetrotter, "different authors", "", levels));
	}

	private static void AddHateAtFirstSight(List<RunAward> awards, RunStatistics stats)
	{
		List<Level> levels = stats.SkippedEarly(FirstSightSeconds);

		if (levels.Count == 0)
		{
			return;
		}

		awards.Add(
			OnLevels(
				TrophyCatalog.HateAtFirstSight,
				$"{UiNumbers.Noun(levels.Count, "level")} skipped within 10 seconds",
				"",
				levels
			)
		);
	}

	private static void AddHaunted(List<RunAward> awards, RunStatistics stats)
	{
		(string author, List<Level> levels) = stats.MostMissedAuthor;

		if (levels == null)
		{
			return;
		}

		awards.Add(
			new RunAward(
				TrophyCatalog.Haunted,
				$"{UiNumbers.Text(levels.Count)}x",
				"levels got away, all by",
				author,
				Uids(levels),
				Color.Style.Text.AuthorName
			)
		);
	}

	private static void AddJack(List<RunAward> awards, TrophyKind kind, HashSet<string> touched, List<string> all)
	{
		if (!all.All(touched.Contains))
		{
			return;
		}

		awards.Add(
			new RunAward(
				kind,
				UiNumbers.Text(all.Count),
				"surfaces driven on - every one there is",
				"",
				[],
				TrophyCatalog.ColorOf(kind.Tier)
			)
		);
	}

	/// <summary>Both Jacks, the first with every kind of ice counted as one.</summary>
	private static void AddJackOfAllTrades(List<RunAward> awards, RunStatistics stats)
	{
		List<string> all = GameSurfaces.All.ToList();
		HashSet<string> touched = stats.SurfacesTouched;

		AddJack(awards, TrophyCatalog.JackOfAllTradesTwo, touched, all);
		AddJack(
			awards,
			TrophyCatalog.JackOfAllTrades,
			new HashSet<string>(touched.Select(GameSurfaces.Merged)),
			all.Select(GameSurfaces.Merged).Distinct().ToList()
		);
	}

	private static void AddKleptomancy(List<RunAward> awards, RunStatistics stats)
	{
		List<Level> levels = stats.KleptomancyLevels;

		if (levels.Count == 0)
		{
			return;
		}

		awards.Add(OnLevels(TrophyCatalog.Kleptomancy, "players robbed of a world record", "", levels));
	}

	private static void AddLongestAirtime(List<RunAward> awards, RunStatistics stats)
	{
		Level level = stats.LongestAirLevel;

		if (level == null)
		{
			return;
		}

		awards.Add(
			OnLevel(
				TrophyCatalog.LongestAirtime,
				Seconds(level.LongestAirSeconds),
				"in the air in one go",
				level,
				TrophyCatalog.ColorOf(TrophyTier.Stats)
			)
		);
	}

	private static void AddLoveAtFirstSight(List<RunAward> awards, RunStatistics stats)
	{
		List<Level> levels = stats.LovedLevels(LoveFinishes);

		if (levels.Count == 0)
		{
			return;
		}

		awards.Add(
			OnLevels(
				TrophyCatalog.LoveAtFirstSight,
				$"{UiNumbers.Noun(levels.Count, "level")} taken at once, then finished {LoveFinishes} more times",
				"",
				levels
			)
		);
	}

	private static void AddMarathon(List<RunAward> awards, AthCtx ctx)
	{
		if (ctx.Levels.Count < MarathonLevels)
		{
			return;
		}

		awards.Add(
			new RunAward(
				TrophyCatalog.Marathon,
				UiNumbers.Text(ctx.Levels.Count),
				"levels in one hunt",
				"",
				[],
				TrophyCatalog.ColorOf(TrophyCatalog.Marathon.Tier)
			)
		);
	}

	/// <summary>The closest target taken, and the one beaten by the most when that is another level.</summary>
	private static void AddMargins(List<RunAward> awards, RunStatistics stats, string goal)
	{
		Level closest = stats.ClosestAuthorTime;

		if (closest == null)
		{
			return;
		}

		awards.Add(
			OnLevel(TrophyCatalog.ClosestWin, Margin(closest), $"under the {goal}", closest, Color.Zeepkist.Medal.AuthorText)
		);

		Level biggest = stats.BiggestAuthorMargin;

		if (ReferenceEquals(biggest, closest))
		{
			return;
		}

		awards.Add(OnLevel(TrophyCatalog.BiggestWin, Margin(biggest), $"under the {goal}", biggest, Color.Style.Status.Positive));
	}

	private static void AddMostCheckpoints(List<RunAward> awards, RunStatistics stats)
	{
		Level level = stats.MostCheckpoints;

		if (level == null || level.Checkpoints <= 0)
		{
			return;
		}

		awards.Add(
			OnLevel(
				TrophyCatalog.MostCheckpoints,
				UiNumbers.Text(level.Checkpoints),
				$"{UiNumbers.Noun(level.Checkpoints, "checkpoint")} on one level",
				level,
				TrophyCatalog.ColorOf(TrophyTier.Stats)
			)
		);
	}

	private static void AddMostCrashes(List<RunAward> awards, RunStatistics stats)
	{
		Level level = stats.MostCrashedLevel;

		if (level == null)
		{
			return;
		}

		awards.Add(
			OnLevel(
				TrophyCatalog.MostCrashes,
				UiNumbers.Text(level.Crashes),
				level.Crashes == 1 ? "crash on one level" : "crashes on one level",
				level,
				TrophyCatalog.ColorOf(TrophyTier.Stats)
			)
		);
	}

	private static void AddMostPlayedAuthor(List<RunAward> awards, RunStatistics stats)
	{
		(string author, List<Level> levels) = stats.HauntingAuthor;

		if (levels == null)
		{
			return;
		}

		awards.Add(
			new RunAward(
				TrophyCatalog.MostPlayedAuthor,
				$"{UiNumbers.Text(levels.Count)}x",
				"levels, all by",
				author,
				Uids(levels),
				TrophyCatalog.ColorOf(TrophyTier.Stats)
			)
		);
	}

	private static void AddNeverGiveUp(List<RunAward> awards, RunStatistics stats)
	{
		Level level = stats.HardestTaken;

		if (level == null || level.Attempt < NeverGiveUpAttempts)
		{
			return;
		}

		awards.Add(
			OnLevel(
				TrophyCatalog.NeverGiveUp,
				UiNumbers.Text(level.Attempt),
				"attempts, and taken in the end",
				level,
				Color.Style.Status.Positive
			)
		);
	}

	private static void AddNewBest(List<RunAward> awards, AthCtx ctx)
	{
		if (!ctx.NewBest)
		{
			return;
		}

		awards.Add(
			new RunAward(
				TrophyCatalog.NewBest,
				UiNumbers.Text(ctx.AuthorMedals),
				$"{UiNumbers.Noun(ctx.AuthorMedals, "target")} - more than ever under these rules",
				"",
				[],
				TrophyCatalog.ColorOf(TrophyTier.Legendary)
			)
		);
	}

	/// <summary>By the hour on this machine as the hunt ends.</summary>
	private static void AddNightOwl(List<RunAward> awards)
	{
		DateTime now = DateTime.Now;

		if (now.Hour >= NightOwlUntilHour)
		{
			return;
		}

		awards.Add(
			new RunAward(
				TrophyCatalog.NightOwl,
				now.ToString("HH:mm"),
				"when the hunt ended",
				"",
				[],
				TrophyCatalog.ColorOf(TrophyCatalog.NightOwl.Tier)
			)
		);
	}

	private static void AddNoHands(List<RunAward> awards, RunStatistics stats)
	{
		List<Level> levels = stats.HandsFreeLevels;

		if (levels.Count == 0)
		{
			return;
		}

		awards.Add(
			OnLevels(
				TrophyCatalog.NoHands,
				$"{UiNumbers.Noun(levels.Count, "level")} finished without touching anything",
				"",
				levels
			)
		);
	}

	private static void AddOnWheels(List<RunAward> awards, RunStatistics stats)
	{
		double[] wheels = stats.WheelTotals;
		double all = wheels.Sum();

		if (all <= 0d)
		{
			return;
		}

		string shares = $"on 4 wheels - 3: {Percent(wheels[3] / all)} - 2: {Percent(wheels[2] / all)} - " +
		                $"1: {Percent(wheels[1] / all)} - in the air: {Percent(wheels[0] / all)}";

		awards.Add(
			new RunAward(
				TrophyCatalog.OnWheels,
				Percent(wheels[4] / all),
				shares,
				"",
				[],
				TrophyCatalog.ColorOf(TrophyTier.Stats)
			)
		);
	}

	private static void AddOvertime(List<RunAward> awards, AthCtx ctx, string goal)
	{
		Level level = ctx.CurrentLevel;

		if (!ctx.Overtime || ctx.DuelLost || level == null || !level.TargetBeaten)
		{
			return;
		}

		awards.Add(
			OnLevel(
				TrophyCatalog.Overtime,
				"0:00",
				$"{goal} taken after the clock ran out",
				level,
				Color.Zeepkist.Medal.AuthorText
			)
		);
	}

	/// <summary>Only on fully random levels: any other pool could be picked to hold them.</summary>
	private static void AddOwnMap(List<RunAward> awards, RunStatistics stats, RunSettings settings)
	{
		List<Level> levels = stats.OwnLevels;

		if (levels.Count == 0 || settings.Pool != LevelPool.Any)
		{
			return;
		}

		awards.Add(OnLevels(TrophyCatalog.OwnMap, "of your own levels came up", "", levels));
	}

	private static void AddPhotoFinish(List<RunAward> awards, RunStatistics stats)
	{
		List<Level> levels = stats.PhotoFinishLevels;

		if (levels.Count == 0)
		{
			return;
		}

		awards.Add(
			OnLevels(
				TrophyCatalog.PhotoFinish,
				$"{UiNumbers.Noun(levels.Count, "target")} taken by a thousandth or less",
				"",
				levels
			)
		);
	}

	/// <summary>Only outside a hunt for uncharted levels: in one, every level is.</summary>
	private static void AddPioneer(List<RunAward> awards, RunStatistics stats, RunSettings settings)
	{
		List<Level> levels = stats.UnchartedLevels;

		if (levels.Count == 0 || settings.Pool == LevelPool.NoRecords)
		{
			return;
		}

		awards.Add(
			OnLevels(TrophyCatalog.Pioneer, $"{UiNumbers.Noun(levels.Count, "level")} nobody had a record on", "", levels)
		);
	}

	private static void AddPurist(List<RunAward> awards, RunStatistics stats)
	{
		List<Level> levels = stats.PuristLevels;

		if (levels.Count < PuristTargets)
		{
			return;
		}

		awards.Add(OnLevels(TrophyCatalog.Purist, "targets, and not one skip", "", levels));
	}

	private static void AddRiolu(List<RunAward> awards, RunStatistics stats)
	{
		List<Level> levels = stats.RioluLevels;

		if (levels.Count == 0)
		{
			return;
		}

		awards.Add(OnLevels(TrophyCatalog.Riolu, $"{UiNumbers.Noun(levels.Count, "world record")} under 20 km/h", "", levels));
	}

	private static void AddRunnerUp(List<RunAward> awards, RunStatistics stats, RunSettings settings)
	{
		List<Level> levels = stats.RunnerUpLevels;

		if (levels.Count == 0 || !settings.HasSkipMedal)
		{
			return;
		}

		awards.Add(
			new RunAward(
				TrophyCatalog.RunnerUp,
				UiNumbers.Text(levels.Count),
				$"{UiNumbers.Noun(levels.Count, "level")} with {settings.SkipName.ToLowerInvariant()} and nothing more",
				"",
				Uids(levels),
				Color.Zeepkist.Medal.Gold
			)
		);
	}

	/// <summary>Every sightread up to the longest level the hunt sightread, so no tier is missing from the collection.</summary>
	private static void AddSightread(List<RunAward> awards, RunStatistics stats)
	{
		foreach ((int seconds, TrophyKind kind) in Sightreads)
		{
			List<Level> levels = stats.SightreadLevels(seconds);

			if (levels.Count == 0)
			{
				continue;
			}

			awards.Add(OnLevels(kind, $"{UiNumbers.Noun(levels.Count, "new level")} finished on the first attempt", "", levels));
		}
	}

	private static void AddSightseer(List<RunAward> awards, AthCtx ctx)
	{
		if (ctx.PhotoSeconds < SightseerSeconds)
		{
			return;
		}

		awards.Add(Timed(TrophyCatalog.Sightseer, ctx.PhotoSeconds, "in photo mode"));
	}

	private static void AddSkipHappy(List<RunAward> awards, RunStatistics stats)
	{
		List<Level> levels = stats.PenaltySkippedLevels;

		if (levels.Count < Habit)
		{
			return;
		}

		awards.Add(
			new RunAward(
				TrophyCatalog.SkipHappy,
				UiNumbers.Text(levels.Count),
				"skips that cost time",
				"",
				Uids(levels),
				Color.Style.Skip.Penalty
			)
		);
	}

	private static void AddSkyHigh(List<RunAward> awards, RunStatistics stats, HuntMedal goal)
	{
		int index = RunSettings.LadderIndex(goal) - SkyHighSteps;

		if (index < 0)
		{
			return;
		}

		HuntMedal medal = RunSettings.Ladder[index];
		List<Level> levels = stats.LevelsBeating(medal);

		if (levels.Count == 0)
		{
			return;
		}

		awards.Add(
			OnLevels(TrophyCatalog.SkyHigh, $"beaten past the {RunSettings.NameOf(medal).ToLowerInvariant()}", "", levels)
		);
	}

	private static void AddSleeptime(List<RunAward> awards, AthCtx ctx)
	{
		if (ctx.LongestBreakSeconds < SleeptimeSeconds)
		{
			return;
		}

		awards.Add(Timed(TrophyCatalog.Sleeptime, ctx.LongestBreakSeconds, "of break in one go - good morning"));
	}

	private static void AddSoClose(List<RunAward> awards, RunStatistics stats, string goal)
	{
		Level level = stats.ClosestMiss;

		if (level == null)
		{
			return;
		}

		awards.Add(
			OnLevel(
				TrophyCatalog.SoClose,
				TimeFormatter.FormatDelta(level.PersonalBestTime - level.TargetTime),
				$"short of the {goal}",
				level,
				Color.Style.Status.Warning
			)
		);
	}

	private static void AddSpeedrun(List<RunAward> awards, RunStatistics stats, string goal)
	{
		Level level = stats.FastestAuthorTime;

		if (level == null)
		{
			return;
		}

		awards.Add(
			OnLevel(
				TrophyCatalog.Speedrun,
				level.GetPlayDuration().ToFormattedString(),
				$"from arriving to the {goal}",
				level,
				Color.Style.Status.Positive
			)
		);
	}

	private static void AddSpotless(List<RunAward> awards, RunStatistics stats)
	{
		List<Level> levels = stats.SpotlessLevels;

		if (levels.Count < SpotlessTargets)
		{
			return;
		}

		awards.Add(
			new RunAward(
				TrophyCatalog.Spotless,
				UiNumbers.Text(levels.Count),
				"taken without a crash or a lost wheel",
				"",
				Uids(levels),
				Color.Style.Status.Positive
			)
		);
	}

	/// <summary>The bests of the run nearly every run has, apart from the trophies.</summary>
	private static void AddStats(List<RunAward> awards, RunStatistics stats, string goal)
	{
		AddMargins(awards, stats, goal);
		AddSpeedrun(awards, stats, goal);
		AddTopSpeed(awards, stats);
		AddSoClose(awards, stats, goal);
		AddTriesPerTarget(awards, stats);
		AddTimePerTarget(awards, stats);
		AddFewestTries(awards, stats);
		AddTimeWasted(awards, stats);
		AddMostPlayedAuthor(awards, stats);
		AddMostCrashes(awards, stats);
		AddLongestAirtime(awards, stats);
		AddDistance(awards, stats);
		AddSurfaces(awards, stats);
		AddOnWheels(awards, stats);
		AddTotalCheckpoints(awards, stats);
		AddMostCheckpoints(awards, stats);
		AddFewestCheckpoints(awards, stats);
	}

	private static void AddStayHydrated(List<RunAward> awards, AthCtx ctx)
	{
		if (ctx.LongestBreakSeconds < HydratedSeconds)
		{
			return;
		}

		awards.Add(Timed(TrophyCatalog.StayHydrated, ctx.LongestBreakSeconds, "of break in one go"));
	}

	/// <summary>
	///     Every hot streak up to the longest the hunt reached, so no tier of it is missing from the collection.
	/// </summary>
	private static void AddStreak(List<RunAward> awards, RunStatistics stats)
	{
		List<Level> streak = stats.LongestAuthorStreak;

		foreach ((int targets, TrophyKind kind) in Streaks)
		{
			if (streak.Count < targets)
			{
				continue;
			}

			awards.Add(
				new RunAward(
					kind,
					UiNumbers.Text(streak.Count),
					"levels taken in a row",
					"",
					Uids(streak),
					TrophyCatalog.ColorOf(kind.Tier)
				)
			);
		}
	}

	private static void AddStubborn(List<RunAward> awards, RunStatistics stats)
	{
		Level level = stats.MostAttemptsMissed;

		if (level == null || level.Attempt < StubbornAttempts)
		{
			return;
		}

		awards.Add(
			OnLevel(
				TrophyCatalog.Stubborn,
				UiNumbers.Text(level.Attempt),
				"attempts, and it still got away",
				level,
				Color.Style.Status.Warning
			)
		);
	}

	/// <summary>How many of the surfaces there are the run drove on, and each one's share of the time on the ground.</summary>
	private static void AddSurfaces(List<RunAward> awards, RunStatistics stats)
	{
		List<KeyValuePair<string, double>> totals = stats.SurfaceTotals;
		double all = totals.Sum(entry => entry.Value);

		if (all <= 0d)
		{
			return;
		}

		string shares = string.Join(" - ", totals.Select(entry => $"{entry.Key} {Percent(entry.Value / all)}"));

		awards.Add(
			new RunAward(
				TrophyCatalog.SurfacesDriven,
				$"{totals.Count} of {GameSurfaces.All.Count}",
				shares,
				"",
				[],
				TrophyCatalog.ColorOf(TrophyTier.Stats)
			)
		);
	}

	private static void AddTimePerTarget(List<RunAward> awards, RunStatistics stats)
	{
		TimeSpan time = stats.AverageTimePerAuthorTime;

		if (time <= TimeSpan.Zero)
		{
			return;
		}

		awards.Add(
			new RunAward(
				TrophyCatalog.TimePerTarget,
				time.ToFormattedString(),
				"per target",
				"",
				[],
				TrophyCatalog.ColorOf(TrophyTier.Stats)
			)
		);
	}

	private static void AddTimeSink(List<RunAward> awards, RunStatistics stats)
	{
		Level level = stats.BiggestTimeSink;

		if (level == null)
		{
			return;
		}

		awards.Add(
			OnLevel(
				TrophyCatalog.TimeSink,
				level.GetPlayDuration().ToFormattedString(),
				"spent on one level",
				level,
				Color.Style.Status.Bad
			)
		);
	}

	private static void AddTimeWasted(List<RunAward> awards, RunStatistics stats)
	{
		TimeSpan time = stats.TotalTimeWasted;

		if (time <= TimeSpan.Zero)
		{
			return;
		}

		awards.Add(
			new RunAward(
				TrophyCatalog.TimeWasted,
				time.ToFormattedString(),
				"on levels skipped for a penalty",
				"",
				Uids(stats.PenaltySkippedLevels),
				TrophyCatalog.ColorOf(TrophyTier.Stats)
			)
		);
	}

	private static void AddToboggan(List<RunAward> awards, RunStatistics stats)
	{
		List<Level> levels = stats.WheellessFinishes;

		if (levels.Count == 0)
		{
			return;
		}

		awards.Add(
			OnLevels(TrophyCatalog.Toboggan, $"{UiNumbers.Noun(levels.Count, "level")} finished without a wheel", "", levels)
		);
	}

	private static void AddTopGun(List<RunAward> awards, RunStatistics stats)
	{
		Level level = stats.FastestLevel;

		if (level == null || level.TopSpeedKmh < SoundBarrierKmh)
		{
			return;
		}

		awards.Add(
			OnLevel(
				TrophyCatalog.TopGun,
				$"{UiNumbers.Text((int)level.TopSpeedKmh)} km/h",
				"faster than sound",
				level,
				TrophyCatalog.ColorOf(TrophyCatalog.TopGun.Tier)
			)
		);
	}

	private static void AddTopSpeed(List<RunAward> awards, RunStatistics stats)
	{
		(Level level, double speed) = stats.TopSpeed;

		if (level == null || speed <= 0d)
		{
			return;
		}

		awards.Add(
			OnLevel(
				TrophyCatalog.TopSpeed,
				$"{UiNumbers.Text((int)speed)} km/h",
				"through a checkpoint",
				level,
				Color.Style.Value.Speed
			)
		);
	}

	/// <summary>The share on all four wheels big, and every other number of wheels under it.</summary>
	private static void AddTotalCheckpoints(List<RunAward> awards, RunStatistics stats)
	{
		int checkpoints = stats.TotalCheckpoints;

		if (checkpoints <= 0)
		{
			return;
		}

		awards.Add(
			new RunAward(
				TrophyCatalog.TotalCheckpoints,
				UiNumbers.Text(checkpoints),
				$"{UiNumbers.Noun(checkpoints, "checkpoint")} on the levels of this hunt",
				"",
				[],
				TrophyCatalog.ColorOf(TrophyTier.Stats)
			)
		);
	}

	private static void AddTriesPerTarget(List<RunAward> awards, RunStatistics stats)
	{
		double tries = stats.AverageAttemptsPerAuthorTime;

		if (tries <= 0d)
		{
			return;
		}

		awards.Add(
			new RunAward(
				TrophyCatalog.TriesPerTarget,
				tries.ToString("0.0", CultureInfo.InvariantCulture),
				"attempts per target",
				"",
				[],
				TrophyCatalog.ColorOf(TrophyTier.Stats)
			)
		);
	}

	private static void AddTrophies(List<RunAward> awards, RunStatistics stats, AthCtx ctx, string goal)
	{
		AddFlawlessRun(awards, stats);
		AddPurist(awards, stats);
		AddSpotless(awards, stats);
		AddNewBest(awards, ctx);
		AddYahtzee(awards, stats);
		AddBountyHunter(awards, stats);
		AddJackOfAllTrades(awards, stats);
		AddRiolu(awards, stats);
		AddKleptomancy(awards, stats);
		AddBigThree(awards, stats);
		AddDejaVu(awards, stats);
		AddPhotoFinish(awards, stats);
		AddSkyHigh(awards, stats, ctx.Settings.Goal);
		AddUnbeaten(awards, stats);
		AddOvertime(awards, ctx, goal);
		AddCrushedIt(awards, stats);
		AddTopGun(awards, stats);
		AddNoHands(awards, stats);
		AddCheckpointCounter(awards, stats);
		AddSightread(awards, stats);
		AddWorthIt(awards, stats);
		AddAnyPercent(awards, stats);
		AddCatPerson(awards, stats);
		AddToboggan(awards, stats);
		AddSightseer(awards, ctx);
		AddComeback(awards, stats);
		AddArchaeologist(awards, stats);
		AddUnderArrest(awards, stats);
		AddMarathon(awards, ctx);
		AddDaredevil(awards, stats);
		AddWheelieKing(awards, stats);
		AddFrequentFlyer(awards, stats);
		AddAboveGoal(awards, stats, ctx.Settings.Goal, goal);
		AddPioneer(awards, stats, ctx.Settings);
		AddNeverGiveUp(awards, stats);
		AddFanClub(awards, stats);
		AddNightOwl(awards);
		AddGgEz(awards, stats);
		AddLoveAtFirstSight(awards, stats);
		AddStreak(awards, stats);
		AddGlobetrotter(awards, stats);
	}

	private static void AddUnbeaten(List<RunAward> awards, RunStatistics stats)
	{
		List<Level> levels = stats.UnbeatenLevels;

		if (levels.Count == 0)
		{
			return;
		}

		awards.Add(
			OnLevels(TrophyCatalog.Unbeaten, $"{UiNumbers.Noun(levels.Count, "author time")} nobody had beaten", "", levels)
		);
	}

	private static void AddUnderArrest(List<RunAward> awards, RunStatistics stats)
	{
		double seconds = stats.TotalArmsUpSeconds;

		if (seconds < ArmsUpSeconds)
		{
			return;
		}

		awards.Add(
			new RunAward(
				TrophyCatalog.UnderArrest,
				Duration(seconds),
				"with your arms up",
				"",
				Uids(stats.ArmsUpLevels),
				TrophyCatalog.ColorOf(TrophyCatalog.UnderArrest.Tier)
			)
		);
	}

	private static void AddWheelieKing(List<RunAward> awards, RunStatistics stats)
	{
		Level level = stats.LongestTwoWheelLevel;

		if (level == null || level.LongestTwoWheelSeconds < WheelieSeconds)
		{
			return;
		}

		awards.Add(
			OnLevel(
				TrophyCatalog.WheelieKing,
				Seconds(level.LongestTwoWheelSeconds),
				"on two wheels in one go",
				level,
				TrophyCatalog.ColorOf(TrophyCatalog.WheelieKing.Tier)
			)
		);
	}

	private static void AddWheels(List<RunAward> awards, RunStatistics stats)
	{
		int wheels = stats.TotalWheelsLost;

		if (wheels == 0)
		{
			return;
		}

		awards.Add(
			new RunAward(
				TrophyCatalog.Wheels,
				UiNumbers.Text(wheels),
				wheels == 1 ? "wheel left behind" : "wheels left behind",
				"",
				Uids(stats.WheelLostLevels),
				Color.Style.Status.Warning
			)
		);
	}

	private static void AddWorthIt(List<RunAward> awards, RunStatistics stats)
	{
		List<Level> levels = stats.LongFreeSkips(WorthItSeconds);

		if (levels.Count == 0)
		{
			return;
		}

		awards.Add(OnLevels(TrophyCatalog.WorthIt, $"long {UiNumbers.Noun(levels.Count, "level")} skipped for free", "", levels));
	}

	private static void AddWrittenOff(List<RunAward> awards, RunStatistics stats)
	{
		List<Level> levels = stats.BrokenLevels;

		if (levels.Count == 0)
		{
			return;
		}

		awards.Add(
			new RunAward(
				TrophyCatalog.WrittenOff,
				UiNumbers.Text(levels.Count),
				levels.Count == 1 ? "level written off as broken" : "levels written off as broken",
				"",
				Uids(levels),
				Color.Style.Status.Warning
			)
		);
	}

	private static void AddYahtzee(List<RunAward> awards, RunStatistics stats)
	{
		List<Level> levels = stats.YahtzeeLevels;

		if (levels.Count == 0)
		{
			return;
		}

		awards.Add(OnLevels(TrophyCatalog.Yahtzee, "levels in a row: world record, apex, expert, author, gold", "", levels));
	}

	/// <summary>Seconds as minutes and seconds, the way the clock reads.</summary>
	private static string Duration(double seconds)
	{
		return TimeSpan.FromSeconds(seconds).ToFormattedString();
	}

	private static string Margin(Level level)
	{
		return TimeFormatter.FormatDelta(-RunStatistics.TargetMargin(level));
	}

	private static RunAward OnLevel(TrophyKind kind, string value, string caption, Level level, Color32 colour)
	{
		return new RunAward(kind, value, caption, level.Name, [level.LevelUid], colour);
	}

	/// <summary>A trophy counted over several levels, in its tier's color.</summary>
	private static RunAward OnLevels(TrophyKind kind, string caption, string detail, List<Level> levels)
	{
		return new RunAward(kind, UiNumbers.Text(levels.Count), caption, detail, Uids(levels), TrophyCatalog.ColorOf(kind.Tier));
	}

	private static string Percent(double share)
	{
		double percent = Math.Round(share * 100d);

		if (percent == 0d && share > 0d)
		{
			return _underOnePercent;
		}

		return $"{percent.ToString(CultureInfo.InvariantCulture)}%";
	}

	private static string Seconds(double seconds)
	{
		return $"{seconds.ToString("0.0", CultureInfo.InvariantCulture)} s";
	}

	/// <summary>A trophy for time spent over the whole run, in its tier's color.</summary>
	private static RunAward Timed(TrophyKind kind, double seconds, string caption)
	{
		return new RunAward(kind, Duration(seconds), caption, "", [], TrophyCatalog.ColorOf(kind.Tier));
	}

	private static List<string> Uids(IEnumerable<Level> levels)
	{
		return levels.Select(level => level.LevelUid).ToList();
	}
}
