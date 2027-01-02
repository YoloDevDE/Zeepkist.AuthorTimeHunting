namespace AuthorTimeHunting.LevelCard;

/// <summary>Which medals the Level Card lists, as the Level Card options and the HUD settings pick them.</summary>
public enum MedalListMode
{
	/// <summary>From the medal a free skip needs up, the ones the hunt does not need grayed out.</summary>
	FromMinimum,

	/// <summary>Only the medals the hunt needs: from the free skip's medal to the target.</summary>
	Relevant,

	/// <summary>Only the next medal your best run has not beaten.</summary>
	Next,

	/// <summary>Only the medals right around your best run: the next one and the best one it has.</summary>
	Adjacent,

	/// <summary>Every medal the level has.</summary>
	All,

	None,
}
