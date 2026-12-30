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
