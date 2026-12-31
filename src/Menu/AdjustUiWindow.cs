using System;
using AuthorTimeHunting.Commands;
using AuthorTimeHunting.QuickEdit;
using AuthorTimeHunting.Service;
using AuthorTimeHunting.States;
using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.Util;
using Imui.Controls;
using Imui.Core;
using Imui.Style;
using TMPro;
using UnityEngine;
using ZeepSDK.UI;
using Logger = AuthorTimeHunting.Util.Logger;

namespace AuthorTimeHunting.Menu;

/// <summary>
///     The HUD Editor, opened from the ATH menu: every HUD setting in a window beside a made-up hunt on the HUD, so
///     each change is seen as it is made, and Go Back. A click on a HUD window shows its settings. The Simulate window
///     stands beside it.
/// </summary>
public class AdjustUiWindow : IZeepGUIDrawer
{
	private const string _windowTitle = "HUD Editor";

	private const ImWindowFlag _windowFlags = ImWindowFlag.NoResizing;

	private const float _widthFraction = 0.28f;
	private const float _minWidth = 460f;
	private const float _maxWidth = 700f;

	/// <summary>How much of the screen's height the window may take at most.</summary>
	private const float _heightShare = 0.8f;

	/// <summary>How tall the window is taken to be before it has been drawn once, in rows.</summary>
	private const float _fallbackRows = 12f;

	/// <summary>
	///     Imui draws a window's title bar at its order times 128 plus 64, over its content; one more puts Minimize
	///     over the title bar.
	/// </summary>
	private const int _ordersPerWindow = 128;

	private const int _overTitleBar = 65;

	/// <summary>How long the minimize dash is, and how thick, as parts of its button.</summary>
	private const float _dashShare = 0.5f;

	private const float _dashThickness = 0.08f;

	private const string _intro = "Drive, and see how the HUD answers. The HUD shows a made-up hunt on the level you "
	                              + "are on; click any part of it, or turn the carousel, to set it up below.";

	private const string _toMenuLabel = "Go Back to Main Menu";

	private const string _toLoadingLabel = "Go Back";

	private const string _closeLabel = "Close HUD Editor";

	private const string _savedNote = "HUD saved";

	/// <summary>Whether Go Back opens the ATH Menu; opened from the loading window, that window comes back instead.</summary>
	private bool _backToMenu;

	/// <summary>How tall the content came out last frame; the window is sized to it.</summary>
	private float _contentHeight;

	/// <summary>The changes since the window opened, for Undo and Redo.</summary>
	private HudHistory _history;

	/// <summary>The hunt on the HUD before the HUD Editor took its place, and whether its bar and card showed.</summary>
	private IHuntRun _hunt;

	private bool _levelCardShown;

	/// <summary>Whether the window is folded down to one button, so the HUD behind it can be seen.</summary>
	private bool _minimized;

	private bool _mouseOverWindow;

	/// <summary>Whether the window goes back on top of the others the next time it is drawn.</summary>
	private bool _raise;

	/// <summary>Where the window was drawn last frame, so a click on it never picks the HUD window behind it.</summary>
	private ImRect _rect;

	private bool _runBarShown;

	/// <summary>The made-up hunt on the HUD while the window is open.</summary>
	private AdjustUiRun _sample;

	/// <summary>
	///     Whether the key and the menu bar may open the window: only on a level, driven in a lobby, with no menu of
	///     the game open. The ATH Menu's row opens it anywhere, a lobby of its own included.
	/// </summary>
	public static bool OpensInLevel => GameStateObserver.IsInOnlineLobby && GameStateObserver.IsLevelReady
	                                                                     && !GameStateObserver.IsGamePaused;

	public bool Visible { get; private set; }

	/// <summary>Whether the made-up hunt is there for Devmode's Animation Test instead, with nothing to set up.</summary>
	public bool Testing { get; set; }

	/// <summary>Whether the HUD can be set up: the window is open, and not for the Animation Test.</summary>
	public bool Edits => Visible && !Testing;

	/// <summary>The made-up hunt on the HUD while the window is open, for the Simulate window; null while it is closed.</summary>
	public AdjustUiRun Sample => _sample;

	/// <summary>
	///     Whether a click on a HUD window picks it: all the while the window is open, minimized too, unless a recap or Level
	///     Summary covers the screen.
	/// </summary>
	public bool Picks
	{
		get
		{
			ModServices services = Plugin.Instance.Services;

			return Edits && !services.Recap.Visible && !services.LevelSummary.Visible;
		}
	}

