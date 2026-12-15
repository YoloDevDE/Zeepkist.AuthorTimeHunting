using Imui.Core;
using UnityEngine;

namespace AuthorTimeHunting.UI.Toolkit;

/// <summary>Whether the ZeepSDK theme puts ATH's windows on a light back, read off the theme's window color.</summary>
public static class UiTheme
{
	/// <summary>Brighter than half way is a light theme.</summary>
	private const float _lightFrom = 0.5f;

	public static bool IsLight { get; private set; }

	/// <summary>Every drawer reads it first, so the palette follows a theme switched while the game runs.</summary>
	public static void Read(ImGui gui)
	{
		Color back = gui.Style.Window.Box.BackColor;

		IsLight = back.grayscale > _lightFrom;
	}
}
