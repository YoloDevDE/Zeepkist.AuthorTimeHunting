namespace AuthorTimeHunting.History;

/// <summary>What the runs of the History are sorted by.</summary>
public enum HistorySort
{
	Date,

	/// <summary>How many of its target the run took.</summary>
	Medals,

	/// <summary>How many trophies the run earned.</summary>
	Trophies,

	/// <summary>The rarest trophy first: one legendary beats any number of epic ones.</summary>
	TrophyRarity,
	Levels,
	TimeDriven,
}
