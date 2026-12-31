using UnityEngine;

namespace AuthorTimeHunting.Duel;

/// <summary>How far one player of a duel is. Its times are on the hunt's clock, so loading a level costs nobody anything.</summary>
public class DuelScore
{
	public int Targets { get; set; }

	/// <summary>The number of the level being played, 0 before the first.</summary>
	public int Level { get; set; }

	/// <summary>What the clock has used up: the time played and every skip penalty.</summary>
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

	/// <summary>How many free skips are left.</summary>
	public int FreeSkips { get; set; }

	/// <summary>How many lives are left, or 0 in a hunt without any.</summary>
	public int Lives { get; set; }

	/// <summary>The cards that count on the level being played: "Rush, Gremlin". Null without any.</summary>
	public string Cards { get; set; }

	/// <summary>How many skips had a price.</summary>
	public int Penalties { get; set; }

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
		       || Lives != before.Lives || Cards != before.Cards;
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
