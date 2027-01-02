using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using AuthorTimeHunting.Entities;
using AuthorTimeHunting.Gamemodes;
using AuthorTimeHunting.Util;

namespace AuthorTimeHunting.States.Ath;

/// <summary>
///     The numbers behind the end-of-run summary, derived read-only from the levels a run played.
/// </summary>
public class RunStatistics
{
	public const double TimeSinkThresholdInMinutes = 5;

	public const int HauntingAuthorMinimumLevels = 2;

	/// <summary>How many world records taken from one player make a BOUNTY HUNTER.</summary>
	public const int BountyRecords = 4;

	/// <summary>How many players' world records make a KLEPTOMANCY.</summary>
	public const int KleptomancyRecords = 5;

	/// <summary>How many targets by one author make a fan.</summary>
	public const int FanClubLevels = 3;

	/// <summary>How close a photo finish is, in milliseconds, and how far under the author time a crushed one is.</summary>
	public const int PhotoFinishMs = 1;

	public const double CrushedShare = 0.8;

	/// <summary>A Yahtzee's best medals, one level each, in any order.</summary>
	private static readonly IReadOnlyList<HuntMedal?> _yahtzee =
	[
		HuntMedal.WorldRecord, HuntMedal.Apex, HuntMedal.Expert, HuntMedal.Author, HuntMedal.Gold,
	];

	private readonly IReadOnlyList<Level> _levels;

	public RunStatistics(IReadOnlyList<Level> levels)
	{
		_levels = levels ?? new List<Level>();
	}

	public int TotalAttempts => _levels.Sum(level => level.Attempt);

	public List<Level> OneShotLevels => _levels.Where(level => level.TargetBeaten && level.Attempt == 1).ToList();

	/// <summary>The targets taken without a single crash or a wheel lost.</summary>
	public List<Level> SpotlessLevels =>
		_levels.Where(level => level.TargetBeaten && level.Crashes == 0 && level.WheelsLost == 0).ToList();

	/// <summary>The levels where the skip medal was the best the run got.</summary>
	public List<Level> RunnerUpLevels => _levels.Where(level => level.Status == LevelStatus.Second).ToList();

	public List<Level> PenaltySkippedLevels => _levels.Where(level => level.PenaltySkipped).ToList();

	public List<Level> BrokenLevels => _levels.Where(level => level.LevelBroken).ToList();

	/// <summary>The levels with a crash on them, the most crashes first.</summary>
	public List<Level> CrashedLevels =>
		_levels.Where(level => level.Crashes > 0).OrderByDescending(level => level.Crashes).ToList();

	/// <summary>The levels a wheel was lost on, the most wheels first.</summary>
	public List<Level> WheelLostLevels =>
		_levels.Where(level => level.WheelsLost > 0).OrderByDescending(level => level.WheelsLost).ToList();

	public int PenaltySkipCount => _levels.Count(level => level.PenaltySkipped);

	public double AverageAuthorTime
	{
		get
		{
			List<Level> playable = _levels.Where(level => !level.LevelBroken).ToList();
			return playable.Count == 0 ? 0 : playable.Average(level => level.AuthorTime);
		}
	}

	public double AverageAttemptsPerAuthorTime
	{
		get
		{
			List<Level> beaten = BeatenLevels();
			return beaten.Count == 0 ? 0 : beaten.Average(level => level.Attempt);
		}
	}

	public TimeSpan AverageTimePerAuthorTime
	{
		get
		{
			List<Level> beaten = BeatenLevels();

			if (beaten.Count == 0)
			{
				return TimeSpan.Zero;
			}

			return TimeSpan.FromTicks((long)beaten.Average(level => level.GetPlayDuration().Ticks));
		}
	}

	public TimeSpan TotalTimeWasted
	{
		get
		{
			TimeSpan total = TimeSpan.Zero;

			foreach (Level level in _levels)
			{
				total = total.Add(level.TimeWasted);
			}

			return total;
		}
	}

	public Level BiggestTimeSink =>
		_levels.Where(level => !level.LevelBroken && level.GetPlayDuration().TotalMinutes >= TimeSinkThresholdInMinutes)
			.OrderByDescending(level => level.GetPlayDuration())
			.FirstOrDefault();

	public Level EasiestBeatenLevel =>
		_levels.Where(level => level.TargetBeaten)
			.OrderBy(level => level.Attempt)
			.ThenBy(level => level.GetPlayDuration())
			.FirstOrDefault();

