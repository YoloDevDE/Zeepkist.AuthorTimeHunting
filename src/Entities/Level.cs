using System;
using System.Collections.Generic;
using System.Linq;
using AuthorTimeHunting.Gamemodes;
using AuthorTimeHunting.RunBar;
using ZeepkistNetworking;
using Logger = AuthorTimeHunting.Util.Logger;

namespace AuthorTimeHunting.Entities;

public class Level
{
	/// <summary>The word for a level nothing came of, as the history stores it.</summary>
	public const string UnknownStatus = "Unknown";

	/// <summary>A finish this slow at most, yet a world record, on a level this long at least, is a Riolu.</summary>
	public const double RioluTopKmh = 20d;

	/// <summary>This close to a cat counts as having met it.</summary>
	public const double CatMeters = 10d;

	/// <summary>
	///     A deja vu needs a level this long, and both finishes driven by hand: this share of the time with any input, and
	///     this many steers a second, so a held button is not enough. 95% of the bests on GTR's normal levels have both.
	/// </summary>
	public const double DejaVuSeconds = 20d;

	public const double DejaVuInputShare = 0.25d;

	public const double DejaVuSteersPerSecond = 0.4d;

	private const float _rioluMinSeconds = 10f;

	private readonly List<LevelAttempt> _attempts = [];

	private readonly HashSet<string> _surfaces = [];

	/// <summary>How long the zeepkist has been in the air in this go, 0 while a wheel is down.</summary>
	private double _airborneFor;

	/// <summary>Which way the player steers right now, 0 for neither.</summary>
	private int _steering;

	/// <summary>How long the zeepkist has been on exactly two wheels in this go.</summary>
	private double _twoWheelsFor;

	public Level(LevelScriptableObject level)
		: this(level, level.TimeAuthor, level.TimeGold, level.TimeAuthor, level.WorkshopID, true)
	{
	}

	/// <summary><paramref name="workshopId" /> separately, because a level loaded in a lobby can come without one.</summary>
	public Level(LevelScriptableObject level, double targetTime, double skipTime, double bonusTime, ulong workshopId,
		bool tiesCount)
	{
		TiesCount = tiesCount;
		LevelUid = level.UID;
		WorkshopId = workshopId;
		Name = level.Name;
		Author = level.Author;
		AuthorTime = level.TimeAuthor;
		GoldTime = level.TimeGold;
		SilverTime = level.TimeSilver;
		BronzeTime = level.TimeBronze;
		TargetTime = targetTime;
		SkipTime = skipTime;
		BonusTime = bonusTime;
	}

