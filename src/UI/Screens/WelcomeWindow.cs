using System;
using System.Linq;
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
///     The screen a player meets before they ever press Start: what ATH is, what the gamemode
///     asks of them, and the one button in the mod that can be abused.
/// </summary>
public class WelcomeWindow : IZeepGUIDrawer
{
	private const string _windowTitle = "Welcome to ATH";

	private const float _widthFraction = 0.6f;
	private const float _heightFraction = 0.8f;
	private const float _minWidth = 700f;
	private const float _minHeight = 560f;

	private const float _titleSize = 2.1f;

	private const ImWindowFlag _windowFlags = ImWindowFlag.NoResizing;

	private WelcomeMode[] _modes = [];

	private bool _mouseOverWindow;

	public bool Visible
	{
		get;
		set
		{
			bool wasVisible = field;
			field = value;

			if (value && !wasVisible)
			{
				_modes = BuildModes();
			}
		}
	}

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
			Logger.LogError($"WelcomeWindow: Draw failed, closing it: {e.Message}\n{e.StackTrace}");
			Visible = false;
		}
	}

	private void Draw(ImGui gui)
	{
		ImRect screen = gui.Canvas.SafeScreenRect;
		float width = Mathf.Min(Mathf.Max(screen.W * _widthFraction, _minWidth), screen.W);
		float height = Mathf.Min(Mathf.Max(screen.H * _heightFraction, _minHeight), screen.H);

		ImRect rect = new(screen.Left + (screen.W - width) * 0.5f,
			screen.Bottom + (screen.H - height) * 0.5f,
			width,
			height);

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
			DrawHeadline(gui);
			DrawBody(gui);
			DrawFooter(gui);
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

	private static void DrawHeadline(ImGui gui)
	{
		float text = gui.Style.Layout.TextSize;

		Centered(gui, "WELCOME TO", UiText.Muted(gui), text * 0.9f);
		Centered(gui, "Author Time Hunting", UiText.Default(gui), text * _titleSize);
		Centered(gui, "Beat the author's time. Then do it again, until the hour is gone.",
			Color.Zeepkist.Medal.AuthorText, text * 1.05f);

		gui.AddSpacing();
	}

	private static void Centered(ImGui gui, string text, Color32 colour, float size)
	{
		ImTextSettings settings = new(size, 0.5f, 0f, true);
		gui.Text(text.AsSpan(), in settings, colour);
	}

	private void DrawBody(ImGui gui)
	{
		float footer = UiMetrics.ButtonHeight(gui) + gui.GetRowHeight() + gui.Style.Layout.Spacing * 3f;
		ImRect body = gui.AddLayoutRect(gui.GetLayoutWidth(),
			Mathf.Max(gui.GetLayoutHeight() - footer, gui.GetRowHeight()));

		gui.Layout.Push(ImAxis.Vertical, body);

		try
		{
			DrawScrollable(gui, body);
		}
		finally
		{
			gui.Layout.Pop();
		}
	}

	private void DrawScrollable(ImGui gui, ImRect body)
	{
		gui.BeginScrollable();

		try
		{
			DrawGamemodes(gui);
			DrawBrokenLevels(gui);
			UiScroll.Wheel(gui, body);
		}
		finally
		{
			gui.EndScrollable();
		}
	}

	private void DrawGamemodes(ImGui gui)
	{
		float text = gui.Style.Layout.TextSize;

		gui.Separator("THE GAMEMODE".AsSpan());

		foreach (WelcomeMode mode in _modes)
		{
			DrawGamemode(gui, mode, text);
		}

		gui.Text(("More modes are on the way. Classic is the one that exists today, and it is the one every "
		          + "other mode will be measured against.").AsSpan(), UiText.Muted(gui), true);

		gui.AddSpacing();
	}

	private static void DrawGamemode(ImGui gui, WelcomeMode mode, float text)
	{
		ImTextSettings name = new(text * 1.15f);

		gui.Text(mode.Name.AsSpan(), in name, Color.Zeepkist.Medal.AuthorText);
		gui.Text(mode.Description.AsSpan(), true);
		gui.AddSpacing();

		foreach (string rule in mode.Rules)
		{
			gui.Text(rule.AsSpan(), true);
		}

		gui.AddSpacing();
	}

	private static void DrawBrokenLevels(ImGui gui)
	{
		gui.Separator("WHEN A LEVEL IS BROKEN".AsSpan());

		gui.Text(("The workshop has levels that simply cannot be finished - a checkpoint that never arms, a jump "
		          + "that does not exist any more, an author time nobody including the author has ever driven. "
		          + "'Level is Broken' throws that level out, refunds every second you spent on it, and draws "
		          + "another one.").AsSpan(), true);

		gui.AddSpacing();

		gui.Text(("Which is exactly why it must not be used on a level that is merely hard. A run where the hard "
		          + "ones were declared broken is not a run - there is nothing left in it to be proud of, and "
		          + "nothing in it worth comparing to anybody else's. Hard levels get skipped, at the price the "
		          + "gamemode asks. Broken ones get reported.").AsSpan(), Color.Style.Status.Alert, true);

		gui.AddSpacing();
	}

	private void DrawFooter(ImGui gui)
	{
		ImSize half = new((gui.GetLayoutWidth() - gui.Style.Layout.Spacing) * 0.5f, UiMetrics.ButtonHeight(gui));

		gui.BeginHorizontal();

		if (gui.Button("How do I use this?".AsSpan(), half))
		{
			Plugin.Instance.Services.Help.Visible = true;
		}

		if (gui.Button("Let's hunt".AsSpan(), half))
		{
			Visible = false;
		}

		gui.EndHorizontal();
	}

	private static WelcomeMode[] BuildModes()
	{
		return Plugin.Instance.Services.Gamemodes.All.Select(mode => new WelcomeMode(mode)).ToArray();
	}
}
