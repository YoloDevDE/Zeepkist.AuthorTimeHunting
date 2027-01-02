using System.Collections.Generic;
using System.Linq;
using AuthorTimeHunting.Entities;
using AuthorTimeHunting.Gamemodes;
using AuthorTimeHunting.RunBar;
using UnityEngine;

namespace AuthorTimeHunting.LevelCard;

/// <summary>The medals a level has a time for, as the Level Card's Medals button picks them, fastest first.</summary>
public static class MedalLadder
{
	/// <summary>A medal is beaten when your best run is as fast as its time.</summary>
	public static bool Beaten(Level level, double time)
	{
		return level != null && level.BestReaches(time);
	}

	/// <summary>The medals the mode lists, out of all the level has.</summary>
	public static List<(HuntMedal Medal, double Time)> Listed(Level level, RunHudView view, MedalListMode mode)
	{
		List<(HuntMedal Medal, double Time)> medals = Medals(level);
		int target = RunSettings.LadderIndex(view.Goal);
		int minimum = Mathf.Max(target, RunSettings.LadderIndex(view.SkipMedal));
		List<(HuntMedal Medal, double Time)> beaten = medals.Where(medal => Beaten(level, medal.Time)).ToList();
		List<(HuntMedal Medal, double Time)> next = medals.Where(medal => !Beaten(level, medal.Time)).TakeLast(1).ToList();

		return mode switch
		{
			MedalListMode.All => medals,
			MedalListMode.Relevant => medals.Where(medal => Between(medal.Medal, target, minimum)).ToList(),
			MedalListMode.Next => next,
			MedalListMode.Adjacent => next.Concat(beaten.Take(1)).ToList(),
			MedalListMode.None => [],
			_ => medals.Where(medal => RunSettings.LadderIndex(medal.Medal) <= minimum).ToList(),
		};
	}

	private static bool Between(HuntMedal medal, int target, int minimum)
	{
		int index = RunSettings.LadderIndex(medal);

		return index >= target && index <= minimum;
	}

	/// <summary>The medals the level has a time for, GTR's while it has them, fastest first.</summary>
	private static List<(HuntMedal Medal, double Time)> Medals(Level level)
	{
		if (level == null)
		{
			return [];
		}

		List<(HuntMedal Medal, double Time)> ladder =
		[
			(HuntMedal.WorldRecord, level.Board?.WorldRecordTime ?? 0d), (HuntMedal.Apex, level.Board?.ApexTime ?? 0d),
			(HuntMedal.Expert, level.Board?.ExpertTime ?? 0d), (HuntMedal.Author, level.AuthorTime),
			(HuntMedal.Gold, level.GoldTime), (HuntMedal.Silver, level.SilverTime), (HuntMedal.Bronze, level.BronzeTime),
		];

		return ladder.Where(medal => medal.Time > 0d).OrderBy(medal => medal.Time).ToList();
	}
}