	/// <summary>A level picked back up by a resume: its counts and the time it has taken carry on from the snapshot.</summary>
	public Level(LevelSnapshot saved, bool tiesCount)
	{
		TiesCount = tiesCount;
		LevelUid = saved.Uid;
		WorkshopId = saved.WorkshopId;
		Name = saved.Name;
		Author = saved.Author;
		AuthorTime = saved.AuthorTime;
		GoldTime = saved.GoldTime;
		SilverTime = saved.SilverTime;
		BronzeTime = saved.BronzeTime;
		TargetTime = saved.TargetTime;
		SkipTime = saved.SkipTime;
		Goal = saved.Goal;
		BonusTime = saved.BonusTime > 0d ? saved.BonusTime : saved.TargetTime;
		Attempt = saved.Attempts;
		LaterFinishes = saved.LaterFinishes;
		Crashes = saved.Crashes;
		WheelsLost = saved.WheelsLost;
		TopSpeedKmh = saved.TopSpeedKmh;
		ArmsUpSeconds = saved.ArmsUpSeconds;
		SpinSeconds = saved.SpinSeconds;
		LongestAirSeconds = saved.LongestAirSeconds;
		ClockAtTargetMs = saved.ClockAtTargetMs;
		FinishedWithoutWheels = saved.FinishedWithoutWheels;
		RioluFinish = saved.RioluFinish;
		HandsFreeFinish = saved.HandsFreeFinish;
		FirstAttemptFinish = saved.FirstAttemptFinish;
		Checkpoints = saved.Checkpoints;
		InvalidFinish = saved.InvalidFinish;
		CatMet = saved.CatMet;
		CatHit = saved.CatHit;
		AirSeconds = saved.AirSeconds;
		LongestTwoWheelSeconds = saved.LongestTwoWheelSeconds;
		DistanceMeters = saved.DistanceMeters;
		SurfaceSeconds = saved.SurfaceSeconds ?? new Dictionary<string, double>();
		WheelSeconds = saved.WheelSeconds ?? new double[5];
		_surfaces.UnionWith(saved.Surfaces ?? []);
		Skipped = saved.Skipped;
		FreeSkipped = saved.FreeSkipped;
		LevelBroken = saved.Broken;
		AutoBroken = saved.AutoBroken;
		BrokenReason = saved.BrokenReason;
		IsStopped = saved.Stopped;
		PersonalBestTime = saved.PersonalBest;
		FastestFinish = saved.PersonalBest;
		FastestFinishByHand = saved.FastestFinishByHand;
		DejaVuFinish = saved.DejaVuFinish;
		Carried = TimeSpan.FromMilliseconds(saved.PlayedMs);
		TimeBonusMs = saved.TimeBonusMs;
		PenaltyTime = saved.PenaltyTime;
		PenaltyMs = saved.PenaltyMs;
		Board = saved.Board;
		_attempts.AddRange(saved.AttemptLog ?? []);
		TakenByTeam = saved.TakenByTeam;
		TakenByAll = saved.TakenByAll;
		LobbySize = saved.LobbySize;
		MedalPlace = saved.MedalPlace;
		Shared = saved.Shared;

		if (!Shared)
		{
			return;
		}

		EndTime = DateTime.Now;
		StartTime = EndTime - Carried;
	}

	/// <summary>The lobby is still on the level, so its time runs on.</summary>
	public void ReopenShared()
	{
		EndTime = default;
	}

	public string LevelUid { get; }

	public ulong WorkshopId { get; }

	public string Name { get; }
	public string Author { get; }
	public double AuthorTime { get; }
	public double GoldTime { get; }
	public double SilverTime { get; }
	public double BronzeTime { get; }

	/// <summary>What the hunt is after on this level: the author time, or the world record, apex or expert time.</summary>
	public double TargetTime { get; }

	/// <summary>The medal the target time belongs to.</summary>
	public HuntMedal Goal { get; set; } = HuntMedal.Author;

	/// <summary>The medal one below the target: gold in an author hunt. It is what earns a free skip.</summary>
	public double SkipTime { get; }

	/// <summary>What earns the time gain on this level. 0 when the level pool does not know that medal here.</summary>
	public double BonusTime { get; }

	/// <summary>Whether a time equal to a medal takes it, or only a faster one.</summary>
	public bool TiesCount { get; }

	/// <summary>Whether the best run so far earns the time gain.</summary>
	public bool HasBonus => BonusTime > 0d && PersonalBestTime >= 0 && Reaches(PersonalBestTime, BonusTime);

	public int Attempt { get; set; }

	/// <summary>Every attempt at the target, the first one first.</summary>
	public IReadOnlyList<LevelAttempt> Attempts => _attempts;

	/// <summary>How often it was finished again after its target was taken.</summary>
	public int LaterFinishes { get; private set; }

	public int Crashes { get; private set; }

	public int WheelsLost { get; private set; }

	/// <summary>The fastest this attempt went so far, and whether the player steered, braked or raised the arms in it.</summary>
	public double AttemptTopSpeedKmh { get; private set; }

	public bool AttemptTouched { get; private set; }

	/// <summary>How long the player steered, braked or had the arms up in this attempt, air control too.</summary>
	public double AttemptHandsOnSeconds { get; private set; }

	/// <summary>How often the player began to steer left or right in this attempt.</summary>
	public int AttemptSteers { get; private set; }

	/// <summary>The fastest finish so far, the ones after the target was taken too. Negative without one.</summary>
	public float FastestFinish { get; private set; } = -1f;

