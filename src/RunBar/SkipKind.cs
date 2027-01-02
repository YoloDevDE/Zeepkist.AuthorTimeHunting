namespace AuthorTimeHunting.RunBar;

/// <summary>What skipping the current level would cost, which picks the picture beside the price on the Skip button.</summary>
public enum SkipKind
{
	None,
	Author,
	Gold,
	FreeSkip,
	Penalty,
	EndsRun,

	/// <summary>One of the hunt's lives.</summary>
	Life,

	/// <summary>Nothing: the level was written off.</summary>
	Broken,
}