	public (string Author, List<Level> Levels) MostBeatenAuthor =>
		_levels.Where(level => level.TargetBeaten)
			.GroupBy(level => level.Author)
			.Where(group => group.Count() >= FanClubLevels)
			.OrderByDescending(group => group.Count())
			.Select(group => (Author: group.Key, Levels: group.ToList()))
			.FirstOrDefault();

	/// <summary>The mapper whose levels came up most often, beaten, broken or skipped.</summary>
	public (string Author, List<Level> Levels) HauntingAuthor =>
		_levels.GroupBy(level => level.Author)
			.Where(group => group.Count() >= HauntingAuthorMinimumLevels)
			.OrderByDescending(group => group.Count())
			.Select(group => (Author: group.Key, Levels: group.ToList()))
			.FirstOrDefault();

	/// <summary>The mapper whose levels got away most often, not taken at least twice.</summary>
	public (string Author, List<Level> Levels) MostMissedAuthor =>
		_levels.Where(level => !level.TargetBeaten && !level.LevelBroken)
			.GroupBy(level => level.Author)
			.Where(group => group.Count() >= HauntingAuthorMinimumLevels)
			.OrderByDescending(group => group.Count())
			.Select(group => (Author: group.Key, Levels: group.ToList()))
			.FirstOrDefault();

	public int TotalCrashes => _levels.Sum(level => level.Crashes);

	public int TotalWheelsLost => _levels.Sum(level => level.WheelsLost);

	/// <summary>The author time beaten by the least: the level whose best was closest to it.</summary>
	public Level ClosestAuthorTime => TimedWins().OrderBy(TargetMargin).FirstOrDefault();

	/// <summary>The author time beaten by the most.</summary>
	public Level BiggestAuthorMargin => TimedWins().OrderByDescending(TargetMargin).FirstOrDefault();

	/// <summary>The author time that took the least of the hour, from arriving on the level to taking it.</summary>
	public Level FastestAuthorTime => BeatenLevels().OrderBy(level => level.GetPlayDuration()).FirstOrDefault();

	/// <summary>The target taken after the most attempts.</summary>
	public Level HardestTaken => BeatenLevels().OrderByDescending(level => level.Attempt).FirstOrDefault();

	/// <summary>The level that got away after the most attempts.</summary>
	public Level MostAttemptsMissed =>
		_levels.Where(level => !level.TargetBeaten && !level.LevelBroken)
			.OrderByDescending(level => level.Attempt)
			.FirstOrDefault();

	/// <summary>The finished level that missed the target by the least.</summary>
	public Level ClosestMiss =>
		_levels.Where(level => !level.TargetBeaten && !level.LevelBroken && level.PersonalBestTime >= 0)
			.OrderBy(level => level.PersonalBestTime - level.TargetTime)
			.FirstOrDefault();

	/// <summary>The most targets taken in a row, in the order the levels were played.</summary>
	public List<Level> LongestAuthorStreak
	{
		get
		{
			List<Level> longest = [];
			List<Level> current = [];

			foreach (Level level in _levels)
			{
				current = level.TargetBeaten ? [.. current, level] : [];
				longest = current.Count > longest.Count ? current : longest;
			}

			return longest;
		}
	}

	/// <summary>
	///     Every target the hunt took, as long as it skipped no level - a broken one aside. The level the hunt ended
	///     on, neither taken nor skipped, does not spoil it. Empty once a skip did.
	/// </summary>
	public List<Level> FlawlessLevels => _levels.Any(level => level.Skipped && !level.LevelBroken) ? [] : BeatenLevels();

	/// <summary>The fastest any checkpoint was driven through on the level's reference run, and on which level.</summary>
	public (Level Level, double Speed) TopSpeed =>
		_levels.Select(level => (Level: level, Speed: FastestCheckpoint(level)))
			.OrderByDescending(entry => entry.Speed)
			.FirstOrDefault();

	/// <summary>The levels whose world record, someone else's, the best run beat.</summary>
	public List<Level> WorldRecordLevels =>
		KnownLevels().Where(level => !level.Board.HeldByYou && level.BestBeats(level.Board.WorldRecordTime)).ToList();

	/// <summary>The player whose world records the run took most of, four at least.</summary>
	public (string Holder, List<Level> Levels) MostRobbedHolder =>
		WorldRecordLevels.GroupBy(level => level.Board.WorldRecordHolderId)
			.Where(group => group.Count() >= BountyRecords)
			.OrderByDescending(group => group.Count())
			.Select(group => (Holder: group.First().Board.WorldRecordHolder, Levels: group.ToList()))
			.FirstOrDefault();

