using System;
using System.Collections.Generic;
using ZeepkistNetworking;

namespace AuthorTimeHunting.Entities;

public class Level
{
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
		TargetTime = saved.TargetTime;
		SkipTime = saved.SkipTime;
		BonusTime = saved.BonusTime > 0d ? saved.BonusTime : saved.TargetTime;
		Attempt = saved.Attempts;
		Crashes = saved.Crashes;
		WheelsLost = saved.WheelsLost;
		Skipped = saved.Skipped;
		FreeSkipped = saved.FreeSkipped;
		LevelBroken = saved.Broken;
		IsStopped = saved.Stopped;
		PersonalBestTime = saved.PersonalBest;
		Carried = TimeSpan.FromMilliseconds(saved.PlayedMs);
		TimeBonusMs = saved.TimeBonusMs;
	}

	public string LevelUid { get; }

	public ulong WorkshopId { get; }

	public string Name { get; }
	public string Author { get; }
	public double AuthorTime { get; }
	public double GoldTime { get; }

	/// <summary>What the hunt is after on this level: the author time, or the world record, apex or expert time.</summary>
	public double TargetTime { get; }

	/// <summary>The medal one below the target: gold in an author hunt. It is what earns a free skip.</summary>
	public double SkipTime { get; }

	/// <summary>What earns the time gain on this level. 0 when the level pool does not know that medal here.</summary>
	public double BonusTime { get; }

	/// <summary>Whether a time equal to a medal takes it, or only a faster one.</summary>
	public bool TiesCount { get; }

	/// <summary>Whether the best run so far earns the time gain.</summary>
	public bool HasBonus => BonusTime > 0d && PersonalBestTime >= 0 && Reaches(PersonalBestTime, BonusTime);

	public int Attempt { get; set; }

	public int Crashes { get; private set; }

	public int WheelsLost { get; private set; }

	public bool Skipped { get; set; }
	public bool FreeSkipped { get; set; }
	public bool LevelBroken { get; set; }

	/// <summary>In a Community Medal Hunt, someone in the lobby took the target: it counts as taken for the player too.</summary>
	public bool TakenByTeam { get; set; }

	/// <summary>What taking the target on this level put back on the run's clock.</summary>
	public int TimeBonusMs { get; set; }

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

			return LevelStatus.Unknown;
		}
	}

	/// <summary>A gold time faster than the author time, like a gold of 0: no time can earn the medals in order.</summary>
	public bool HasImpossibleMedals => GoldTime < AuthorTime;

	public bool TargetAcquired => Status == LevelStatus.Target;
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

	public TimeSpan TimeWasted
	{
		get
		{
			if (LevelBroken)
			{
				return TimeSpan.Zero;
			}

			if (TargetAcquired)
			{
				return GetPlayDuration() - TimeSpan.FromSeconds(PersonalBestTime);
			}

			return GetPlayDuration();
		}
	}

	public string StatusString
	{
		get
		{
			return Status switch
			{
				LevelStatus.Target => "Completed",
				LevelStatus.Second => "Gold-Skipped",
				LevelStatus.Free => "Free-Skipped",
				LevelStatus.Broken => "Broken",
				LevelStatus.Failed => "Failed",
				_ => "Unknown"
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

	/// <summary>
	///     A finished attempt. Whether it is the new best is what <see cref="PersonalBestTime" />
	///     answers by either taking the time or leaving it; a new best also becomes the split reference.
	/// </summary>
	public void RecordRun(float time)
	{
		float previous = PersonalBestTime;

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
	}

	/// <summary>
	///     The attempt is over, however it ended: what it drove becomes part of what the next one
	///     is measured against. A run the player reset out of has still been past three checkpoints,
	///     and those three are the only reference there is until somebody finishes.
	/// </summary>
	public void SealAttempt()
	{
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
}
