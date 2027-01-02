namespace AuthorTimeHunting.UI.Toolkit;

/// <summary>A button a widget listens to besides the ones every screen has, so the hint bar can show it.</summary>
public enum UiHotkey
{
	/// <summary>LB and RB, or Q and E on the keyboard: the tab to the left and to the right.</summary>
	Shoulders,

	/// <summary>Y on the controller. The keyboard and the mouse have a button on the screen instead.</summary>
	Y,

	/// <summary>Y on the controller or a right click: edits the row.</summary>
	Edit,
}
