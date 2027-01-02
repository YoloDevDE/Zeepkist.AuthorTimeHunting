using System;
using System.Collections.Generic;
using System.Linq;
using AuthorTimeHunting.Gamemodes;
using AuthorTimeHunting.History;

namespace AuthorTimeHunting.Service;

/// <summary>
///     How many levels of all the runs on record earned each medal, from the world record down to bronze. A level
///     counts for its best medal and every one below it, the way a level with the author time has gold too.
/// </summary>
public class MedalTally
{
	/// <summary>The medals, best first.</summary>
	public static readonly HuntMedal[] Ladder =
	[
		HuntMedal.WorldRecord, HuntMedal.Apex, HuntMedal.Expert, HuntMedal.Author, HuntMedal.Gold, HuntMedal.Silver,
		HuntMedal.Bronze,
	];

	private readonly int[] _counts = new int[Ladder.Length];

	public MedalTally(IReadOnlyList<RunRecord> records)
	{
		Runs = records.Count;

		foreach (RunRecord record in records)
		{
			AddRun(record);
		}
	}

	public int Runs { get; }

	public int Of(HuntMedal medal)
	{
		return _counts[Array.IndexOf(Ladder, medal)];
	}

	private static HuntMedal? BestOf(RunRecord record, RunLevelRecord level)
	{
		if (level.Medal == null)
		{
			return Earned(record, level);
		}

		if (!Enum.TryParse(level.Medal, out HuntMedal stored))
		{
			return null;
		}

		return stored;
	}

	/// <summary>
	///     For a run saved before the medal was kept: the best of the hunt's own medal, the author time and gold
	///     that the personal best reached. Silver and bronze were not kept then.
	/// </summary>
	private static HuntMedal? Earned(RunRecord record, RunLevelRecord level)
	{
		(HuntMedal Medal, double Time)[] known =
		[
			(Goal(record), level.TargetTime), (HuntMedal.Author, level.AuthorTime), (HuntMedal.Gold, level.GoldTime),
		];

		return known.Where(step => Ladder.Contains(step.Medal) && Reached(level.PersonalBest, step.Time))
			.OrderBy(step => Array.IndexOf(Ladder, step.Medal))
			.Select(step => (HuntMedal?)step.Medal)
			.FirstOrDefault();
	}

	/// <summary>What the run hunted. A run saved before it was kept hunted the author time.</summary>
	private static HuntMedal Goal(RunRecord record)
	{
		if (!Enum.TryParse(record.Goal, out HuntMedal goal))
		{
			return HuntMedal.Author;
		}

		return goal;
	}

	private static bool Reached(double time, double medal)
	{
		return time > 0d && medal > 0d && Math.Round(time * 1000d) <= Math.Round(medal * 1000d);
	}

	private void Add(HuntMedal? best)
	{
		if (best == null)
		{
			return;
		}

		int rank = Array.IndexOf(Ladder, best.Value);

		if (rank < 0)
		{
			return;
		}

		for (int i = rank; i < _counts.Length; i++)
		{
			_counts[i]++;
		}
	}

	private void AddRun(RunRecord record)
	{
		foreach (RunLevelRecord level in record.Levels ?? [])
		{
			Add(BestOf(record, level));
		}
	}
}
