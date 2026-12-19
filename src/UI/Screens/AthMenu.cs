using System;
using System.Collections.Generic;
using System.Linq;
using AuthorTimeHunting.Commands;
using AuthorTimeHunting.Gamemodes;
using AuthorTimeHunting.Service;
using AuthorTimeHunting.States.Ath.StateMachine;
using AuthorTimeHunting.UI.Hud;
using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.UI.Views;
using AuthorTimeHunting.Util;
using BepInEx.Configuration;
using Imui.Controls;
using Imui.Core;
using Imui.Style;
using UnityEngine;
using ZeepkistClient;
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

	private const string _footer = "Escape closes this screen. /ath, or the ATH button in the top bar, reopens it.";

	private const string _endRunLabel = "End Run";

	/// <summary>The mode Quickstart, /ath start and the top bar start without asking.</summary>
	private const string _quickstartId = "normal";

	/// <summary>Normal and Classic, side by side in the first row of gamemode cards.</summary>
	private const int _mainModes = 2;

	/// <summary>The gamemode cards in the grid under the main ones, side by side.</summary>
	private const int _modeColumns = 4;

	/// <summary>How tall a gamemode card is, in button heights. Tall enough for its name and a tagline.</summary>
	private const float _modeCardRows = 2.2f;

	/// <summary>How much taller the row of main modes is than the grid under it.</summary>
	private const float _mainModeScale = 1.25f;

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
	private const float _panelBleed = 1.5f;

	/// <summary>How wide the status corner is at most, and how far it keeps from the screen's edge.</summary>
	private const float _statusWidth = 300f;

	/// <summary>
	///     Taller than the same five tiles in the run bar's drawer, which are sized to keep the
	///     drawer out of the way. Here they are the top row of a menu and have to weigh what a card
	///     weighs, or the five things a player came for read as a caption over the four they did not.
	/// </summary>
	private const float _runTileRows = 2.6f;

	/// <summary>The strip of run buttons, and the card row under it.</summary>
	private const int _sharedRowCount = 1;

	/// <summary>How long the reset button waits for the second click that makes it delete.</summary>
	private const float _resetConfirmSeconds = 4f;

	private const ImWindowFlag _windowFlags = ImWindowFlag.NoResizing | ImWindowFlag.NoMoving |
	                                          ImWindowFlag.NoTitleBar | ImWindowFlag.NoCloseButton;

	private readonly AthImage _background;

	private readonly PlaylistPicker _playlists = new();

	private IReadOnlyList<HistoryRow> _history = [];

	private bool _mouseOverWindow;

	private AthMenuPage _page;

	/// <summary>Until when a second click on the reset button deletes everything.</summary>
	private float _resetArmedUntil;

	public AthMenu(AthImage background)
	{
		_background = background;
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
		IGamemode main = registry.Resolve(_quickstartId);

		if (main != null)
		{
			registry.Selected = main;
		}

		Start();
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
		gui.Style.Window.ContentPadding.Bottom = top;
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
			_page = Parent();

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
	///     A dark panel behind the title, subtitle and rule only, so the heading reads on any part of the picture
	///     and the buttons under it stand on the picture itself.
	/// </summary>
	private static void DrawPanel(ImGui gui, ImRect screen)
	{
		float width = UiScreen.Width(screen);
		float margin = UiMetrics.Margin(gui);
		float bleed = margin * _panelBleed;
		float height = margin * 1.5f + HeadlineHeight(gui);

		ImRect panel = new(screen.X + (screen.W - width) * 0.5f - bleed, screen.Top - margin - height,
			width + bleed * 2f, height);

		gui.Canvas.Rect(panel, Color.Style.Surface.Panel, gui.Style.Window.Box.BorderRadius);
	}

	/// <summary>How tall <see cref="DrawHeadline" /> comes out: its three rows and the spacing after each.</summary>
	private static float HeadlineHeight(ImGui gui)
	{
		return gui.GetRowHeight() * (_titleSize * 1.6f + 1.5f + 1f) + gui.Style.Layout.Spacing * 4f;
	}

	/// <summary>Whether the backends are up, as a small panel in the bottom left corner beside the column.</summary>
	private static void DrawStatus(ImGui gui, ImRect screen)
	{
		HealthService health = Plugin.Instance.Services.Health;
		float margin = UiMetrics.Margin(gui);
		float row = gui.GetRowHeight();
		float width = Mathf.Min(_statusWidth, (screen.W - UiScreen.Width(screen)) * 0.5f - margin * 3f);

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

		gui.AddSpacing();

		return Back(gui, subtitle);
	}

	private string Subtitle()
	{
		return _page switch
		{
			AthMenuPage.Play => "Pre-Game Setup",
			AthMenuPage.History => "Challenge History",
			AthMenuPage.Settings => "Settings",
			AthMenuPage.Playlist => "Casual Playlist",
			_ => RootSubtitle()
		};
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
			case AthMenuPage.Settings:
				DrawSettings(gui);
				return;
			case AthMenuPage.Playlist:
				DrawPlaylists(gui);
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
		Spacer(gui, (gui.GetLayoutHeight() - GridHeight(gui) - FooterHeight(gui)) * 0.5f);

		ImRect first = TileRow(gui);

		if (UiWidgets.Card(gui, Tile(gui, first, 0), "Quickstart",
			    "An hour of random levels, straight away.", Color.Style.Action.Resume, true))
		{
			Quickstart();
		}

		if (UiWidgets.Card(gui, Tile(gui, first, 1), "Play",
			    "Pick the gamemode and what the run is worth first.", Color.Style.Action.Skip, true))
		{
			_page = AthMenuPage.Play;
		}

		DrawSharedTiles(gui);
		DrawFooter(gui);
	}

	/// <summary>The root page once a hunt is on: the run's own five buttons in place of Quickstart and Play.</summary>
	private void DrawRunRoot(ImGui gui, AthController run)
	{
		Spacer(gui, (gui.GetLayoutHeight() - RunGridHeight(gui) - FooterHeight(gui)) * 0.5f);

		DrawRunControls(gui, run);
		DrawSharedTiles(gui);
		DrawFooter(gui);
	}

	private static void DrawRunControls(ImGui gui, AthController run)
	{
		float height = RunStripHeight(gui);
		ImRect row = gui.AddLayoutRectWithSpacing(gui.GetLayoutWidth(), height);

		ControlPanel.Buttons(gui, ControlPanel.Centred(gui, row, height), run, RunHudView.ForFrame(run), _endRunLabel);
	}

	/// <summary>The three tiles that mean the same thing whether a hunt is on or not.</summary>
	private void DrawSharedTiles(ImGui gui)
	{
		ImRect row = TileRow(gui);

		if (UiWidgets.Card(gui, UiWidgets.Column(gui, row, 0, _sharedColumns), "History",
			    "Every hunt this machine has recorded.", Color.Style.Action.Restart, true))
		{
			OpenHistory();
		}

		if (UiWidgets.Card(gui, UiWidgets.Column(gui, row, 1, _sharedColumns), "Settings",
			    "What the mod draws and how loud it is.", Color.Style.Action.Restart, true))
		{
			_page = AthMenuPage.Settings;
		}

		if (UiWidgets.Card(gui, UiWidgets.Column(gui, row, 2, _sharedColumns), "Quit",
			    "Closes this menu. A running hunt keeps going.", Color.Style.Action.Stop, true))
		{
			Visible = false;
		}
	}

	private static void DrawFooter(ImGui gui)
	{
		Spacer(gui, gui.GetLayoutHeight() - FooterHeight(gui));

		UiText.Centre(gui, _footer, Color.Style.Text.Muted, UiMetrics.Row(gui, 1.4f), gui.Style.Layout.TextSize * 0.9f);
	}

	private void DrawPlay(ImGui gui)
	{
		DrawGamemode(gui);

		bool startable = Plugin.Instance.Services.RunOverlay.ActiveRun == null
		                 && Startable(Plugin.Instance.Services.Gamemodes.Selected);

		if (UiWidgets.IconButton(gui, UiMetrics.ButtonRow(gui), UiIcon.Play, "Start Hunt", Color.Style.Action.Resume,
			    startable))
		{
			Start();
		}
	}

	/// <summary>Casual needs a playlist to drive. Every other mode draws its own levels.</summary>
	private static bool Startable(IGamemode mode)
	{
		CasualGamemode casual = mode as CasualGamemode;

		return casual == null || casual.Playlist != null;
	}

	private void DrawPlaylists(ImGui gui)
	{
		if (!_playlists.Draw(gui))
		{
			return;
		}

		_page = AthMenuPage.Play;
	}

	/// <summary>
	///     The main mode on its own card in the middle, the others in a grid under it, then what the chosen one is
	///     and its settings.
	/// </summary>
	private void DrawGamemode(ImGui gui)
	{
		GamemodeRegistry registry = Plugin.Instance.Services.Gamemodes;

		UiWidgets.Heading(gui, UiMetrics.Row(gui, 0.85f), "GAMEMODE");

		ImRect main = gui.AddLayoutRectWithSpacing(gui.GetLayoutWidth(), ModeCardHeight(gui) * _mainModeScale);

		DrawModeRow(gui, registry, main, registry.All.Take(_mainModes).ToList(), _mainModes);
		DrawModeGrid(gui, registry, registry.All.Skip(_mainModes).ToList());

		UiText.Paragraph(gui, registry.Selected.Description, Color.Style.Text.Muted);
		gui.AddSpacing();

		switch (registry.Selected)
		{
			case CustomGamemode custom:
				DrawCustom(gui, custom);
				break;
			case CasualGamemode casual:
				DrawCasual(gui, casual);
				break;
		}
	}

	private static void DrawModeGrid(ImGui gui, GamemodeRegistry registry, List<IGamemode> modes)
	{
		for (int first = 0; first < modes.Count; first += _modeColumns)
		{
			ImRect row = gui.AddLayoutRectWithSpacing(gui.GetLayoutWidth(), ModeCardHeight(gui));

			DrawModeRow(gui, registry, row, modes.Skip(first).Take(_modeColumns).ToList(), _modeColumns);
		}
	}

	private static void DrawModeRow(ImGui gui, GamemodeRegistry registry, ImRect row, List<IGamemode> modes,
		int columns)
	{
		for (int column = 0; column < modes.Count; column++)
		{
			DrawModeCard(gui, registry, UiWidgets.Column(gui, row, column, columns), modes[column]);
		}
	}

	private static void DrawModeCard(ImGui gui, GamemodeRegistry registry, ImRect rect, IGamemode mode)
	{
		bool chosen = ReferenceEquals(mode, registry.Selected);

		if (!UiWidgets.ModeCard(gui, rect, (square, colour) => DrawModeSymbol(gui, square, colour, mode),
			    mode.DisplayName, mode.Tagline, Color.Style.Action.Skip, chosen))
		{
			return;
		}

		registry.Selected = mode;
	}

	/// <summary>The mode's icon, or for a mode without one, the medal it hunts.</summary>
	private static void DrawModeSymbol(ImGui gui, ImRect square, Color32 colour, IGamemode mode)
	{
		if (mode.Icon != UiIcon.None)
		{
			UiIcons.Draw(gui, square, mode.Icon, colour);
			return;
		}

		UiWidgets.Medal(gui, square, Plugin.Instance.Services.Medals.Of(mode.CreateSettings().Goal), colour);
	}

	private static void DrawCustom(ImGui gui, CustomGamemode custom)
	{
		UiWidgets.Heading(gui, UiMetrics.Row(gui, 0.85f), "CUSTOM RULES");
		custom.DurationMinutes = Number(gui, "Duration (minutes)", custom.DurationMinutes, 5, 5, 240);
		custom.PenaltySeconds = Number(gui, "Penalty per Skip (seconds)", custom.PenaltySeconds, 15, 0, 1800);
		custom.FreeSkips = Number(gui, "Free Skips", custom.FreeSkips, 1, 0, 10);
		gui.AddSpacing();
	}

	/// <summary>
	///     The playlist first, which the hunt cannot start without. The clock is off by default; turned on, it brings
	///     the same rules Custom has.
	/// </summary>
	private void DrawCasual(ImGui gui, CasualGamemode casual)
	{
		UiWidgets.Heading(gui, UiMetrics.Row(gui, 0.85f), "CASUAL RULES");
		casual.Playlist = _playlists.Picked();
		DrawPlaylistButton(gui, casual.Playlist);
		casual.Clock = Toggle(gui, "Clock", casual.Clock);

		if (!casual.Clock)
		{
			gui.AddSpacing();
			return;
		}

		casual.DurationMinutes = Number(gui, "Duration (minutes)", casual.DurationMinutes, 5, 5, 240);
		casual.PenaltySeconds = Number(gui, "Penalty per Skip (seconds)", casual.PenaltySeconds, 15, 0, 1800);
		casual.FreeSkips = Number(gui, "Free Skips", casual.FreeSkips, 1, 0, 10);
		gui.AddSpacing();
	}

	/// <summary>Which playlist the hunt drives, as a button that opens the page to pick another.</summary>
	private void DrawPlaylistButton(ImGui gui, PlaylistSaveJSON playlist)
	{
		if (!UiWidgets.IconButton(gui, UiMetrics.ButtonRow(gui), UiIcon.Playlist, PlaylistLabel(playlist),
			    Color.Style.Action.Skip))
		{
			return;
		}

		_playlists.Open();
		_page = AthMenuPage.Playlist;
	}

	private static string PlaylistLabel(PlaylistSaveJSON playlist)
	{
		if (playlist == null)
		{
			return "Pick a playlist";
		}

		return $"Playlist: {playlist.name} ({playlist.levels.Count} levels)";
	}

	private void DrawHistory(ImGui gui)
	{
		if (_history.Count == 0)
		{
			UiText.Left(gui, "No runs recorded yet.", Color.Style.Text.Muted, UiMetrics.Row(gui, 1f));

			return;
		}

		HistoryTable.Header(gui);
		DrawHistoryRows(gui);
	}

	private void DrawHistoryRows(ImGui gui)
	{
		foreach (HistoryRow record in _history)
		{
			if (!HistoryTable.Row(gui, record, Plugin.Instance.Services.Medals))
			{
				continue;
			}

			Plugin.Instance.Services.Results.Show(RunReportView.FromRecord(record.Record), true);
		}
	}

	/// <summary>Every entry of the plugin's config, grouped and named the way the game's mod settings show them.</summary>
	private void DrawSettings(ImGui gui)
	{
		PluginConfig config = Plugin.Instance.MyConfig;

		UiWidgets.Heading(gui, UiMetrics.Row(gui, 0.85f), "GENERAL");
		Toggle(gui, "ATH enabled", config.Enabled);
		UiText.Paragraph(gui, "Turned off, ATH is gone until you turn it on again in File > Settings.",
			Color.Style.Text.Muted);
		Toggle(gui, "Quick Reset", config.QuickReset);
		UiText.Paragraph(gui, "After an author time, respawn for the next level. Grind This Level keeps it.",
			Color.Style.Text.Muted);

		gui.AddSpacing();
		UiWidgets.Heading(gui, UiMetrics.Row(gui, 0.85f), "START LIGHTS");
		Toggle(gui, "Start Lights", config.StartLights);
		Number(gui, "Pitch (semitones)", config.StartLightPitch, 1, -12, 12);
		Number(gui, "Go Step (semitones)", config.StartLightGoStep, 1, 0, 24);

		gui.AddSpacing();
		UiWidgets.Heading(gui, UiMetrics.Row(gui, 0.85f), "SOUND");
		Toggle(gui, "Sounds", config.Sounds);
		Number(gui, "Volume (%)", config.SoundVolume, 5, 0, 100);

		gui.AddSpacing();
		UiWidgets.Heading(gui, UiMetrics.Row(gui, 0.85f), "RACE TIMER");
		Toggle(gui, "Checkpoint Splits", config.Splits);
		Toggle(gui, "Medals in the Leaderboard", config.LeaderboardMedals);

		gui.AddSpacing();
		UiWidgets.Heading(gui, UiMetrics.Row(gui, 0.85f), "HUD");
		RunBarPicker.Draw(gui, config);
		Number(gui, "Run Bar Offset X", config.RunBarOffsetX, 5, -500, 500);
		Number(gui, "Run Bar Offset Y", config.RunBarOffsetY, 5, -500, 500);
		Number(gui, "Run Bar Opacity (%)", config.RunBarOpacity, 5, 0, 100);
		Number(gui, "Level Card Opacity (%)", config.LevelCardOpacity, 5, 0, 100);

		gui.AddSpacing();
		UiWidgets.Heading(gui, UiMetrics.Row(gui, 0.85f), "MISC");
		Toggle(gui, "Save Playlist on Run End", config.SavePlaylistOnRunEnd);

		gui.AddSpacing();
		UiWidgets.Heading(gui, UiMetrics.Row(gui, 0.85f), "BACKEND");
		Url(gui, "GraphQL URL", config.GraphQlUrl);
		Url(gui, "GTR URL", config.GtrUrl);

		gui.AddSpacing();
		DrawReset(gui);

		gui.AddSpacing();
		DrawHelpButtons(gui);
	}

	/// <summary>Deletes every recorded run. The first click only arms it; the second, within a few seconds, deletes.</summary>
	private void DrawReset(ImGui gui)
	{
		UiWidgets.Heading(gui, UiMetrics.Row(gui, 0.85f), "PROGRESS");

		bool armed = Time.unscaledTime < _resetArmedUntil;
		string label = armed ? "Click again to delete every run" : "Reset All Progress";

		if (!UiWidgets.IconButton(gui, UiMetrics.ButtonRow(gui), UiIcon.Warning, label, Color.Style.Action.Stop))
		{
			return;
		}

		if (!armed)
		{
			_resetArmedUntil = Time.unscaledTime + _resetConfirmSeconds;

			return;
		}

		_resetArmedUntil = 0f;
		Plugin.Instance.Services.History.Clear();
		OpenHistory();
		FrogNotification.Info("Every run deleted - a fresh start");
	}

	private static void DrawHelpButtons(ImGui gui)
	{
		ImRect row = UiMetrics.ButtonRow(gui);

		if (UiWidgets.IconButton(gui, UiWidgets.Column(gui, row, 0, 2), UiIcon.Info, "What is ATH?",
			    Color.Style.Action.Restart))
		{
			Plugin.Instance.Services.Welcome.Visible = true;
		}

		if (UiWidgets.IconButton(gui, UiWidgets.Column(gui, row, 1, 2), UiIcon.Info, "How do I use it?",
			    Color.Style.Action.Restart))
		{
			Plugin.Instance.Services.Help.Visible = true;
		}
	}

	private void OpenHistory()
	{
		_history = RunReportView.HistoryOnly(ZeepkistNetwork.LocalPlayer?.Username,
			Plugin.Instance.Services.History.Records).History;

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

		if (!UiWidgets.IconButton(gui, rect, UiIcon.Restart, "Back", Color.Style.Action.Restart))
		{
			return false;
		}

		_page = Parent();

		return true;
	}

	/// <summary>Where Back leads: the playlist page belongs to Play, every other page to the start.</summary>
	private AthMenuPage Parent()
	{
		return _page == AthMenuPage.Playlist ? AthMenuPage.Play : AthMenuPage.Root;
	}

	private static void Toggle(ImGui gui, string label, ConfigEntry<bool> entry)
	{
		bool value = Toggle(gui, label, entry.Value);

		if (value == entry.Value)
		{
			return;
		}

		entry.Value = value;
	}

	/// <summary>A checkbox. With the controller, A flips it.</summary>
	private static bool Toggle(ImGui gui, string label, bool value)
	{
		ImRect row = UiMetrics.Row(gui, 1.1f);
		uint id = gui.GetNextControlId();

		UiFocus.Register(id, row);
		gui.Checkbox(ref value, label.AsSpan(), row);

		return UiFocus.Accepted(id) ? !value : value;
	}

	private static void Url(ImGui gui, string label, ConfigEntry<string> entry)
	{
		ImRect row = UiMetrics.ButtonRow(gui);
		ImRect labelRect = row.TakeLeft(UiMetrics.LabelWidth(row.W), out ImRect valueRect);

		UiText.Left(gui, label, Color.Style.Text.Muted, labelRect);

		string value = entry.Value;

		if (gui.TextEdit(ref value, valueRect, false))
		{
			entry.Value = value;
		}
	}

	private static void Number(ImGui gui, string label, ConfigEntry<int> entry, int step, int min, int max)
	{
		int value = Number(gui, label, entry.Value, step, min, max);

		if (value == entry.Value)
		{
			return;
		}

		entry.Value = value;
	}

	/// <summary>A label and a number field. With the controller, left and right step the number.</summary>
	private static int Number(ImGui gui, string label, int value, int step, int min, int max)
	{
		ImRect row = UiMetrics.ButtonRow(gui);
		ImRect labelRect = row.TakeLeft(UiMetrics.LabelWidth(row.W), out ImRect valueRect);
		uint id = gui.GetNextControlId();

		UiFocus.Register(id, row);
		UiText.Left(gui, label, Color.Style.Text.Muted, labelRect);
		ImNumericEdit.NumericEdit(gui, ref value, valueRect, "0".AsSpan(), step, min, max);

		return Mathf.Clamp(value + UiFocus.Nudge(id) * step, min, max);
	}

	private static ImRect Tile(ImGui gui, ImRect row, int column)
	{
		return UiWidgets.Column(gui, row, column, _tileColumns);
	}

	private static float ModeCardHeight(ImGui gui)
	{
		return UiMetrics.ButtonHeight(gui) * _modeCardRows;
	}

	private static ImRect TileRow(ImGui gui)
	{
		return gui.AddLayoutRectWithSpacing(gui.GetLayoutWidth(), TileHeight(gui));
	}

	private static float TileHeight(ImGui gui)
	{
		return gui.GetRowHeight() * _tileRows;
	}

	private static float GridHeight(ImGui gui)
	{
		return (TileHeight(gui) + gui.Style.Layout.Spacing) * _tileRowCount;
	}

	private static float RunStripHeight(ImGui gui)
	{
		return gui.GetRowHeight() * _runTileRows;
	}

	private static float RunGridHeight(ImGui gui)
	{
		float spacing = gui.Style.Layout.Spacing;

		return RunStripHeight(gui) + spacing + (TileHeight(gui) + spacing) * _sharedRowCount;
	}

	private static float FooterHeight(ImGui gui)
	{
		return gui.GetRowHeight() * 2.4f;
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