	/// <summary>Whether the fastest finish was long enough and had enough input for a deja vu.</summary>
	public bool FastestFinishByHand { get; private set; }

	/// <summary>How many milliseconds the last finish was off the fastest before it, or null until there were two.</summary>
	public long? LastFinishGapMs { get; private set; }

	/// <summary>A finish on this level hit the fastest one before it to the thousandth.</summary>
	public bool DejaVuFinish { get; private set; }

	/// <summary>The fastest the zeepkist went on this level, anywhere on it.</summary>
	public double TopSpeedKmh { get; private set; }

	/// <summary>How long the arms were up on this level, and how long the zeepkist spun.</summary>
	public double ArmsUpSeconds { get; private set; }

	public double SpinSeconds { get; private set; }

	/// <summary>The longest the zeepkist stayed in the air in one go on this level.</summary>
	public double LongestAirSeconds { get; private set; }

	/// <summary>A finish on this level crossed the line without a single wheel left.</summary>
	public bool FinishedWithoutWheels { get; private set; }

	/// <summary>A finish on this level beat the world record without ever going faster than 20 km/h.</summary>
	public bool RioluFinish { get; private set; }

	/// <summary>A finish on this level came from an attempt that never steered, braked or put the arms up.</summary>
	public bool HandsFreeFinish { get; private set; }

	/// <summary>The very first attempt on this level finished it, and not hands-free.</summary>
	public bool FirstAttemptFinish { get; private set; }

	/// <summary>The finish was crossed on this level with a checkpoint missed, on a level that has any.</summary>
	public bool InvalidFinish { get; private set; }

	/// <summary>The zeepkist came close to a cat on this level, and drove into one.</summary>
	public bool CatMet { get; private set; }

	public bool CatHit { get; private set; }

	/// <summary>How many checkpoints the level has, the finish not counted; -1 until it was driven.</summary>
	public int Checkpoints { get; private set; } = -1;

	/// <summary>All the time the zeepkist spent in the air on this level, and the longest on exactly two wheels.</summary>
	public double AirSeconds { get; private set; }

	public double LongestTwoWheelSeconds { get; private set; }

	public double DistanceMeters { get; private set; }

	/// <summary>The time driven on each surface; a frame on two surfaces counts half for each.</summary>
	public Dictionary<string, double> SurfaceSeconds { get; } = new();

	/// <summary>The time spent on 0, 1, 2, 3 and 4 wheels, by that number.</summary>
	public double[] WheelSeconds { get; } = new double[5];

	/// <summary>Every surface the wheels touched on this level.</summary>
	public IReadOnlyCollection<string> Surfaces => _surfaces;

	/// <summary>What the clock had left when the target was taken: -1 without a clock, in overtime, or not taken.</summary>
	public int ClockAtTargetMs { get; set; } = -1;

	public bool Skipped { get; set; }
	public bool FreeSkipped { get; set; }
	public bool LevelBroken { get; private set; }

	/// <summary>A broken level ATH wrote off by itself, not the player.</summary>
	public bool AutoBroken { get; private set; }

	/// <summary>Why the level counts as broken, or null when it does not, or for a hunt saved before it was kept.</summary>
	public string BrokenReason { get; private set; }

	/// <summary>In a Community Medal Hunt, someone in the lobby took the target: it counts as taken for the player too.</summary>
	public bool TakenByTeam { get; set; }

	/// <summary>What leaving the level cost the lobby in a multiplayer hunt: Free, Failed for the penalty, else Unknown.</summary>
	public LevelStatus LobbySkip { get; set; } = LevelStatus.Unknown;

	/// <summary>
	///     The skip the level was left by, or null while it is played. The Hunt Bar keeps showing it until the next level is
	///     there: the free skip it took is already gone from the hunt.
	/// </summary>
	public SkipKind? LeftBy { get; set; }

	/// <summary>The most players in the lobby while the level was raced; 0 outside a multiplayer hunt.</summary>
	public int LobbySize { get; set; }

