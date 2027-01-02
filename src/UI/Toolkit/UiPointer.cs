using System;
using Imui.Core;

namespace AuthorTimeHunting.UI.Toolkit;

/// <summary>Where the pointer is, for a widget that looks itself. Imui's own controls know already what lies in front.</summary>
public static class UiPointer
{
	/// <summary>The surface drawn right now that is no window, or null.</summary>
	private static uint? _surface;

	/// <summary>
	///     Draws something that lies under every window, as the HUD does: <paramref name="draw" /> puts its widgets on it, and a
	///     click on <paramref name="rect" /> goes no further to the game.
	/// </summary>
	public static void DrawSurface(ImGui gui, string name, ImRect rect, Action draw)
	{
		uint id = gui.PushId(name.AsSpan());

		_surface = id;
		gui.RegisterControl(id, rect);
		gui.RegisterGroup(id, rect);

		try
		{
			draw();
		}
		finally
		{
			_surface = null;
			gui.PopId();
		}
	}

	/// <summary>Whether the pointer is on the place and no other window lies over it there.</summary>
	public static bool IsOn(ImGui gui, ImRect rect)
	{
		if (!rect.Contains(gui.Input.MousePosition))
		{
			return false;
		}

		if (gui.WindowManager.TryGetDrawingWindowId(out uint window))
		{
			return gui.IsGroupHovered(window);
		}

		return _surface == null || gui.IsGroupHovered(_surface.Value);
	}
}
