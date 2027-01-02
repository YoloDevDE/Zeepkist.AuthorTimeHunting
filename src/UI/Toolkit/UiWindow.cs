using Imui.Core;
using Imui.Style;
using UnityEngine;

namespace AuthorTimeHunting.UI.Toolkit;

/// <summary>The see-through back every ATH window is drawn on, so the race stays visible behind it.</summary>
public static class UiWindow
{
	/// <summary>How much of the theme's window color is kept.</summary>
	private const float _opacity = 0.82f;

	/// <summary>The color such a window's back has, for a shape painted to look like one.</summary>
	public static Color32 Back(ImGui gui, float opacity)
	{
		return Faded(gui.Style.Window.Box.BackColor, opacity);
	}

	/// <summary>
	///     Fades the theme's window and title bar for the next window and returns the style to put back. Imui paints
	///     the back inside BeginWindow, so the style can be put back right after it.
	/// </summary>
	public static ImStyleWindow Translucent(ImGui gui)
	{
		return Translucent(gui, Developer.Developer.Photographing ? 1f : _opacity);
	}

	/// <summary>
	///     The same with the back as solid as <paramref name="opacity" /> says, 0 gone and 1 fully solid, for a window
	///     whose opacity is a setting. The text is untouched.
	/// </summary>
	public static ImStyleWindow Translucent(ImGui gui, float opacity)
	{
		ImStyleWindow previous = gui.Style.Window;

		gui.Style.Window.Box.BackColor = Faded(previous.Box.BackColor, opacity);
		gui.Style.Window.TitleBar.BackColor = Faded(previous.TitleBar.BackColor, opacity);

		return previous;
	}

	private static Color Faded(Color color, float opacity)
	{
		return new Color(color.r, color.g, color.b, color.a * Solidity(Mathf.Clamp01(opacity)));
	}

	/// <summary>
	///     A light back loses its text against the race far sooner than a dark one, so on a light theme only the
	///     square of what is see-through is: 82 % solid becomes 97 %. 0 stays gone and 1 solid.
	/// </summary>
	private static float Solidity(float opacity)
	{
		return UiTheme.IsLight ? 1f - (1f - opacity) * (1f - opacity) : opacity;
	}
}
