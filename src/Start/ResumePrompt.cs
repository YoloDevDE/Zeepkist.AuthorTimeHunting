using System;
using AuthorTimeHunting.Commands;
using AuthorTimeHunting.Menu;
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

namespace AuthorTimeHunting.Start;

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
	private const float _panelWidth = 0.7f;

	private const float _titleSize = 1.6f;

	private const float _ruleRows = 0.6f;

	/// <summary>The room above and below the summary, in rows.</summary>
	private const float _summaryGap = 0.4f;

	/// <summary>How tall the row of choices is, in rows.</summary>
	private const float _buttonRows = 1.6f;

	/// <summary>The room between the choices and what the one under the pointer or the focus does, in rows.</summary>
	private const float _captionGap = 0.5f;

	/// <summary>How much more room the panel leaves inside its edge than the menu's margin.</summary>
	private const float _padding = 1.5f;

	private const string _resumeCaption = "Hold to pick up where you left off.";
	private const string _stopCaption = "Ends the run, keeps it in History and shows its recap.";
	private const string _trashCaption = "Hold to throw the run away: no History, no trophies, no stats.";
	private const string _laterCaption = "Asks again on the next menu or lobby.";

	private const int _choices = 4;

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

		UiFocus.Begin(gui);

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

	/// <summary>
	///     The game dimmed, and on it one panel: the title, what the run is, the three choices side by side, and
	///     under them what the one under the pointer or the focus does. The hints for the buttons sit at the bottom
	///     of the screen.
	/// </summary>
	private void DrawContent(ImGui gui, ImRect screen)
	{
		if (UiFocus.Cancelled)
		{
			_offered = false;
			return;
		}

		ModServices services = Plugin.Instance.Services;
		float margin = UiMetrics.Margin(gui);
		float pad = margin * _padding;
		float row = gui.GetRowHeight();
		float text = gui.Style.Layout.TextSize;
		float width = UiScreen.Width(screen) * _panelWidth;
		float rows = _titleSize + _ruleRows + _summaryGap * 2f + 1f + _buttonRows + _captionGap + 1f;
		float height = row * rows + pad * 2f;

		ImRect panel = new(screen.Center.x - width * 0.5f, screen.Center.y - height * 0.5f, width, height);
		UiColumn column = new(panel.WithPadding(pad), row);
		string summary = services.Snapshots.Summary(services.Gamemodes);

		gui.Canvas.Rect(screen, Color.Style.Surface.Backdrop);
		gui.Canvas.Rect(panel, Color.Style.Surface.Panel, margin * 0.5f);
		gui.Canvas.RectOutline(panel, Color.Style.Surface.Outline, 1f, margin * 0.5f);

		UiText.Centre(gui, _title, Color.Zeepkist.Medal.AuthorText, column.Row(_titleSize), text * _titleSize);
		UiScreen.Rule(gui, column.Row(_ruleRows), Color.Zeepkist.Medal.Author);
		column.Space(_summaryGap);
		UiText.Centre(gui, summary, Color.Style.Text.Muted, column.Row(1f),
			UiText.Fit(gui, summary, text, column.Width));
		column.Space(_summaryGap);

		string caption = DrawChoices(gui, services, column.Row(_buttonRows));

		column.Space(_captionGap);
		UiText.Centre(gui, caption, Color.Style.Text.Default, column.Row(1f),
			UiText.Fit(gui, caption, text, column.Width));
		ButtonHints.Draw(gui, screen, null, "Later");
	}

	/// <summary>
	///     Resume filled, as the choice that says "start here", Stop, Trash and Later beside it. Resume and Trash only act
	///     once held. Returns what the one pointed at does.
	/// </summary>
	private string DrawChoices(ImGui gui, ModServices services, ImRect row)
	{
		ImRect resume = UiWidgets.Column(gui, row, 0, _choices);
		ImRect stop = UiWidgets.Column(gui, row, 1, _choices);
		ImRect trash = UiWidgets.Column(gui, row, 2, _choices);
		ImRect later = UiWidgets.Column(gui, row, 3, _choices);
		string caption = Pointed(gui, stop, _stopCaption) ?? Pointed(gui, trash, _trashCaption)
			?? Pointed(gui, later, _laterCaption) ?? _resumeCaption;

		if (UiHold.Button(gui, resume, "Hold Resume to resume the hunt", UiHold.StartSeconds,
			    () => UiWidgets.IconButton(gui, resume, UiIcon.Play, "Resume", Color.Style.Action.Resume)))
		{
			_offered = false;
			AthRequests.Resume();
		}

		if (UiWidgets.ActionButton(gui, stop, UiIcon.Stop, "Stop", Color.Style.Action.Stop, true))
		{
			_offered = false;
			RunArchive.SaveAbandoned(services);
		}

		if (UiHold.Button(gui, trash, "Hold Trash to throw the run away",
			    () => UiWidgets.ActionButton(gui, trash, UiIcon.Trash, "Trash", Color.Style.Action.Stop, true)))
		{
			_offered = false;
			RunArchive.Trash(services);
		}

		if (UiWidgets.ActionButton(gui, later, UiIcon.Hourglass, "Later", Color.Style.Action.Skip, true))
		{
			_offered = false;
		}

		return caption;
	}

	/// <summary>The caption, when the pointer or the controller's focus is on the choice; null when not.</summary>
	private static string Pointed(ImGui gui, ImRect rect, string caption)
	{
		bool hovered = !UiFocus.Active && rect.Contains(gui.Input.MousePosition);

		return hovered || UiFocus.FocusedIn(rect) ? caption : null;
	}
}