	/// <summary>The player's place among who took the level in a multiplayer hunt, 1 for the first; 0 without the medal.</summary>
	public int MedalPlace { get; set; }

	/// <summary>Everyone in the lobby had the level's medal at once.</summary>
	public bool TakenByAll { get; set; }

	/// <summary>What taking the target on this level put back on the run's clock.</summary>
	public int TimeBonusMs { get; set; }

	/// <summary>The time of the medal the rules price a skip of this level by, in seconds.</summary>
	public double PenaltyTime { get; set; }

	/// <summary>What the penalty skip took off the clock, -1 until the level was skipped.</summary>
	public int PenaltyMs { get; set; } = -1;

	/// <summary>What GTR knew of the level on arrival. Null until it answered, or when it does not know the level.</summary>
	public LevelBoard Board { get; set; }

	/// <summary>Whether the level can be finished without steering: the player did it in this hunt, or somebody on GTR.</summary>
	public bool DrivesItself => HandsFreeFinish || Board?.DrivesItself == true;

	public LevelStatus Status
	{
		get
		{
			if (LevelBroken)
			{
				return LevelStatus.Broken;
			}

			if (TakenByTeam)
			{
				return LevelStatus.Target;
			}

			LevelStatus medal = PersonalBestTime >= 0 ? MedalFor(PersonalBestTime) : LevelStatus.Unknown;

			if (medal != LevelStatus.Unknown)
			{
				return medal;
			}

			if (FreeSkipped)
			{
				return LevelStatus.Free;
			}

			if (Skipped)
			{
				return LevelStatus.Failed;
			}

			return LobbySkip;
		}
	}

	/// <summary>A gold time faster than the author time, like a gold of 0: no time can earn the medals in order.</summary>
	public bool HasImpossibleMedals => GoldTime < AuthorTime;

	/// <summary>No time to hunt for: an old level saved before its medal times were kept, say.</summary>
	public bool HasNoTarget => TargetTime <= 0d;

	public bool TargetAcquired => Status == LevelStatus.Target;

	/// <summary>Whether the player's own run took the target, not only the team.</summary>
	public bool TargetBeaten => TargetAcquired && BestReaches(TargetTime);

	public bool SecondAcquired => Status is LevelStatus.Second or LevelStatus.Target;
	public bool PenaltySkipped => Status == LevelStatus.Failed && Skipped;

	public float PersonalBestTime
	{
		get;
		set
		{
			if (value >= 0 && (field <= 0 || value < field))
			{
				field = value;
			}
		}
	} = -1f;

	/// <summary>The player's best time here before the hunt, from the game's replays, or below 0 without one.</summary>
	public float BestBeforeHunt { get; set; } = -1f;

	/// <summary>The player's best time here, in the hunt or before it, or below 0 without one.</summary>
	public float BestEver
	{
		get
		{
			if (BestBeforeHunt < 0f || PersonalBestTime < 0f)
			{
				return Math.Max(BestBeforeHunt, PersonalBestTime);
			}

			return Math.Min(BestBeforeHunt, PersonalBestTime);
		}
	}

	/// <summary>
	///     What an attempt is measured against: the checkpoints of the fastest finished run, or, until there is one,
	///     the best each checkpoint has been driven by any attempt at all.
	/// </summary>
	public SplitSet ReferenceSplits => HasFinishedReference ? PersonalBestSplits : BestSplits;

	/// <summary>Whether <see cref="ReferenceSplits" /> comes from a finished run.</summary>
	public bool HasFinishedReference => PersonalBestSplits.Count > 0;

	/// <summary>
	///     The best each checkpoint has been driven, finished or not. Kept per checkpoint so it survives every
	///     respawn; <see cref="SplitSet.Best" /> says what "better" means.
	/// </summary>
	private SplitSet BestSplits { get; set; } = SplitSet.Empty;

	/// <summary>The checkpoints of the fastest finished run, empty until a run is finished.</summary>
	private SplitSet PersonalBestSplits { get; set; } = SplitSet.Empty;