	public void OnZeepGUI(ImGui gui)
	{
		UiTheme.Read(gui);
		ToggleOnKey(gui);

		if (!Visible)
		{
			return;
		}

		if (!ReferenceEquals(Plugin.Instance.Services.RunOverlay.ActiveRun, _sample))
		{
			StepAside();
			return;
		}

		_sample.Tick(Plugin.Instance.Services.Sounds);
		ShowGameLevelName();
		FollowChanges(gui);

		if (Plugin.Instance.Services.LevelSummary.Visible)
		{
			CloseSummaryOnClick();
			return;
		}

		if (Testing)
		{
			return;
		}

		try
		{
			DrawWithoutBar(gui);
		}
		catch (Exception e)
		{
			Logger.LogError($"AdjustUiWindow: Draw failed: {e.Message}\n{e.StackTrace}");
		}
	}

	/// <summary>Go Back was pressed, after the window closed and before the ATH Menu opens.</summary>
	public event Action Finished;


	/// <summary>Whether <paramref name="pointer" /> is on the window.</summary>
	public bool Covers(Vector2 pointer)
	{
		return Visible && _rect.Contains(pointer);
	}

	/// <summary>Brings a minimized window back to its full size.</summary>
	public void Expand()
	{
		_minimized = false;
		_raise = true;
	}

	/// <summary>Folds the window down to its buttons, so the HUD behind it can be dragged around.</summary>
	public void Fold()
	{
		_minimized = true;
	}

	/// <summary>Back on top of the other windows, for one that just appeared over it.</summary>
	public void Raise()
	{
		_raise = true;
	}

	/// <summary>Puts the made-up hunt on the HUD in place of the one there, and the window beside it.</summary>
	public void Open(bool backToMenu)
	{
		if (Visible)
		{
			return;
		}

		_backToMenu = backToMenu;
		ModServices services = Plugin.Instance.Services;

		services.CloseMenus();
		_hunt = services.RunOverlay.ActiveRun;
		_runBarShown = services.RunOverlay.Visible;
		_levelCardShown = services.LevelCard.Visible;
		_sample = new AdjustUiRun(services.Gamemodes.ForRun().CreateSettings());
		services.ShowHunt(_sample);
		services.LevelCard.Visible = true;
		_minimized = false;
		_history = new HudHistory();
		Visible = true;
		Logger.LogDebug("AdjustUiWindow: Opened.");
	}

	/// <summary>Puts the hunt that was on the HUD back, as it was.</summary>
	public void Close()
	{
		if (!Visible)
		{
			return;
		}

		ModServices services = Plugin.Instance.Services;

		if (Testing)
		{
			services.AnimationTest.Deck.Stop();
		}

		Visible = false;
		Testing = false;
		services.HudPanel.Close();
		services.LevelSummary.Hide();
		_sample.Dispose();
		_sample = null;
		services.ShowHunt(_hunt);
		services.RunOverlay.Visible = _runBarShown;
		services.LevelCard.Visible = _levelCardShown;
		_hunt = null;
		Logger.LogDebug("AdjustUiWindow: Closed.");
	}

	/// <summary>
	///     Go Back, the close button or the menu bar: the hunt goes back and goes on as it was, with a note that the
	///     HUD is saved. The close button opens nothing else, so a hunt can be set up in between and driven on.
	/// </summary>
	public void Finish()
	{
		bool tested = Testing;

		Close();
		Finished?.Invoke();

		if (tested)
		{
			return;
		}

		FrogNotification.Success(_savedNote, 3f);
	}

	/// <summary>The HUD Editor Key opens the window on a level, and closes it like its X anywhere.</summary>
	private void ToggleOnKey(ImGui gui)
	{
		if (!UiFields.Pressed(gui, Plugin.Instance.MyConfig.HudEditorKey))
		{
			return;
		}

		if (Visible)
		{
			Finish();
			return;
		}

		if (!OpensInLevel)
		{
			return;
		}

		AthRequests.AdjustUi();
	}

	/// <summary>The game's level name as its switch says, every frame, so the switch shows at once.</summary>
	private static void ShowGameLevelName()
	{
		TMP_Text label = QuickEditPicker.GameLevelText();

		if (label == null)
		{
			return;
		}

		label.enabled = Plugin.Instance.MyConfig.ShowGameLevelName.Value;
	}

