namespace AuthorTimeHunting.Trophies;

/// <summary>When the recap turns over the trophies one by one, and which of them.</summary>
public enum TrophyAnimation
{
	Always,

	/// <summary>All of them, if at least one was never earned before.</summary>
	WhenOneIsNew,

	OnlyNew,

	NewOrEpic,

	OnlyEpic,

	Never,
}