	/// <summary>
	///     What the attempt being driven has done so far. It is not part of the reference yet - it
	///     is the thing being compared to it, and a checkpoint that was its own best would show
	///     every split dead even.
	/// </summary>
	private SplitSet AttemptSplits { get; set; } = SplitSet.Empty;

	/// <summary>The attempt being driven, or null before the first one and after its finish.</summary>
	private LevelAttempt Driven => _attempts.Count > 0 && _attempts.Last().Time < 0f ? _attempts.Last() : null;

	/// <summary>The time spent on a level that was penalty skipped in the end. Every other level was worth its time.</summary>
	public TimeSpan TimeWasted => PenaltySkipped ? GetPlayDuration() : TimeSpan.Zero;

	public string StatusString
	{
		get
		{
			return Status switch
			{
				LevelStatus.Target => "Completed",
				LevelStatus.Second => Skipped ? "Gold-Skipped" : "Incomplete",
				LevelStatus.Free => "Free-Skipped",
				LevelStatus.Broken => AutoBroken ? "Autobroken" : "Broken",
				LevelStatus.Failed => "Failed",
				_ => UnknownStatus
			};
		}
	}

	public DateTime StartTime { get; set; }

	public DateTime EndTime
	{
		get => field == default ? DateTime.Now : field;
		set;
	}

	/// <summary>The level is done with: it is still drivable after an author time, but nothing counts any more.</summary>
	public bool IsStopped { get; private set; }

	private List<DateTime> TimeStamps { get; } = [];

	/// <summary>Time handed back after it was on the clock, such as the moments spent in the pause menu before a skip.</summary>
	private TimeSpan Refunded { get; set; }

	/// <summary>The time the level had taken before the run was left and resumed.</summary>
	private TimeSpan Carried { get; }

	public bool IsTiming => TimeStamps.Count % 2 == 1;

	/// <summary>
	///     A level of a hunt the whole lobby plays: its time is how long the lobby was on it, finishes and respawns
	///     included, not only the time spent driving.
	/// </summary>
	public bool Shared { get; set; }

	/// <summary>The medal a run of <paramref name="time" /> earns on this level.</summary>
	public LevelStatus MedalFor(double time)
	{
		if (Reaches(time, TargetTime))
		{
			return LevelStatus.Target;
		}

		return Reaches(time, SkipTime) ? LevelStatus.Second : LevelStatus.Unknown;
	}

	/// <summary>
	///     The best medal the best run so far earned on this level, the world record counted as one, or null for
	///     none. A medal GTR has no time for, while it is down, is not earned.
	/// </summary>
	public HuntMedal? BestMedal()
	{
		return PersonalBestTime < 0 ? null : FastestMedal(PersonalBestTime);
	}

	/// <summary>The best medal a run of <paramref name="time" /> earns out of all the level has, or null for none.</summary>
	public HuntMedal? FastestMedal(double time)
	{
		(HuntMedal Medal, double Time)[] ladder =
		[
			(HuntMedal.WorldRecord, Board?.WorldRecordTime ?? 0d), (HuntMedal.Apex, Board?.ApexTime ?? 0d),
			(HuntMedal.Expert, Board?.ExpertTime ?? 0d), (HuntMedal.Author, AuthorTime), (HuntMedal.Gold, GoldTime),
			(HuntMedal.Silver, SilverTime), (HuntMedal.Bronze, BronzeTime)
		];

		return ladder.Where(step => step.Time > 0d && Reaches(time, step.Time))
			.Select(step => (HuntMedal?)step.Medal).FirstOrDefault();
	}

	/// <summary>Whether the best run so far earns a medal of <paramref name="time" />, ties as the hunt counts them.</summary>
	public bool BestReaches(double time)
	{
		return PersonalBestTime >= 0 && Reaches(PersonalBestTime, time);
	}

	/// <summary>Whether the best run so far is faster than <paramref name="time" />, a time the hunt is not after.</summary>
	public bool BestBeats(double time)
	{
		return PersonalBestTime >= 0 && time > 0d && Milliseconds(PersonalBestTime) < Milliseconds(time);
	}

