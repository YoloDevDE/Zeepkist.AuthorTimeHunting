namespace AuthorTimeHunting.RunBar;

/// <summary>
///     A HUD window's shape on the screen: a bar along the top or bottom edge, a column down one side, or in a
///     corner. For the Hunt Bar it is its look; for the Level Card's windows, which way they line up.
/// </summary>
public enum HudLayout
{
	Horizontal,
	Vertical,
	Corner,
}
