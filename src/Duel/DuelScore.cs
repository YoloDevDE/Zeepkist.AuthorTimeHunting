using System.Collections.Generic;
using AuthorTimeHunting.RunBar;
using UnityEngine;

namespace AuthorTimeHunting.Duel;

/// <summary>How far one player of a duel is. Its times are on the hunt's clock, so loading a level costs nobody anything.</summary>
public class DuelScore
{
	public int Targets { get; set; }

	/// <summary>The number of the level being played, 0 before the first.</summary>
	public int Level { get; set; }

	/// <summary>What the clock has used up: the time played.</summary>
	public int SpentMs { get; set; }

	/// <summary>The same as the last target was taken. It decides between equal numbers of targets.</summary>
	public int LastTargetMs { get; set; }

	/// <summary>The hunt is over, so the score stays as it is.</summary>
	public bool Over { get; set; }

	public DuelActivity Activity { get; set; }

	/// <summary>The level being played, or null before the first.</summary>
	public string LevelName { get; set; }

	/// <summary>The time played on it so far.</summary>
	public int LevelMs { get; set; }

	/// <summary>The number of the attempt on it.</summary>
	public int Attempt { get; set; }

	/// <summary>The best time on it, or 0 without a finish.</summary>
	public float BestSeconds { get; set; }

	/// <summary>Whether its target is taken.</summary>
	public bool HasTarget { get; set; }

	/// <summary>How many lives are left, or null in a hunt without any.</summary>
	public int? Lives { get; set; }

	/// <summary>How every level the player is through with went, in their order. The medal counts as soon as it is taken.</summary>
	public List<SkipKind> Past { get; set; } = [];

	/// <summary>What each of them took off the clock, in milliseconds.</summary>
	public List<int> PastMs { get; set; } = [];

	/// <summary>The ids of the cards that count on the level being played: "rush gremlin". Null without any.</summary>
	public string Cards { get; set; }

	/// <summary>How far the player is before the first level.</summary>
	public DuelReadiness Readiness { get; set; }

	/// <summary>The lobby the player hunts in, for who wants to watch.</summary>
	public string LobbyId { get; set; }

	/// <summary>Whether the reports of everyone else are here, so nobody has to send one again.</summary>
	public bool HasReports { get; set; }

	public DuelScore Copy()
	{
		return (DuelScore)MemberwiseClone();
	}

	/// <summary>Whether this says more than <paramref name="before" /> and a clock running on.</summary>
	public bool IsNewsAfter(DuelScore before)
	{
		return Targets != before.Targets || Level != before.Level || LevelName != before.LevelName
		       || Attempt != before.Attempt || Activity != before.Activity || HasTarget != before.HasTarget
		       || !Mathf.Approximately(BestSeconds, before.BestSeconds) || Over != before.Over
		       || Lives != before.Lives || Cards != before.Cards
		       || Readiness != before.Readiness;
	}

	/// <summary>More targets, or as many of them sooner.</summary>
	public bool Beats(DuelScore other)
	{
		if (Targets != other.Targets)
		{
			return Targets > other.Targets;
		}

		return LastTargetMs < other.LastTargetMs;
	}
}
