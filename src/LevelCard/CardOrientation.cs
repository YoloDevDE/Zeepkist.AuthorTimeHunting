namespace AuthorTimeHunting.LevelCard;

/// <summary>
///     How the Level Card lays out: the picture beside its words, above them, as the card's place suits, or as one line under the
///     Hunt Bar.
/// </summary>
public enum CardOrientation
{
	/// <summary>Vertical while the card stands in a column down the side, Horizontal anywhere else.</summary>
	Auto,

	Horizontal,

	Vertical,

	/// <summary>One line as wide as the Hunt Bar. Horizontal while that bar is hidden or has another shape.</summary>
	UnderHuntBar,
}