	/// <summary>The Level Summary preview covers the window until a click or Escape.</summary>
	private static void CloseSummaryOnClick()
	{
		if (!Input.GetMouseButtonDown(0) && !Input.GetKeyDown(KeyCode.Escape))
		{
			return;
		}

		Plugin.Instance.Services.LevelSummary.Hide();
	}

	/// <summary>A hunt came onto the HUD or left it while the window was open: that one stays.</summary>
	private void StepAside()
	{
		_hunt = Plugin.Instance.Services.RunOverlay.ActiveRun;
		Close();
	}

	/// <summary>
	///     The window without a scroll bar: one coming and going would change the width the content is laid out in,
	///     and with it the height, every frame. The mouse wheel still scrolls a window the screen is too small for.
	/// </summary>
	private void DrawWithoutBar(ImGui gui)
	{
		float bar = gui.Style.Scroll.Size;

		gui.Style.Scroll.Size = 0f;

		try
		{
			Draw(gui);
		}
		finally
		{
			gui.Style.Scroll.Size = bar;
		}
	}

	private void Draw(ImGui gui)
	{
		float width = UiMetrics.Width(gui, _widthFraction, _minWidth, _maxWidth);
		float height = _minimized ? MinimizedHeight(gui) : FullHeight(gui);
		ImRect rect = ImWindowPlacement.PlaceAutoSized(gui, _windowTitle.AsSpan(), width, height,
			ImWindowAnchor.MiddleLeft);
		bool open = true;

		if (_raise)
		{
			_raise = false;
			gui.WindowManager.RequestFocus(gui.GetControlId(_windowTitle.AsSpan()));
		}

		_rect = rect;
		ImStyleWindow style = UiWindow.Translucent(gui);
		bool began = gui.BeginWindow(_windowTitle, ref open, ref _mouseOverWindow, rect, _windowFlags);

		gui.Style.Window = style;

		if (!began)
		{
			return;
		}

		try
		{
			DrawTitleMinimize(gui, rect);
			_contentHeight = DrawBody(gui);
		}
		finally
		{
			gui.EndWindow();
		}

		if (open)
		{
			return;
		}

		Finish();
	}

	/// <summary>As tall as what it held last frame, never more than most of the screen.</summary>
	private float FullHeight(ImGui gui)
	{
		return Mathf.Min(UiMetrics.WindowHeight(gui, _contentHeight, _fallbackRows),
			gui.Canvas.SafeScreenRect.H * _heightShare);
	}

	/// <summary>Tall enough for the row of buttons the minimized window shows.</summary>
	private static float MinimizedHeight(ImGui gui)
	{
		float button = UiMetrics.ButtonHeight(gui) + gui.Style.Layout.Spacing;

		return button + UiMetrics.WindowChrome(gui) + UiMetrics.Slack(gui);
	}

	/// <summary>
	///     The content in a column, with the Back of a picked HUD window at the bottom; minimized,
	///     only the button that brings it all back and Done. Says how tall it came out.
	/// </summary>
	private float DrawBody(ImGui gui)
	{
		float width = UiMetrics.ColumnWidth(gui);

		if (_minimized)
		{
			return UiBlock.Draw(gui, width, () => DrawExpand(gui));
		}

		return Plugin.Instance.Services.HudPanel.DrawAboveBack(gui,
			() => UiBlock.Draw(gui, width, () => DrawContent(gui)));
	}

	/// <summary>
	///     What the window is for, a button that brings the Simulate window back once it was put away, the general
	///     settings with the HUD elements under them, and Go Back while no HUD window is picked.
	/// </summary>
	private void DrawContent(ImGui gui)
	{
		UiText.Paragraph(gui, _intro, Color.Style.Text.Muted);
		DrawShowSimulate(gui);
		DrawUndo(gui);
		Plugin.Instance.Services.HudPanel.DrawPanel(gui);
		DrawGoBack(gui);
	}

	/// <summary>Keeps each change for Undo, a drag or a typed number once it is let go. Ctrl+Z and Ctrl+Y work too.</summary>
	private void FollowChanges(ImGui gui)
	{
		if (Testing || Input.GetMouseButton(0) || UiFocus.Typing(gui))
		{
			return;
		}

		_history.Follow();

		if (!Input.GetKey(KeyCode.LeftControl) && !Input.GetKey(KeyCode.RightControl))
		{
			return;
		}

		if (Input.GetKeyDown(KeyCode.Z))
		{
			_history.Undo();
		}

		if (Input.GetKeyDown(KeyCode.Y))
		{
			_history.Redo();
		}
	}

