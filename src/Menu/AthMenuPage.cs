namespace AuthorTimeHunting.Menu;

/// <summary>
///     Which page of an ATH menu is on screen. HUD Editor and Exit are rows only:
///     the first opens the HUD Editor, the big menu's last one closes the menu.
/// </summary>
public enum AthMenuPage
{
	Root,
	Play,
	History,
	Recap,
	Trophies,
	HudEditor,
	Settings,
	Credits,
	Exit,
}