	/// <summary>The first Yahtzee of the run, broken levels left out, or none.</summary>
	public List<Level> YahtzeeLevels
	{
		get
		{
			List<Level> played = _levels.Where(level => !level.LevelBroken).ToList();
			int starts = Math.Max(0, played.Count - _yahtzee.Count + 1);

			return Enumerable.Range(0, starts)
				.Select(start => played.GetRange(start, _yahtzee.Count))
				.FirstOrDefault(row =>
					row.Select(level => level.BestMedal()).OrderBy(medal => medal).SequenceEqual(_yahtzee.OrderBy(medal => medal))
				) ?? [];
		}
	}

	/// <summary>One world record from each of 5 different players or more, or none when fewer were robbed.</summary>
	public List<Level> KleptomancyLevels
	{
		get
		{
			List<Level> levels = WorldRecordLevels.GroupBy(level => level.Board.WorldRecordHolderId)
				.Select(holder => holder.First())
				.ToList();

			return levels.Count >= KleptomancyRecords ? levels : [];
		}
	}

	/// <summary>
	///     The most levels passed on in a row without their target, broken ones left out. In a multiplayer hunt the
	///     lobby passes them on.
	/// </summary>
	public List<Level> LongestMissStreak
	{
		get
		{
			List<Level> longest = [];
			List<Level> current = [];

			foreach (Level level in _levels.Where(level => !level.LevelBroken))
			{
				current = (level.Skipped || level.Shared) && !level.TargetBeaten ? [.. current, level] : [];
				longest = current.Count > longest.Count ? current : longest;
			}

			return longest;
		}
	}

	/// <summary>Every surface the wheels touched in the run.</summary>
	public HashSet<string> SurfacesTouched => new(_levels.SelectMany(level => level.Surfaces));

	/// <summary>The levels finished without a wheel left.</summary>
	public List<Level> WheellessFinishes => _levels.Where(level => level.FinishedWithoutWheels).ToList();

	/// <summary>The levels a world record was beaten on without ever going faster than 20 km/h.</summary>
	public List<Level> RioluLevels => _levels.Where(level => level.RioluFinish).ToList();

	/// <summary>The levels finished twice in exactly the same time, the fastest so far.</summary>
	public List<Level> DejaVuLevels => _levels.Where(level => level.DejaVuFinish).ToList();

	/// <summary>Every checkpoint of every level the hunt drove.</summary>
	public int TotalCheckpoints => CountedCheckpoints().Sum(level => level.Checkpoints);

	public Level MostCheckpoints => CountedCheckpoints().OrderByDescending(level => level.Checkpoints).FirstOrDefault();

	/// <summary>The level with the fewest checkpoints, once there are two levels to tell apart.</summary>
	public Level FewestCheckpoints =>
		CountedCheckpoints().Count < 2 ? null : CountedCheckpoints().OrderBy(level => level.Checkpoints).First();

	/// <summary>The levels whose finish was crossed with a checkpoint missed.</summary>
	public List<Level> InvalidFinishes => _levels.Where(level => level.InvalidFinish).ToList();

	/// <summary>The levels a cat was met on, and the ones it was driven into.</summary>
	public List<Level> CatLevels => _levels.Where(level => level.CatMet).ToList();

	public List<Level> CatHitLevels => _levels.Where(level => level.CatHit).ToList();

	/// <summary>The levels finished without steering, braking or the arms up on the way.</summary>
	public List<Level> HandsFreeLevels => _levels.Where(level => level.HandsFreeFinish).ToList();

	public double TotalAirSeconds => _levels.Sum(level => level.AirSeconds);

	public double TotalDistanceMeters => _levels.Sum(level => level.DistanceMeters);

	/// <summary>The level with the longest time on exactly two wheels in one go, or null for none.</summary>
	public Level LongestTwoWheelLevel =>
		_levels.Where(level => level.LongestTwoWheelSeconds > 0d)
			.OrderByDescending(level => level.LongestTwoWheelSeconds)
			.FirstOrDefault();

	/// <summary>One level of each author the run played, the first one.</summary>
	public List<Level> LevelPerAuthor =>
		_levels.Where(level => !string.IsNullOrEmpty(level.Author))
			.GroupBy(level => level.Author)
			.Select(author => author.First())
			.ToList();

	/// <summary>The time driven on each surface over the whole run, the most first.</summary>
	public List<KeyValuePair<string, double>> SurfaceTotals =>
		_levels.SelectMany(level => level.SurfaceSeconds)
			.GroupBy(entry => entry.Key)
			.Select(group => new KeyValuePair<string, double>(group.Key, group.Sum(e => e.Value)))
			.OrderByDescending(entry => entry.Value)
			.ToList();