	public void PauseTiming()
	{
		if (TimeStamps.Count % 2 == 0)
		{
			return;
		}

		TimeStamps.Add(DateTime.Now);
	}

	public void ResumeTiming()
	{
		if (TimeStamps.Count % 2 == 1)
		{
			return;
		}

		TimeStamps.Add(DateTime.Now);
	}

	/// <summary>A finish on the level after its target was taken: the player grinds it.</summary>
	public void NoteLaterFinish()
	{
		LaterFinishes++;
	}

	/// <summary>
	///     A finished attempt. Whether it is the new best is what <see cref="PersonalBestTime" />
	///     answers by either taking the time or leaving it; a new best also becomes the split reference.
	/// </summary>
	public void RecordRun(float time)
	{
		float previous = PersonalBestTime;

		NoteTime(time);

		PersonalBestTime = time;

		if (PersonalBestTime == previous)
		{
			return;
		}

		PersonalBestSplits = AttemptSplits;
	}

	/// <summary>
	///     Where the attempt being driven has got to, as the game last reported it. The game empties its list on a
	///     respawn, sometimes before the round start reaches the hunt, so a shorter list seals the old attempt first.
	/// </summary>
	public void TrackSplits(SplitSet splits)
	{
		if (splits.Count < AttemptSplits.Count)
		{
			SealAttempt();
		}

		AttemptSplits = splits;

		if (Driven == null)
		{
			return;
		}

		Driven.Checkpoints = Math.Max(Driven.Checkpoints, splits.Count);
	}

	/// <summary>The next attempt at the target begins.</summary>
	public void CountAttempt()
	{
		Attempt++;
		_attempts.Add(new LevelAttempt { Number = Attempt });
	}

	/// <summary>Takes over the attempts of the same level, which was set up anew.</summary>
	public void CarryAttempts(IReadOnlyList<LevelAttempt> attempts)
	{
		_attempts.Clear();
		_attempts.AddRange(attempts);
		Attempt = attempts.Count == 0 ? 0 : attempts.Last().Number;
	}

	/// <summary>
	///     The attempt is over, however it ended: what it drove becomes part of what the next one
	///     is measured against. A run the player reset out of has still been past three checkpoints,
	///     and those three are the only reference there is until somebody finishes.
	/// </summary>
	public void SealAttempt()
	{
		AttemptTopSpeedKmh = 0d;
		AttemptTouched = false;
		AttemptHandsOnSeconds = 0d;
		AttemptSteers = 0;
		_steering = 0;
		BestSplits = BestSplits.Best(AttemptSplits);
		AttemptSplits = SplitSet.Empty;
	}

	public void RegisterCrash()
	{
		if (IsStopped)
		{
			return;
		}

		Crashes++;

		if (Driven == null)
		{
			return;
		}

		Driven.Crashed = true;
	}

	/// <summary>Driving into a cat is meeting it too, however fast it went by.</summary>
	public void RegisterCatHit()
	{
		if (IsStopped || CatHit)
		{
			return;
		}

		CatMet = true;
		CatHit = true;
		Logger.LogInfo($"Level: Drove into a cat on '{Name}'.");
	}

