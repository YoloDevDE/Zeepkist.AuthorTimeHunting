namespace AuthorTimeHunting.UI.Toolkit;

/// <summary>Where the lines of rich text stand: at the left, in the middle, or stretched to both edges.</summary>
public enum UiAlign
{
	Left,
	Centered,

	/// <summary>Stretched, but the last line and one with too few words for it are centered.</summary>
	Justified,
}
