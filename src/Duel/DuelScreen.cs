using System;
using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.Util;
using Imui.Controls;
using Imui.Core;
using Imui.Style;
using UnityEngine;

namespace AuthorTimeHunting.Duel;

/// <summary>A window over the whole screen with the race darkened behind it, for what a duel shows after a hunt.</summary>
public class DuelScreen(string title)
{
	private const ImWindowFlag _windowFlags = ImWindowFlag.NoResizing | ImWindowFlag.NoMoving |
	                                          ImWindowFlag.NoTitleBar | ImWindowFlag.NoCloseButton;

	private bool _mouseOverWindow;

	/// <summary>Draws <paramref name="content" /> on the screen's rect, with the controller's focus on its buttons.</summary>
	public void Draw(ImGui gui, Action<ImRect> content)
	{
		ImRect screen = UiScreen.Full(gui);
		ImStyleWindow previous = gui.Style.Window;
		bool open = true;

		gui.Style.Window.Box.BackColor = Color.clear;
		gui.Style.Window.Box.BorderThickness = 0f;
		gui.Style.Window.Box.BorderRadius = 0f;

		bool began = gui.BeginWindow(title, ref open, ref _mouseOverWindow, screen, _windowFlags);

		gui.Style.Window = previous;

		if (!began)
		{
			return;
		}

		UiFocus.Begin(gui);

		try
		{
			gui.Canvas.Rect(screen, Color.Style.Surface.Shade);
			content(screen);
		}
		finally
		{
			UiFocus.End(gui);
			gui.EndWindow();
		}
	}
}