	/// <summary>
	///     One frame of driving, <paramref name="seconds" /> long. Nothing while there is no zeepkist to read. On a level
	///     that is over only the hands on the controls still count.
	/// </summary>
	public void TrackDriving(DrivingSample sample, float seconds)
	{
		if (sample == null)
		{
			return;
		}

		AttemptHandsOnSeconds += sample.Touched ? seconds : 0d;
		TrackSteering(sample.SteerDirection);
		NoteSeconds(seconds);

		if (IsStopped)
		{
			return;
		}

		TopSpeedKmh = Math.Max(TopSpeedKmh, sample.SpeedKmh);
		ArmsUpSeconds += sample.ArmsUp ? seconds : 0d;
		SpinSeconds += sample.Spinning ? seconds : 0d;
		_airborneFor = sample.Airborne ? _airborneFor + seconds : 0d;
		LongestAirSeconds = Math.Max(LongestAirSeconds, _airborneFor);
		_twoWheelsFor = sample.GroundedWheels == 2 ? _twoWheelsFor + seconds : 0d;
		LongestTwoWheelSeconds = Math.Max(LongestTwoWheelSeconds, _twoWheelsFor);
		AttemptTopSpeedKmh = Math.Max(AttemptTopSpeedKmh, sample.SpeedKmh);
		AttemptTouched |= sample.Touched;
		AirSeconds += sample.Airborne ? seconds : 0d;
		DistanceMeters += sample.SpeedKmh / 3.6d * seconds;
		WheelSeconds[Math.Min(Math.Max(sample.GroundedWheels, 0), 4)] += seconds;
		_surfaces.UnionWith(sample.Surfaces);
		TrackSurfaces(sample.Surfaces, seconds);
		TrackCat(sample.CatMeters);
	}

	/// <summary>
	///     A finish with every checkpoint, before its time is recorded: how many wheels were left, whether it was a
	///     Riolu, hands-free, or on the first attempt.
	/// </summary>
	public void NoteFinish(float time, int wheelsLeft)
	{
		HandsFreeFinish |= !AttemptTouched;
		FirstAttemptFinish |= Attempt == 1 && PersonalBestTime < 0 && AttemptTouched;
		FinishedWithoutWheels |= wheelsLeft == 0;
		RioluFinish |= Board != null && Board.WorldRecordTime > 0f && time < Board.WorldRecordTime &&
		               time > _rioluMinSeconds && AttemptTopSpeedKmh <= RioluTopKmh;
		CompareToFastest(time);
	}

	/// <summary>
	///     Holds a finish with every checkpoint against the fastest one so far. The same time to the thousandth is a deja
	///     vu if both were driven by hand, on a level that does not drive itself.
	/// </summary>
	public void CompareToFastest(float time)
	{
		bool byHand = IsByHand(time);

		Logger.LogDebug($"Level: Finish with input for {AttemptHandsOnSeconds:F1} s of {time:F1} s and {AttemptSteers} steers.");

		if (FastestFinish < 0f)
		{
			FastestFinish = time;
			FastestFinishByHand = byHand;
			return;
		}

		LastFinishGapMs = Milliseconds(time) - Milliseconds(FastestFinish);
		DejaVuFinish |= LastFinishGapMs == 0 && byHand && FastestFinishByHand && !DrivesItself;
		Logger.LogDebug($"Level: The finish was {LastFinishGapMs} ms off the fastest so far.");

		if (time >= FastestFinish)
		{
			return;
		}

		FastestFinish = time;
		FastestFinishByHand = byHand;
	}

	private void NoteTime(float time)
	{
		if (Driven == null)
		{
			return;
		}

		Driven.Time = time;
	}

	private void NoteSeconds(float seconds)
	{
		if (Driven == null)
		{
			return;
		}

		Driven.Seconds += seconds;
	}

	/// <summary>The finish crossed with a checkpoint missed. A level without checkpoints cannot miss one.</summary>
	public void NoteInvalidFinish(int checkpoints)
	{
		InvalidFinish |= checkpoints > 0;
	}

	/// <summary>The level's checkpoints as the game counts them while it is driven.</summary>
	public void NoteCheckpoints(int count)
	{
		Checkpoints = Math.Max(Checkpoints, count);
	}

	public void RegisterWheelLost()
	{
		if (IsStopped)
		{
			return;
		}

		WheelsLost++;
	}

	/// <summary>
	///     A fresh level has no attempts on it. They are counted when the zeepkists are actually
	///     released, so that during a countdown the attempt about to start is always
	///     <c>Attempt + 1</c>.
	/// </summary>
	public void Start()
	{
		StartTime = DateTime.Now;
		TimeStamps.Clear();
		_attempts.Clear();
		Attempt = 0;
		IsStopped = false;
	}

	public void Stop()
	{
		EndTime = DateTime.Now;
		IsStopped = true;

		if (TimeStamps.Count % 2 == 1)
		{
			TimeStamps.Add(EndTime);
		}
	}

