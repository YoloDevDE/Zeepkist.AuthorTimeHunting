namespace AuthorTimeHunting.Trophies;

/// <summary>How rare a trophy is, from the ones every run hands out to the ones hidden until earned; or a stat.</summary>
public enum TrophyTier
{
	Common,
	Uncommon,
	Rare,
	Epic,
	Legendary,

	/// <summary>Hidden in the trophy collection until it is earned.</summary>
	Mythic,

	/// <summary>
	///     Not a trophy: a best of the run, like the closest win, that nearly every run has. Shown on the recap only,
	///     never revealed or collected.
	/// </summary>
	Stats,
}
