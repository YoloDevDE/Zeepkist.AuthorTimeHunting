using System;
using Imui.Core;

namespace AuthorTimeHunting.UI.Toolkit;

/// <summary>ZeepSDK's window with the settings of every mod, which "Mods" in the game's settings opens.</summary>
public static class ModSettingsWindow
{
	private const string _title = "Zeep Settings";

	/// <summary>Whether it was drawn last frame. ZeepSDK tells nobody when its close button is pressed.</summary>
	public static bool IsOpen(ImGui gui)
	{
		uint id = Id(gui);

		return gui.WindowManager.TryFindWindow(id) >= 0 && gui.WindowManager.GetWindowState(id).Visible;
	}

	/// <summary>
	///     Keeps it above ATH's window. Imui puts a window that comes back on top of all others, so call this after a
	///     window as big as the screen.
	/// </summary>
	public static void KeepInFront(ImGui gui)
	{
		gui.WindowManager.RequestFocus(Id(gui));
	}

	private static uint Id(ImGui gui)
	{
		return gui.GetControlId(_title.AsSpan());
	}
}