	private void DrawUndo(ImGui gui)
	{
		ImRect row = UiMetrics.ButtonRow(gui);

		if (UiWidgets.ActionButton(gui, UiWidgets.Column(gui, row, 0, 2), UiIcon.Undo, "Undo", Color.Style.Action.Skip,
			    _history.CanUndo))
		{
			_history.Undo();
		}

		if (UiWidgets.ActionButton(gui, UiWidgets.Column(gui, row, 1, 2), UiIcon.Redo, "Redo", Color.Style.Action.Skip,
			    _history.CanRedo))
		{
			_history.Redo();
		}
	}

	private static void DrawShowSimulate(ImGui gui)
	{
		HudSimulateWindow simulate = Plugin.Instance.Services.HudSimulate;

		if (simulate.Shown)
		{
			return;
		}

		if (!UiWidgets.IconButton(gui, UiMetrics.ButtonRow(gui), UiIcon.Lightning, "Show Simulate",
			    Color.Style.Action.Skip))
		{
			return;
		}

		simulate.Shown = true;
	}

	/// <summary>
	///     Green, under Reset All HUD: Close HUD Editor while a hunt runs, which goes on; else Go Back, to the ATH Menu
	///     or the loading window. A picked HUD window has Back of its own instead, so only one says back.
	/// </summary>
	private void DrawGoBack(ImGui gui)
	{
		if (Plugin.Instance.Services.HudPanel.Editing)
		{
			return;
		}

		if (_hunt != null)
		{
			DrawClose(gui);
			return;
		}

		string label = _backToMenu ? _toMenuLabel : _toLoadingLabel;

		if (!UiWidgets.IconButton(gui, UiMetrics.ButtonRow(gui), UiIcon.Back, label, Color.Style.Action.Resume))
		{
			return;
		}

		Finish();

		if (!_backToMenu)
		{
			return;
		}

		Plugin.Instance.Services.Menu.Visible = true;
	}

	private void DrawClose(ImGui gui)
	{
		if (!UiWidgets.IconButton(gui, UiMetrics.ButtonRow(gui), UiIcon.Exit, _closeLabel, Color.Style.Action.Resume))
		{
			return;
		}

		Finish();
	}

	/// <summary>A dash in the title bar left of the close button, styled like it, that folds the window and back.</summary>
	private void DrawTitleMinimize(ImGui gui, ImRect window)
	{
		if (!gui.WindowManager.TryGetDrawingWindowId(out uint id))
		{
			return;
		}

		float spacing = gui.Style.Layout.InnerSpacing;
		ImRect close = ImWindow.GetTitleBarRect(gui, window).WithPadding(spacing)
			.TakeRight(gui.GetRowHeight() - spacing).WithAspect(1f);
		ImRect button = new(close.X - close.W - spacing, close.Y, close.W, close.H);
		int order = (gui.WindowManager.GetWindowState(id).Order + 1) * _ordersPerWindow + _overTitleBar;
		bool clicked;

		gui.Canvas.PushOrder(order);
		gui.Canvas.PushNoClipRect();

		try
		{
			clicked = TitleButton(gui, button);
		}
		finally
		{
			gui.Canvas.PopClipRect();
			gui.Canvas.PopOrder();
		}

		if (!clicked)
		{
			return;
		}

		_minimized = !_minimized;
	}

	/// <summary>A button in the close button's style with a dash on it.</summary>
	private static bool TitleButton(ImGui gui, ImRect rect)
	{
		ImStyleButton style = gui.Style.Window.TitleBar.CloseButton;
		bool clicked = gui.Button(gui.GetNextControlId(), rect, style, out ImButtonState state);
		float half = rect.W * _dashShare * 0.5f;
		Vector2[] dash = [rect.Center + Vector2.left * half, rect.Center + Vector2.right * half];

		gui.Canvas.Line(dash, ImButton.GetStateFrontColor(style, state), false, rect.W * _dashThickness);

		return clicked;
	}

	/// <summary>All settings, and Done, which closes the window like its X.</summary>
	private void DrawExpand(ImGui gui)
	{
		ImRect row = UiMetrics.ButtonRow(gui);

		if (UiWidgets.IconButton(gui, UiWidgets.Column(gui, row, 0, 2), UiIcon.Sliders, "All Settings",
			    Color.Style.Action.Skip))
		{
			_minimized = false;
			return;
		}

		if (!UiWidgets.IconButton(gui, UiWidgets.Column(gui, row, 1, 2), UiIcon.Check, "Done", Color.Style.Action.Resume))
		{
			return;
		}

		Finish();
	}
}