	/// <summary>The time spent on 0, 1, 2, 3 and 4 wheels over the whole run, by that number.</summary>
	public double[] WheelTotals =>
		Enumerable.Range(0, 5).Select(wheels => _levels.Sum(level => level.WheelSeconds[wheels])).ToArray();

	/// <summary>The levels the player made.</summary>
	public List<Level> OwnLevels => KnownLevels().Where(level => level.Board.MadeByYou).ToList();

	/// <summary>The level crashed on the most, or null for a run without a crash.</summary>
	public Level MostCrashedLevel => CrashedLevels.FirstOrDefault();

	/// <summary>The level with the longest time in the air in one go, or null for a run that never left the ground.</summary>
	public Level LongestAirLevel =>
		_levels.Where(level => level.LongestAirSeconds > 0d).OrderByDescending(level => level.LongestAirSeconds).FirstOrDefault();

	/// <summary>The targets taken by a thousandth of a second or less.</summary>
	public List<Level> PhotoFinishLevels =>
		BeatenLevels().Where(level => Math.Round(TargetMargin(level) * 1000d) <= PhotoFinishMs).ToList();

	/// <summary>The targets taken at least a fifth faster than the author time.</summary>
	public List<Level> CrushedLevels =>
		BeatenLevels()
			.Where(level => level.AuthorTime > 0d && level.PersonalBestTime <= level.AuthorTime * CrushedShare)
			.ToList();

	/// <summary>The level the zeepkist went fastest on, anywhere on it.</summary>
	public Level FastestLevel => _levels.OrderByDescending(level => level.TopSpeedKmh).FirstOrDefault();

	public double TotalArmsUpSeconds => _levels.Sum(level => level.ArmsUpSeconds);

	public double TotalSpinSeconds => _levels.Sum(level => level.SpinSeconds);

	/// <summary>The levels the arms were up on, the longest first.</summary>
	public List<Level> ArmsUpLevels =>
		_levels.Where(level => level.ArmsUpSeconds > 0d).OrderByDescending(level => level.ArmsUpSeconds).ToList();

	/// <summary>The levels the zeepkist spun on, the longest first.</summary>
	public List<Level> SpinLevels =>
		_levels.Where(level => level.SpinSeconds > 0d).OrderByDescending(level => level.SpinSeconds).ToList();

	/// <summary>The levels whose best run beat The Big 3, the player aside when they are one of them.</summary>
	public List<Level> BigThreeLevels =>
		KnownLevels()
			.Where(level => level.Board.BigThree.Count > 0)
			.Where(level => level.Board.BigThree.Values.All(time => level.BestBeats(time)))
			.ToList();

	/// <summary>
	///     The targets of a run that never skipped and never wrote a level off: every level taken but the one it
	///     ended on. None for a run that did either. A level ATH wrote off by itself does not spoil it.
	/// </summary>
	public List<Level> PuristLevels
	{
		get
		{
			if (_levels.Any(level => !level.AutoBroken && !level.TargetBeaten && (level.Skipped || level.LevelBroken)))
			{
				return [];
			}

			return BeatenLevels();
		}
	}

	/// <summary>The levels whose author time nobody had beaten, and the best run did.</summary>
	public List<Level> UnbeatenLevels =>
		KnownLevels()
			.Where(level => !level.Board.Uncharted && level.Board.WorldRecordTime > level.AuthorTime)
			.Where(level => level.BestBeats(level.AuthorTime))
			.ToList();

	/// <summary>The levels nobody had a record on, finished.</summary>
	public List<Level> UnchartedLevels =>
		KnownLevels().Where(level => level.Board.Uncharted && level.PersonalBestTime >= 0).ToList();

	/// <summary>Seconds the best run was under the hunt's target.</summary>
	public static double TargetMargin(Level level)
	{
		return level.TargetTime - level.PersonalBestTime;
	}

	/// <summary>The levels finished with at least <paramref name="checkpoints" /> checkpoints on them.</summary>
	public List<Level> FinishedWithCheckpoints(int checkpoints)
	{
		return _levels.Where(level => level.PersonalBestTime >= 0 && level.Checkpoints >= checkpoints).ToList();
	}

	/// <summary>The levels whose best run beat <paramref name="medal" />, the world record one too.</summary>
	public List<Level> LevelsBeating(HuntMedal medal)
	{
		return _levels.Where(level => !level.LevelBroken).Where(level => level.BestBeats(MedalTime(level, medal))).ToList();
	}

	/// <summary>The levels made before <paramref name="before" />, by the date their uid starts with.</summary>
	public List<Level> LevelsMadeBefore(DateTime before)
	{
		return _levels.Where(level => MadeOn(level) < before).ToList();
	}

