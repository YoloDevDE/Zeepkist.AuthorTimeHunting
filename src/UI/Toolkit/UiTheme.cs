using Imui.Core;
using UnityEngine;

namespace AuthorTimeHunting.UI.Toolkit;

/// <summary>Whether the ZeepSDK theme puts ATH's windows on a light back, read off the theme's window color.</summary>
public static class UiTheme
{
	/// <summary>Brighter than half way is a light theme.</summary>
	private const float _lightFrom = 0.5f;

	/// <summary>How bright a color may be to still read as text on a light back.</summary>
	private const float _brightestOnLight = 0.36f;

	public static bool IsLight { get; private set; }

	/// <summary>Every drawer reads it first, so the palette follows a theme switched while the game runs.</summary>
	public static void Read(ImGui gui)
	{
		Color back = gui.Style.Window.Box.BackColor;

		IsLight = back.grayscale > _lightFrom;
	}

	/// <summary>
	///     A color ATH did not pick for its back, like a player's chat color: as it is on a dark theme, darkened until
	///     it can be read on a light one.
	/// </summary>
	public static Color32 Readable(Color32 color)
	{
		float brightness = ((Color)color).grayscale;

		if (!IsLight || brightness <= _brightestOnLight)
		{
			return color;
		}

		return Color32.Lerp(new Color32(0, 0, 0, color.a), color, _brightestOnLight / brightness);
	}
}