	public TimeSpan GetPlayDuration()
	{
		if (Shared)
		{
			return EndTime - StartTime;
		}

		TimeSpan played = Carried + TimedDuration() - Refunded;

		return played > TimeSpan.Zero ? played : TimeSpan.Zero;
	}

	public void Refund(TimeSpan time)
	{
		Refunded += time;
	}

	/// <summary>Someone wrote the level off, with the <paramref name="reason" /> its stamp gives.</summary>
	public void MarkBroken(string reason)
	{
		LevelBroken = true;
		BrokenReason = reason;
	}

	/// <summary>ATH writes the level off by itself, with the <paramref name="reason" /> its stamp gives.</summary>
	public void WriteOff(string reason)
	{
		MarkBroken(reason);
		AutoBroken = true;
	}

	public OnlineZeeplevel ToOnlineZeepLevel()
	{
		return new OnlineZeeplevel { UID = LevelUid, WorkshopID = WorkshopId, Name = Name, Author = Author };
	}

	public override bool Equals(object obj)
	{
		Level other = obj as Level;

		if (other == null)
		{
			return false;
		}

		return LevelUid == other.LevelUid;
	}

	public override int GetHashCode()
	{
		return LevelUid.GetHashCode();
	}

	/// <summary>
	///     Times are compared in the milliseconds the clock shows, rounded the way <see cref="TimeSpan.FromSeconds" />
	///     rounds them: a run that ties the medal on screen earns it, unless ties do not count.
	/// </summary>
	private bool Reaches(double time, double medal)
	{
		long run = Milliseconds(time);
		long needed = Milliseconds(medal);

		return TiesCount ? run <= needed : run < needed;
	}

	/// <summary>Whether this attempt, finished in <paramref name="time" />, is long enough and had enough input for a deja vu.</summary>
	private bool IsByHand(float time)
	{
		return AuthorTime >= DejaVuSeconds && time >= DejaVuSeconds && AttemptSteers >= time * DejaVuSteersPerSecond
		       && AttemptHandsOnSeconds >= time * DejaVuInputShare;
	}

	private void TrackSteering(int direction)
	{
		if (direction == _steering)
		{
			return;
		}

		_steering = direction;
		AttemptSteers += Math.Abs(direction);
	}

	private static long Milliseconds(double seconds)
	{
		return (long)Math.Round(seconds * 1000d, MidpointRounding.AwayFromZero);
	}

	private TimeSpan TimedDuration()
	{
		if (TimeStamps == null || TimeStamps.Count == 0)
		{
			return TimeSpan.Zero;
		}

		DateTime now = DateTime.Now;
		TimeSpan result = TimeSpan.Zero;

		if (TimeStamps.Count == 1)
		{
			TimeSpan duration = now - TimeStamps[0];
			return duration > TimeSpan.Zero ? duration : TimeSpan.Zero;
		}

		for (int i = 0; i < TimeStamps.Count - 1; i++)
		{
			if (i % 2 == 1)
			{
				continue;
			}

			DateTime startTime = TimeStamps[i];
			DateTime endTime = i + 1 < TimeStamps.Count ? TimeStamps[i + 1] : now;

			TimeSpan sessionDuration = endTime - startTime;

			if (sessionDuration <= TimeSpan.Zero)
			{
				continue;
			}

			result += sessionDuration;
		}

		if (TimeStamps.Count % 2 == 1)
		{
			result += now - TimeStamps[^1];
		}

		return result;
	}

	private void TrackCat(double meters)
	{
		if (CatMet || meters > CatMeters)
		{
			return;
		}

		CatMet = true;
		Logger.LogInfo($"Level: Met a cat on '{Name}'.");
	}

	private void TrackSurfaces(IReadOnlyList<string> surfaces, float seconds)
	{
		foreach (string surface in surfaces)
		{
			SurfaceSeconds.TryGetValue(surface, out double driven);
			SurfaceSeconds[surface] = driven + seconds / surfaces.Count;
		}
	}
}