	/// <summary>The levels whose best run beat a medal faster than <paramref name="goal" />, the world record aside.</summary>
	public List<Level> LevelsPast(HuntMedal goal)
	{
		List<HuntMedal> faster = RunSettings.Ladder.TakeWhile(medal => medal != goal)
			.Where(medal => medal != HuntMedal.WorldRecord)
			.ToList();

		return _levels.Where(level => !level.LevelBroken)
			.Where(level => faster.Any(medal => level.BestBeats(MedalTime(level, medal))))
			.ToList();
	}

	/// <summary>The levels a free skip was spent on with an author time of at least <paramref name="seconds" />.</summary>
	public List<Level> LongFreeSkips(double seconds)
	{
		return _levels.Where(level => level.FreeSkipped && level.AuthorTime >= seconds).ToList();
	}

	/// <summary>The levels taken on the first attempt and finished <paramref name="finishes" /> times or more after it.</summary>
	public List<Level> LovedLevels(int finishes)
	{
		return OneShotLevels.Where(level => level.LaterFinishes >= finishes).ToList();
	}

	/// <summary>
	///     The levels new to the player, finished on the very first attempt, with an author time of at least
	///     <paramref name="seconds" />.
	/// </summary>
	public List<Level> SightreadLevels(double seconds)
	{
		return KnownLevels()
			.Where(level => level.FirstAttemptFinish && level.Board.NewToYou && level.AuthorTime >= seconds)
			.ToList();
	}

	/// <summary>The levels skipped this soon after arriving, the broken ones aside.</summary>
	public List<Level> SkippedEarly(double seconds)
	{
		return _levels.Where(level => level.Skipped && !level.LevelBroken && !level.TargetBeaten)
			.Where(level => level.GetPlayDuration().TotalSeconds <= seconds)
			.ToList();
	}

	/// <summary>The targets taken on a level crashed on <paramref name="crashes" /> times or more.</summary>
	public List<Level> TakenAfterCrashes(int crashes)
	{
		return BeatenLevels().Where(level => level.Crashes >= crashes).ToList();
	}

	/// <summary>The targets taken with at most <paramref name="milliseconds" /> left on the clock, before it ran out.</summary>
	public List<Level> TakenInLastMilliseconds(int milliseconds)
	{
		return BeatenLevels().Where(level => level.ClockAtTargetMs >= 0 && level.ClockAtTargetMs <= milliseconds).ToList();
	}

	private static double FastestCheckpoint(Level level)
	{
		IReadOnlyList<double> speeds = level.ReferenceSplits.Speeds;

		return speeds.Count == 0 ? 0d : speeds.Max();
	}

	/// <summary>The day a level was made: its uid starts with it as ddMMyyyy. DateTime.MaxValue when it does not.</summary>
	private static DateTime MadeOn(Level level)
	{
		string uid = level.LevelUid ?? "";
		bool dated = DateTime.TryParseExact(
			uid.Length >= 8 ? uid.Substring(0, 8) : "",
			"ddMMyyyy",
			CultureInfo.InvariantCulture,
			DateTimeStyles.None,
			out DateTime made
		);

		return dated ? made : DateTime.MaxValue;
	}

	/// <summary>What <paramref name="medal" /> takes on the level, 0 where nobody knows.</summary>
	private static double MedalTime(Level level, HuntMedal medal)
	{
		return medal switch
		{
			HuntMedal.WorldRecord => level.Board?.WorldRecordTime ?? 0d,
			HuntMedal.Apex => level.Board?.ApexTime ?? 0d,
			HuntMedal.Expert => level.Board?.ExpertTime ?? 0d,
			HuntMedal.Author => level.AuthorTime,
			HuntMedal.Gold => level.GoldTime,
			_ => 0d,
		};
	}

	private List<Level> BeatenLevels()
	{
		return _levels.Where(level => level.TargetBeaten).ToList();
	}

	/// <summary>The levels whose checkpoints were counted while they were driven.</summary>
	private List<Level> CountedCheckpoints()
	{
		return _levels.Where(level => level.Checkpoints >= 0).ToList();
	}

	/// <summary>The levels GTR answered for, broken ones left out.</summary>
	private List<Level> KnownLevels()
	{
		return _levels.Where(level => level.Board != null && !level.LevelBroken).ToList();
	}

	/// <summary>The targets taken that had a time to beat. Any finish takes the others, so no gap says anything.</summary>
	private IEnumerable<Level> TimedWins()
	{
		return BeatenLevels().Where(level => level.TargetTime < TimeFormatter.NoLimit);
	}
}
