namespace AuthorTimeHunting.LevelCard;

/// <summary>How much the Level Card shows: all of it, the narrow card, or the narrow card only while driving.</summary>
public enum LevelCardLayout
{
	/// <summary>Everything while no attempt is being driven, the narrow card while one is.</summary>
	Auto,

	/// <summary>The level's picture beside its name, and how far your best run is from each medal.</summary>
	Full,

	/// <summary>The picture tucked away and the medals without their differences.</summary>
	Compact
}
