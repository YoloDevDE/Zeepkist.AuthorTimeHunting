using System;
using AuthorTimeHunting.Commands;
using AuthorTimeHunting.Gamemodes;
using AuthorTimeHunting.Service;
using AuthorTimeHunting.States.Ath.StateMachine;
using AuthorTimeHunting.UI.Hud;
using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.UI.Views;
using AuthorTimeHunting.Util;
using Imui.Controls;
using Imui.Core;
using Imui.Style;
using UnityEngine;
using ZeepSDK.UI;
using Logger = AuthorTimeHunting.Util.Logger;

namespace AuthorTimeHunting.UI.Screens;

/// <summary>
///     The mod's front door: what /ath opens. One fullscreen window with pages.
///     No page opens a scrollable of its own - Imui's would land on top of the header.
/// </summary>
public class AthMenu : IZeepGUIDrawer
{
	private const string _windowTitle = "Author Time Hunting";

	private const string _title = "AUTHOR TIME HUNTING";

	private const string _endRunLabel = "End Run";

	/// <summary>The mode Quickstart, /ath start and the top bar start without asking.</summary>
	private const string _quickstartId = "normal";

	/// <summary>The gamemode cards in the grid under the main ones, side by side.</summary>
	private const int _modeColumns = 4;

	private const float _titleSize = 2f;

	/// <summary>
	///     Tall enough for a title line, a rule and two lines of caption. Under that the caption
	///     loses its second line to an ellipsis, which is where "and where this" came from.
	/// </summary>
	private const float _tileRows = 4.4f;

	private const int _tileColumns = 2;
	private const int _tileRowCount = 2;

	/// <summary>History, Settings and Quit share one row.</summary>
	private const int _sharedColumns = 3;

	/// <summary>How far the dark panel behind the column reaches past it, so the words never sit on its edge.</summary>
	private const float _panelBleed = 3f;

	/// <summary>How wide the status corner is at most. It keeps a margin from the screen's edge and from the panel.</summary>
	private const float _statusWidth = 380f;

	/// <summary>
	///     Taller than the same five tiles in the run bar's drawer, which are sized to keep the
	///     drawer out of the way. Here they are the top row of a menu and have to weigh what a card
	///     weighs, or the five things a player came for read as a caption over the four they did not.
	/// </summary>
	private const float _runTileRows = 2.6f;

	/// <summary>The strip of run buttons, and the card row under it.</summary>
	private const int _sharedRowCount = 1;

	private const ImWindowFlag _windowFlags = ImWindowFlag.NoResizing | ImWindowFlag.NoMoving |
	                                          ImWindowFlag.NoTitleBar | ImWindowFlag.NoCloseButton;

	private readonly AthImage _background;

	private readonly HistoryPage _history = new();

	private readonly PlayPage _play = new(_modeColumns);

	/// <summary>The menu's own recap, apart from the one the Mini Menu draws over the race.</summary>
	private readonly ResultsScreen _recap;

	private readonly SettingsPage _settings = new();

	private bool _mouseOverWindow;

	private AthMenuPage _page;

	public AthMenu(AthImage background, ResultsScreen recap)
	{
		_background = background;
		_recap = recap;
	}

