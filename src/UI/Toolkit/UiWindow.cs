using Imui.Core;
using Imui.Style;
using UnityEngine;

namespace AuthorTimeHunting.UI.Toolkit;

/// <summary>The see-through back every ATH window is drawn on, so the race stays visible behind it.</summary>
public static class UiWindow
{
	/// <summary>How much of the theme's window color is kept on a dark theme.</summary>
	private const float _darkOpacity = 0.82f;

	/// <summary>
	///     The same on a light theme. A light back loses its text against the colorful race far sooner than a dark
	///     one, so less of the race comes through.
	/// </summary>
	private const float _lightOpacity = 0.95f;

	/// <summary>
	///     Fades the theme's window and title bar for the next window and returns the style to put back. Imui paints
	///     the back inside BeginWindow, so the style can be put back right after it.
	/// </summary>
	public static ImStyleWindow Translucent(ImGui gui)
	{
		ImStyleWindow previous = gui.Style.Window;

		gui.Style.Window.Box.BackColor = Faded(previous.Box.BackColor);
		gui.Style.Window.TitleBar.BackColor = Faded(previous.TitleBar.BackColor);

		return previous;
	}

	private static Color Faded(Color color)
	{
		float opacity = UiTheme.IsLight ? _lightOpacity : _darkOpacity;

		return new Color(color.r, color.g, color.b, color.a * opacity);
	}
}
