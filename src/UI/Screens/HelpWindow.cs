using System;
using AuthorTimeHunting.Gamemodes;
using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.Util;
using Imui.Controls;
using Imui.Core;
using Imui.Style;
using UnityEngine;
using ZeepSDK.UI;
using Logger = AuthorTimeHunting.Util.Logger;

namespace AuthorTimeHunting.UI.Screens;

/// <summary>
///     How to operate the mod: where its windows are and what mode is loaded.
///     Kept apart from the welcome screen, which is read once; this is a reference.
/// </summary>
public class HelpWindow : IZeepGUIDrawer
{
	private const string _windowTitle = "ATH Help";

	private const float _widthFraction = 0.38f;
	private const float _minWidth = 480f;
	private const float _maxWidth = 690f;

	private const ImWindowFlag _windowFlags = ImWindowFlag.NoResizing;

	private float _contentHeight;
	private bool _mouseOverWindow;

	public bool Visible { get; set; }

	public void OnZeepGUI(ImGui gui)
	{
		UiTheme.Read(gui);

		if (!Visible)
		{
			return;
		}

		try
		{
			Draw(gui);
		}
		catch (Exception e)
		{
			Logger.LogError($"HelpWindow: Draw failed, closing it: {e.Message}\n{e.StackTrace}");
			Visible = false;
		}
	}

	private void Draw(ImGui gui)
	{
		float width = UiMetrics.Width(gui, _widthFraction, _minWidth, _maxWidth);

		ImRect rect = ImWindowPlacement.PlaceAutoSized(gui, _windowTitle.AsSpan(), width, Height(gui),
			ImWindowAnchor.TopLeft);

		bool open = true;

		ImStyleWindow style = UiWindow.Translucent(gui);
		bool began = gui.BeginWindow(_windowTitle, ref open, ref _mouseOverWindow, rect, _windowFlags);

		gui.Style.Window = style;

		if (!began)
		{
			return;
		}

		try
		{
			DrawMode(gui);
			DrawWindows(gui);
			DrawWayIn(gui);

			_contentHeight = UiMetrics.ContentHeight(gui);
		}
		finally
		{
			gui.EndWindow();
		}

		if (!open)
		{
			Visible = false;
		}
	}

	private static void DrawMode(ImGui gui)
	{
		IGamemode mode = Plugin.Instance.Services.Gamemodes.Selected;

		gui.Separator("GAMEMODE".AsSpan());
		gui.Text(mode.DisplayName.AsSpan(), Color.Zeepkist.Medal.AuthorText);
		gui.Text(mode.Description.AsSpan(), UiText.Muted(gui), true);
		gui.AddSpacing();
	}

	private static void DrawWindows(ImGui gui)
	{
		gui.Separator("THE WINDOWS".AsSpan());

		gui.Text(("Every window ATH draws can be switched on and off under Settings in the main menu. The run HUD "
		          + "sits across the top, the level and the controls in the corners, and none of them can get lost - "
		          + "the list is always there.").AsSpan(), true);

		gui.AddSpacing();
		gui.Text("The skip buttons stay dead unless the lobby is actually racing.".AsSpan(), UiText.Muted(gui), true);
		gui.AddSpacing();
	}

	private static void DrawWayIn(ImGui gui)
	{
		gui.Separator("THE WAY IN".AsSpan());

		gui.Text("/ath".AsSpan(), Color.Style.Text.Command);
		gui.Text(("The mod's only chat command, and the same thing as clicking ATH in the game's top bar: it opens "
		          + "the main menu. Starting, stopping, restarting and the history all live in there.").AsSpan(),
			UiText.Muted(gui), true);

		gui.AddSpacing();
	}

	private float Height(ImGui gui)
	{
		float available = gui.Canvas.SafeScreenRect.H - UiMetrics.Margin(gui) * 2f;

		return Mathf.Min(UiMetrics.WindowHeight(gui, _contentHeight, 20f), available);
	}
}