	public bool Visible
	{
		get;
		set
		{
			bool wasVisible = field;
			field = value;

			if (value && !wasVisible)
			{
				_page = AthMenuPage.Root;
				_play.Reset();
				UiFocus.Reset();
				Plugin.Instance.Services.LevelSummary.Hide();
				Plugin.Instance.Services.Health.Refresh();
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

		if (Input.GetKeyDown(KeyCode.Escape))
		{
			Visible = false;

			return;
		}

		try
		{
			Draw(gui);
		}
		catch (Exception e)
		{
			Logger.LogError($"AthMenu: Draw failed, closing it: {e.Message}\n{e.StackTrace}");
			Visible = false;
		}
	}

	public void Toggle()
	{
		Visible = !Visible;
	}

	public void Quickstart()
	{
		GamemodeRegistry registry = Plugin.Instance.Services.Gamemodes;
		Gamemode main = registry.Resolve(_quickstartId);

		if (main != null)
		{
			registry.Pick(main);
		}

		Start();
	}

	/// <summary>Opens the menu straight on its Play page.</summary>
	public void ShowPlay()
	{
		Visible = true;
		_page = AthMenuPage.Play;
	}

	/// <summary>Opens the menu straight on its History page.</summary>
	public void ShowHistory()
	{
		Visible = true;
		OpenHistory();
	}

	private void Draw(ImGui gui)
	{
		ImRect screen = UiScreen.Full(gui);
		ImStyleWindow previous = gui.Style.Window;

		Fullscreen(gui, screen);

		try
		{
			DrawWindow(gui, screen);
		}
		finally
		{
			gui.Style.Window = previous;
		}
	}

	/// <summary>
	///     Turns the window into the screen: no border, no rounded corners, and side padding wide
	///     enough to leave a centered column in the middle.
	/// </summary>
	private static void Fullscreen(ImGui gui, ImRect screen)
	{
		float side = (screen.W - UiScreen.Width(screen)) * 0.5f;
		float top = UiMetrics.Margin(gui) * 2f;

		gui.Style.Window.Box.BackColor = Color.clear;
		gui.Style.Window.Box.BorderThickness = 0f;
		gui.Style.Window.Box.BorderRadius = 0f;
		gui.Style.Window.ContentPadding.Left = side;
		gui.Style.Window.ContentPadding.Right = side;
		gui.Style.Window.ContentPadding.Top = top;
		gui.Style.Window.ContentPadding.Bottom = top + ButtonHints.Height(gui);
	}

	private void DrawWindow(ImGui gui, ImRect screen)
	{
		bool open = true;

		if (!gui.BeginWindow(_windowTitle, ref open, ref _mouseOverWindow, screen, _windowFlags))
		{
			return;
		}

		ResultsScreen results = Plugin.Instance.Services.Results;

		UiFocus.Begin(gui, !results.Visible);

		try
		{
			Cancel(results);
			DrawContent(gui, screen);
			UiScroll.Wheel(gui, screen);
			ButtonHints.Draw(gui, screen, results.Visible, _page == AthMenuPage.Root);
		}
		finally
		{
			UiFocus.End(gui);
			gui.EndWindow();
		}
	}

	/// <summary>B: closes the recap opened from History, else goes back a page, else closes the menu.</summary>
	private void Cancel(ResultsScreen results)
	{
		if (!UiFocus.Cancelled)
		{
			return;
		}

		if (results.Visible)
		{
			results.Close();

			return;
		}

		if (_page != AthMenuPage.Root)
		{
			GoBack();

			return;
		}

		Visible = false;
	}

	private void DrawContent(ImGui gui, ImRect screen)
	{
		UiScreen.Picture(gui, screen, _background.Texture);
		DrawPanel(gui, screen);
		DrawStatus(gui, screen);

		if (DrawHeadline(gui))
		{
			return;
		}

		DrawPage(gui);
	}

	/// <summary>
	///     A dark panel behind the whole column, top to bottom, so every word on it reads on any part of the picture.
	///     The picture still shows at both sides.
	/// </summary>
	private static void DrawPanel(ImGui gui, ImRect screen)
	{
		float width = UiScreen.Width(screen);
		float bleed = UiMetrics.Gap(gui) * _panelBleed;

		ImRect panel = new(screen.X + (screen.W - width) * 0.5f - bleed, screen.Y, width + bleed * 2f, screen.H);

		gui.Canvas.Rect(panel, Color.Style.Surface.Backdrop);
	}

	/// <summary>Whether the backends are up, as a small panel in the bottom left corner beside the column.</summary>
	private static void DrawStatus(ImGui gui, ImRect screen)
	{
		HealthService health = Plugin.Instance.Services.Health;
		float margin = UiMetrics.Gap(gui);
		float row = gui.GetRowHeight();
		float width = Mathf.Min(_statusWidth, (screen.W - UiScreen.Width(screen)) * 0.5f - margin * (2f + _panelBleed));

		if (width <= 0f)
		{
			return;
		}

		ImRect box = new(screen.X + margin, screen.Y + margin, width, row * 3f + margin * 2f);
		ImRect lines = box.WithPadding(margin);

		gui.Canvas.Rect(box, Color.Style.Surface.Panel, gui.Style.Window.Box.BorderRadius);
		UiWidgets.Heading(gui, new ImRect(lines.X, lines.Y + row * 2f, lines.W, row), StatusHeading(health));
		DrawHealth(gui, new ImRect(lines.X, lines.Y + row, lines.W, row), health.GraphQl);
		DrawHealth(gui, new ImRect(lines.X, lines.Y, lines.W, row), health.Gtr);
	}

	private static string StatusHeading(HealthService health)
	{
		return health.IsChecking ? "STATUS - CHECKING" : "STATUS";
	}

	/// <summary>One backend: a dot in its state's color, its name, and the verdict at the right edge.</summary>
	private static void DrawHealth(ImGui gui, ImRect row, HealthStatus status)
	{
		Color32 colour = HealthColour(status);
		ImRect dot = row.TakeLeft(row.H * 0.6f, gui.Style.Layout.InnerSpacing, out ImRect text);

		gui.Canvas.Circle(dot.Center, dot.W * 0.3f, colour);
		UiText.Left(gui, status.Name, UiText.Default(gui), text);
		UiText.Right(gui, status.Verdict, colour, text, gui.Style.Layout.TextSize);
	}

	private static Color32 HealthColour(HealthStatus status)
	{
		if (!status.Checked)
		{
			return Color.Style.Text.Muted;
		}

		return status.IsUp ? Color.Style.Status.Good : Color.Style.Status.Danger;
	}

	/// <summary>
	///     The title band, and the Back button parked beside the subtitle, where the wide title cannot run under it.
	///     Back lives up here rather than as a row of its own because a full-width button above a page reads as part
	///     of the page.
	/// </summary>
	/// <returns>True when Back was pressed, which leaves nothing under the band worth drawing.</returns>
	private bool DrawHeadline(ImGui gui)
	{
		float text = gui.Style.Layout.TextSize;
		ImRect band = UiMetrics.Row(gui, _titleSize * 1.6f);

		UiText.Centre(gui, UiScreen.Spaced(_title), Color.Zeepkist.Medal.AuthorText, band, text * _titleSize);
		ImRect subtitle = UiMetrics.Row(gui, 1.5f);

		UiText.Centre(gui, Subtitle(), Color.Style.Text.Muted, subtitle, text * 1.05f);
		UiScreen.Rule(gui, UiMetrics.Row(gui, 1f), Color.Zeepkist.Medal.Author);
		gui.AddSpacing(UiMetrics.Gap(gui));

		return Back(gui, subtitle);
	}

	private string Subtitle()
	{
		return _page switch
		{
			AthMenuPage.Play => PlaySubtitle(),
			AthMenuPage.History => "Challenge History",
			AthMenuPage.Recap => "Run Recap",
			AthMenuPage.Settings => "Settings",
			_ => RootSubtitle()
		};
	}

	private string PlaySubtitle()
	{
		if (_play.PickingPlaylist)
		{
			return "Pick a Playlist";
		}

		return _play.Customizing ? "Pre-Game Setup" : "Play Games";
	}

	private static string RootSubtitle()
	{
		if (Plugin.Instance.Services.RunOverlay.ActiveRun != null)
		{
			return "A hunt is running.";
		}

		return "Beat the author's time. Then do it again, until the hour is gone.";
	}

	private void DrawPage(ImGui gui)
	{
		switch (_page)
		{
			case AthMenuPage.Play:
				DrawPlay(gui);
				return;
			case AthMenuPage.History:
				DrawHistory(gui);
				return;
			case AthMenuPage.Recap:
				DrawRecap(gui);
				return;
			case AthMenuPage.Settings:
				DrawSettings(gui);
				return;
			default:
				DrawRoot(gui);
				return;
		}
	}

	private void DrawRoot(ImGui gui)
	{
		AthController run = Plugin.Instance.Services.RunOverlay.ActiveRun;

		if (run != null)
		{
			DrawRunRoot(gui, run);

			return;
		}

		DrawIdleRoot(gui);
	}

	/// <summary>
	///     Six tiles in two columns, sitting in the middle of whatever height is left, with the
	///     line about /ath at the bottom of it.
	/// </summary>
	private void DrawIdleRoot(ImGui gui)
	{
		Spacer(gui, (gui.GetLayoutHeight() - GridHeight(gui)) * 0.5f);

		ImRect first = UiMetrics.CardRow(gui, TileHeight(gui));

		if (UiWidgets.PrimaryCard(gui, UiWidgets.CardColumn(gui, first, 0, _tileColumns), UiIcon.Play, "Quickstart",
			    "An hour of random levels, straight away.", Color.Style.Action.Resume))
		{
			Quickstart();
		}

		if (UiWidgets.Card(gui, UiWidgets.CardColumn(gui, first, 1, _tileColumns), UiIcon.Flag, "Play",
			    "Pick the gamemode and what the run is worth first.", Color.Style.Action.Skip, true))
		{
			_page = AthMenuPage.Play;
		}

		DrawSharedTiles(gui);
	}

	/// <summary>The root page once a hunt is on: the run's own five buttons in place of Quickstart and Play.</summary>
	private void DrawRunRoot(ImGui gui, AthController run)
	{
		Spacer(gui, (gui.GetLayoutHeight() - RunGridHeight(gui)) * 0.5f);

		DrawRunControls(gui, run);
		DrawSharedTiles(gui);
	}

	private static void DrawRunControls(ImGui gui, AthController run)
	{
		float height = RunStripHeight(gui);
		ImRect row = UiMetrics.CardRow(gui, height);

		ControlPanel.Buttons(gui, ControlPanel.Centred(gui, row, height), run, RunHudView.ForFrame(run), _endRunLabel);
	}

	/// <summary>The three tiles that mean the same thing whether a hunt is on or not.</summary>
	private void DrawSharedTiles(ImGui gui)
	{
		ImRect row = UiMetrics.CardRow(gui, TileHeight(gui));

		if (UiWidgets.Card(gui, UiWidgets.CardColumn(gui, row, 0, _sharedColumns), UiIcon.Hourglass,
			    "History", "Every hunt this machine has recorded.", Color.Style.Action.Restart, true))
		{
			OpenHistory();
		}

		if (UiWidgets.Card(gui, UiWidgets.CardColumn(gui, row, 1, _sharedColumns), UiIcon.Gear,
			    "Settings", "What the mod draws and how loud it is.", Color.Style.Action.Restart, true))
		{
			_page = AthMenuPage.Settings;
		}

		if (UiWidgets.Card(gui, UiWidgets.CardColumn(gui, row, 2, _sharedColumns), UiIcon.Exit,
			    "Quit", "Closes this menu. A running hunt keeps going.", Color.Style.Action.Stop, true))
		{
			Visible = false;
		}
	}

	private void DrawPlay(ImGui gui)
	{
		if (!_play.Draw(gui))
		{
			return;
		}

		Visible = false;
		_play.Start();
	}

	private void DrawHistory(ImGui gui)
	{
		RunReportView picked = _history.Draw(gui);

		if (picked == null)
		{
			return;
		}

		_recap.ActiveRun = Plugin.Instance.Services.RunOverlay.ActiveRun;
		_recap.Show(picked, false);
		_page = AthMenuPage.Recap;
	}

	/// <summary>A past run's recap. Its Play Level closes the recap to load the level, and the menu with it.</summary>
	private void DrawRecap(ImGui gui)
	{
		_recap.Draw(gui);

		if (_recap.Visible)
		{
			return;
		}

		Visible = false;
	}

	private void DrawSettings(ImGui gui)
	{
		if (!_settings.Draw(gui))
		{
			return;
		}

		OpenHistory();
	}

	private void OpenHistory()
	{
		_history.Refresh();
		_page = AthMenuPage.History;
	}

	private void Start()
	{
		Visible = false;
		AthRequests.Start();
	}

	private bool Back(ImGui gui, ImRect band)
	{
		if (_page == AthMenuPage.Root)
		{
			return false;
		}

		float height = UiMetrics.ButtonHeight(gui);
		ImRect rect = new(band.X, band.Y + (band.H - height) * 0.5f, height * 3.6f, height);

		if (!UiWidgets.IconButton(gui, rect, UiIcon.Back, "Back", Color.Style.Action.Restart))
		{
			return false;
		}

		GoBack();

		return true;
	}

	/// <summary>
	///     Where Back leads: on the Play page from the playlists or the setup a step back, from a recap to History,
	///     from every other page to the start.
	/// </summary>
	private void GoBack()
	{
		if (_page == AthMenuPage.Play && _play.CanGoBack)
		{
			_play.GoBack();

			return;
		}

		if (_page == AthMenuPage.Recap)
		{
			_recap.Close();
			_page = AthMenuPage.History;

			return;
		}

		_page = AthMenuPage.Root;
	}


	private static float TileHeight(ImGui gui)
	{
		return gui.GetRowHeight() * _tileRows;
	}

	private static float GridHeight(ImGui gui)
	{
		return (TileHeight(gui) + UiMetrics.Gap(gui)) * _tileRowCount;
	}

	private static float RunStripHeight(ImGui gui)
	{
		return gui.GetRowHeight() * _runTileRows;
	}

	private static float RunGridHeight(ImGui gui)
	{
		float gap = UiMetrics.Gap(gui);

		return RunStripHeight(gui) + gap + (TileHeight(gui) + gap) * _sharedRowCount;
	}

	private static void Spacer(ImGui gui, float height)
	{
		if (height <= 0f)
		{
			return;
		}

		gui.AddLayoutRect(gui.GetLayoutWidth(), height);
	}
}
