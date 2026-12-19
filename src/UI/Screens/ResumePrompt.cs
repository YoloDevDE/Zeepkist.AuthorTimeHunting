using System;
using AuthorTimeHunting.Commands;
using AuthorTimeHunting.Service;
using AuthorTimeHunting.States.Ath;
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
///     The run a quit or a lost connection left behind, put in front of the player on the main menu and in every
///     lobby: resume it, stop it, or decide later.
/// </summary>
public class ResumePrompt : IZeepGUIDrawer
{
	private const string _windowTitle = "ATH Resume";

	private const ImWindowFlag _windowFlags = ImWindowFlag.NoResizing | ImWindowFlag.NoMoving |
	                                          ImWindowFlag.NoTitleBar | ImWindowFlag.NoCloseButton;

	/// <summary>How much of the menu's column the panel is wide.</summary>
	private const float _panelWidth = 0.8f;

	private const float _titleSize = 1.6f;

	/// <summary>How tall the three choices are, in button heights.</summary>
	private const float _cardRows = 2.4f;

	/// <summary>The summary's lines, at most.</summary>
	private const int _summaryRows = 2;

	private const int _choices = 3;

	private static readonly string _title = UiScreen.Spaced("UNFINISHED RUN");

	private bool _mouseOverWindow;

	/// <summary>Whether the popup is up, or waits for the lobby to finish loading.</summary>
	private bool _offered;

	/// <summary>
	///     On screen. In a lobby the popup waits until the level has loaded: leaving a lobby that is still loading
	///     hangs the game on its loading screen.
	/// </summary>
	public bool Visible => _offered && !LobbyLoading;

	private static bool LobbyLoading => GameStateObserver.IsInOnlineLobby && !GameStateObserver.IsLevelReady;

	public void OnZeepGUI(ImGui gui)
	{
		UiTheme.Read(gui);

		if (!Visible)
		{
			return;
		}

		if (Plugin.Instance.Services.Snapshots.Saved == null || Plugin.Instance.Services.Menu.Visible)
		{
			_offered = false;
			return;
		}

		if (Input.GetKeyDown(KeyCode.Escape))
		{
			_offered = false;
			return;
		}

		try
		{
			Draw(gui);
		}
		catch (Exception e)
		{
			Logger.LogError($"ResumePrompt: Draw failed, closing it: {e.Message}\n{e.StackTrace}");
			_offered = false;
		}
	}

	/// <summary>Shows the popup, if a run is left behind.</summary>
	public void Offer()
	{
		if (Plugin.Instance.Services.Snapshots.Saved == null)
		{
			return;
		}

		_offered = true;
		UiFocus.Reset();
	}

	public void Hide()
	{
		_offered = false;
	}

	private void Draw(ImGui gui)
	{
		ImRect screen = UiScreen.Full(gui);
		ImStyleWindow previous = gui.Style.Window;

		gui.Style.Window.Box.BackColor = Color.clear;
		gui.Style.Window.Box.BorderThickness = 0f;
		gui.Style.Window.Box.BorderRadius = 0f;

		try
		{
			DrawWindow(gui, screen);
		}
		finally
		{
			gui.Style.Window = previous;
		}
	}

	private void DrawWindow(ImGui gui, ImRect screen)
	{
		bool open = true;

		if (!gui.BeginWindow(_windowTitle, ref open, ref _mouseOverWindow, screen, _windowFlags))
		{
			return;
		}

		UiFocus.Begin(gui, true);

		try
		{
			DrawContent(gui, screen);
		}
		finally
		{
			UiFocus.End(gui);
			gui.EndWindow();
		}
	}

	/// <summary>The game dimmed, and on it one panel: the title, what the run is, and the three choices.</summary>
	private void DrawContent(ImGui gui, ImRect screen)
	{
		if (UiFocus.Cancelled)
		{
			_offered = false;
			return;
		}

		ModServices services = Plugin.Instance.Services;
		float margin = UiMetrics.Margin(gui);
		float row = gui.GetRowHeight();
		float text = gui.Style.Layout.TextSize;
		float width = UiScreen.Width(screen) * _panelWidth;
		float cards = UiMetrics.ButtonHeight(gui) * _cardRows;
		float height = margin * 4f + row * (_titleSize + 0.6f + _summaryRows) + cards;

		ImRect panel = new(screen.Center.x - width * 0.5f, screen.Center.y - height * 0.5f, width, height);
		ImRect inner = panel.WithPadding(margin);
		float top = inner.Top;

		gui.Canvas.Rect(screen, Color.Style.Surface.Backdrop);
		gui.Canvas.Rect(panel, Color.Style.Surface.Panel, margin * 0.5f);

		top -= row * _titleSize;
		UiText.Centre(gui, _title, Color.Zeepkist.Medal.AuthorText, new ImRect(inner.X, top, inner.W, row * _titleSize),
			text * _titleSize);
		top -= row * 0.6f;
		UiScreen.Rule(gui, new ImRect(inner.X, top, inner.W, row * 0.6f), Color.Zeepkist.Medal.Author);
		top -= row * _summaryRows + margin;
		UiText.Wrapped(gui, services.Snapshots.Summary(services.Gamemodes), UiText.Default(gui),
			new ImRect(inner.X, top, inner.W, row * _summaryRows), text);

		DrawChoices(gui, services, new ImRect(inner.X, inner.Y, inner.W, cards));
	}

	private void DrawChoices(ImGui gui, ModServices services, ImRect row)
	{
		if (UiWidgets.PrimaryCard(gui, UiWidgets.Column(gui, row, 0, _choices), UiIcon.Play, "Resume",
			    "Pick up where you left off.", Color.Style.Action.Resume))
		{
			_offered = false;
			AthRequests.Resume();
		}

		if (UiWidgets.Card(gui, UiWidgets.Column(gui, row, 1, _choices), UiIcon.Stop, "Stop",
			    "Ends the run and keeps it in History.", Color.Style.Action.Stop, true))
		{
			_offered = false;
			RunArchive.SaveAbandoned(services);
		}

		if (UiWidgets.Card(gui, UiWidgets.Column(gui, row, 2, _choices), UiIcon.Hourglass, "Later",
			    "Asks again on the next menu or lobby.", Color.Style.Action.Skip, true))
		{
			_offered = false;
		}
	}
}
