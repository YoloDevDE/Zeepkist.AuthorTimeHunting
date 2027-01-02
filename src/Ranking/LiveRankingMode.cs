namespace AuthorTimeHunting.Ranking;

/// <summary>What ATH does to the game's live ranking during a hunt: nothing, hide it, or merge in medals.</summary>
public enum LiveRankingMode
{
	/// <summary>The game's ranking as the game draws it.</summary>
	DoNothing,

	/// <summary>No ranking at all while a hunt is on the HUD.</summary>
	TurnOff,

	FromMinimum,

	Relevant,

	Next,

	Adjacent,

	All,
}
