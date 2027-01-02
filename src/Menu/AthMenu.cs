using System;
using System.Collections.Generic;
using AuthorTimeHunting.Commands;
using AuthorTimeHunting.Gamemodes;
using AuthorTimeHunting.History;
using AuthorTimeHunting.Recap;
using AuthorTimeHunting.RunBar;
using AuthorTimeHunting.Service;
using AuthorTimeHunting.States;
using AuthorTimeHunting.Trophies;
using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.Util;
using Imui.Controls;
using Imui.Core;
using Imui.Style;
using UnityEngine;
using ZeepSDK.UI;
using Logger = AuthorTimeHunting.Util.Logger;

namespace AuthorTimeHunting.Menu;

/// <summary>
///     The mod's front door: what /ath opens. A console game's menu in columns over most of the screen: the rail of
///     pages on the left, the page under it to the right, the player bar and the button hints at the bottom.
///     No page opens a scrollable of its own - Imui's would land on top of the header.
/// </summary>
public class AthMenu : IZeepGUIDrawer
{
	private const string _windowTitle = "Author Time Hunting";

	private const string _title = "AUTHOR TIME HUNTING";

	private const string _endRunLabel = "End Hunt";

	/// <summary>The mode Quickstart, /ath start and the menu bar start without asking.</summary>
	private const string _quickstartId = "normal";

	/// <summary>The cards side by side in a row of the Play page's setup.</summary>
	private const int _modeColumns = 4;

	private const float _titleSize = 2f;

	/// <summary>Who made the mod, named after the title.</summary>
	private const string _author = "Hi Im Yolo";

	private const float _bylineSize = 1.2f;

	private const string _menuBarWarning = "Recommended: put ZeepSDK's menu bar on a key - F3, like in Trackmania. " +
	                                       "Mod settings > ZeepSDK > Toggle Menu Bar Key.";

	/// <summary>How tall the line under the version is while it warns, in rows, and how big its text is.</summary>
	private const float _warningRows = 1f;

	private const float _warningSize = 0.85f;

	private const string _setKeyLabel = "Set to F3?";

	/// <summary>How much of the menu's width the rail of pages takes.</summary>
	private const float _railShare = 0.17f;

	/// <summary>What stands between two steps of the path over a page, and how big the path is.</summary>
	private const string _pathStep = "  /  ";

	private const float _pathSize = 1.15f;

	/// <summary>How big the X at the top right is, in buttons.</summary>
	private const float _crossSize = 1.3f;

	/// <summary>How tall a row of the rail is, in rows.</summary>
	private const float _railRows = 1.6f;

	/// <summary>The room between Resume Run and the rows under it, in rows, so it stands apart.</summary>
	private const float _resumeGap = 1f;

	/// <summary>How much of the page's width the card that describes a row of the rail takes.</summary>
	private const float _islandShare = 0.42f;

	/// <summary>
	///     Taller than the same five tiles in the run bar's drawer, which are sized to keep the
	///     drawer out of the way. Here they are the whole page.
	/// </summary>
	private const float _runTileRows = 2.6f;

	private const ImWindowFlag _windowFlags = ImWindowFlag.NoResizing | ImWindowFlag.NoMoving |
	                                          ImWindowFlag.NoTitleBar | ImWindowFlag.NoCloseButton;

	/// <summary>Hi Im Yolo's own color, #00f8ad.</summary>
	private static readonly Color32 _authorColor = new(0, 248, 173, 255);

	/// <summary>The rows of the rail, top down.</summary>
	private static readonly AthMenuPage[] _railPages =
	[
		AthMenuPage.Root, AthMenuPage.Play, AthMenuPage.History, AthMenuPage.Trophies, AthMenuPage.HudEditor,
		AthMenuPage.Settings, AthMenuPage.Credits, AthMenuPage.Exit,
	];

	/// <summary>The rows under Resume Run while a hunt runs: no new hunt to start, and Resume Run closes the menu.</summary>
	private static readonly AthMenuPage[] _runRailPages =
	[
		AthMenuPage.Root, AthMenuPage.History, AthMenuPage.Trophies, AthMenuPage.HudEditor, AthMenuPage.Settings,
		AthMenuPage.Credits, AthMenuPage.Exit,
	];

	private readonly AthImage _background;

	private readonly HistoryColumns _history = new();

	/// <summary>The menu fades in as it opens.</summary>
	private readonly UiFadeIn _opening = new(0f);

	/// <summary>A page or a card slides in as it comes on screen.</summary>
	private readonly UiSlideIn _paging = new();

	private readonly AthImage _pattern;

	private readonly PlayPage _play = new(_modeColumns);

	/// <summary>The cards that describe the rows of the rail, by the row's name, made on first sight.</summary>
	private readonly Dictionary<string, ModeDetail> _railDetails = new();

	/// <summary>A run's recap: one picked in History, or the one just over.</summary>
	private readonly RecapColumns _recap;

	private readonly SettingsPage _settings = new();

	private readonly TrophyPage _trophies = new();

	/// <summary>The row of the rail was pressed: its page is on screen and holds the menu, not its card.</summary>
	private bool _entered;

	/// <summary>A page was just entered: the next frame puts the focus on its first widget.</summary>
	private bool _focusPage;

	private bool _mouseOverWindow;

	private AthMenuPage _page;

	/// <summary>A row of the rail was pointed at or pressed since the menu opened. Until then none is selected.</summary>
	private bool _picked;

	/// <summary>B left the page: the next frame puts the focus back on the page's row of the rail.</summary>
	private bool _refocusRail;

	/// <summary>The <see cref="Depth" /> of the page on screen last frame, so the way back slides in from the other side.</summary>
	private int _shownDepth;

	/// <summary>The page or card on screen last frame, so a new one slides in.</summary>
	private string _shownPage;

	public AthMenu(AthImage background, AthImage pattern, ResultsScreen recap)
	{
		_background = background;
		_pattern = pattern;
		_recap = new RecapColumns(recap);
	}

	public bool Visible
	{
		get;
		set
		{
			bool wasVisible = field;
			field = value;

			if (!value || wasVisible)
			{
				return;
			}

			_page = AthMenuPage.Root;
			_entered = false;
			_picked = false;
			_play.Reset();
			_opening.Restart();
			UiFocus.Reset();
			Plugin.Instance.Services.LevelSummary.Hide();
			Plugin.Instance.Services.Health.Refresh();
			Plugin.Instance.Services.ResumePrompt.Offer();
		}
	}

	public PlayPage Play => _play;

	public SettingsPage Settings => _settings;

	/// <summary>A page under a page: the setup, the playlists or a recap. Back leads up to the page it came from.</summary>
	private bool Deep => _page == AthMenuPage.Recap || (_page == AthMenuPage.Play && _play.CanGoBack);

	public void OnZeepGUI(ImGui gui)
	{
		UiTheme.Read(gui);
		ToggleOnKey(gui);

		if (!Visible)
		{
			return;
		}

		if (Plugin.Instance.Services.Recap.CoversMenu || Plugin.Instance.Services.ResumePrompt.Visible)
		{
			// Something as big as the menu stood in its place, so it is there at once after it.
			_opening.Settle();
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

	public void Quickstart()
	{
		GamemodeRegistry registry = Plugin.Instance.Services.Gamemodes;
		Gamemode main = registry.Resolve(_quickstartId);

		if (main != null && Plugin.Instance.Services.Snapshots.Saved == null)
		{
			registry.Pick(main);
		}

		Start();
	}

	/// <summary>Opens the menu on the page, or only on the card that describes its row.</summary>
	public void Show(AthMenuPage page, bool entered)
	{
		Visible = true;
		Open(page);

		if (!entered)
		{
			return;
		}

		Enter();
	}

	/// <summary>Opens the menu straight on its Play page.</summary>
	public void ShowPlay()
	{
		Visible = true;
		_page = AthMenuPage.Play;
		Enter();
	}

	/// <summary>Opens the menu straight on a run's recap. Its Back leads to History.</summary>
	public void ShowRecap(RunReportView report)
	{
		Visible = true;
		Open(AthMenuPage.Recap);
		_recap.Open(report, Plugin.Instance.Services.SoloRun);
		Enter();
	}

	/// <summary>Opens the menu straight on its Settings, once unsaved rules are answered for.</summary>
	public void ShowSettings()
	{
		AfterSaving(() =>
			{
				Visible = true;
				Open(AthMenuPage.Settings);
				Enter();
			}
		);
	}

	/// <summary>Opens the menu in the place of a screen as big as it, so it does not fade in.</summary>
	public void TakeOver()
	{
		Visible = true;
		_opening.Settle();
	}

	public void Toggle()
	{
		if (Visible)
		{
			Close();

			return;
		}

		Visible = true;
	}

	private static ImRect Bar(ImGui gui, ImRect screen)
	{
		ImRect span = Span(screen);

		return new ImRect(span.X, screen.Y + ButtonHints.Height(gui), span.W, PlayerBar.Height(gui));
	}

	/// <summary>Between the header and the player bar, a gap from each: where the rail and the page sit.</summary>
	private static ImRect Body(ImGui gui, ImRect screen)
	{
		float gap = UiMetrics.Gap(gui) * 2f;
		ImRect span = Span(screen);
		float bottom = Bar(gui, screen).Top + gap;

		return new ImRect(span.X, bottom, span.W, Header(gui, screen).Y - gap - bottom);
	}

	/// <summary>
	///     How many trophies are new since the collection was last open, in a red dot at the end of its row. Not
	///     before the run's recap has handed them out, so the dot does not spoil it.
	/// </summary>
	private static void DrawBadge(ImGui gui, ImRect rect, AthMenuPage page)
	{
		if (page != AthMenuPage.Trophies || RecapPending())
		{
			return;
		}

		int unseen = Plugin.Instance.Services.Trophies.Unseen;

		if (unseen == 0)
		{
			return;
		}

		float size = rect.H * 0.55f;
		ImRect dot = new(rect.Right - size - UiMetrics.Gap(gui), rect.Y + (rect.H - size) * 0.5f, size, size);

		gui.Canvas.Rect(dot, Color.Style.Status.Alert, size * 0.5f);
		UiText.Centre(gui, UiNumbers.Text(unseen), Color.Style.Surface.White, dot, gui.Style.Layout.TextSize * 0.8f);
	}

	/// <summary>"by" and the mod's maker in their own color, right after the title.</summary>
	private static void DrawByline(ImGui gui, ImRect title, float text)
	{
		float gap = UiMetrics.Gap(gui);
		float size = text * _bylineSize;
		float byLeft = title.X + UiText.Width(gui, _title, text * _titleSize) + gap * 2f;
		float byWidth = UiText.Width(gui, "by", size);
		float nameLeft = byLeft + byWidth + gap;

		UiText.Draw(gui, "by", Color.Style.Text.Muted, new ImRect(byLeft, title.Y, byWidth, title.H), size, 0f);
		UiText.Draw(gui, _author, _authorColor, new ImRect(nameLeft, title.Y, title.Right - nameLeft, title.H), size, 0f);
	}

	/// <summary>A card at the top left of the page that describes the row on the rail. The row itself acts.</summary>
	private static void DrawIsland(ImGui gui, ModeDetail detail)
	{
		ImRect view = gui.Layout.GetBoundsRect();

		ModeDetailCard.Draw(gui, new ImRect(view.X, view.Y, view.W * _islandShare, view.H), detail, detail.Rules, null);
	}

	/// <summary>
	///     The warning, and at its right a button that puts the menu bar on F3. Only the mouse reaches it: the
	///     controller's focus skips it, since a key is set with a keyboard anyway.
	/// </summary>
	private static void DrawMenuBarWarning(ImGui gui, ImRect rect, float text)
	{
		if (ZeepSdkMenuBar.HasKey)
		{
			return;
		}

		float size = text * _warningSize;
		float buttonWidth = UiText.Width(gui, _setKeyLabel, size) + rect.H * 2f;
		ImRect button = new(rect.Right - buttonWidth, rect.Y, buttonWidth, rect.H);
		ImRect words = new(rect.X, rect.Y, rect.W - buttonWidth - UiMetrics.Gap(gui), rect.H);

		UiText.Draw(gui, _menuBarWarning, Color.Style.Status.Warning, words, size, 0f);

		if (!UiWidgets.Button(gui, button, _setKeyLabel))
		{
			return;
		}

		ZeepSdkMenuBar.SetKey(KeyCode.F3);
	}

	/// <summary>
	///     Turns the window into the screen: no border, no rounded corners, and padding that leaves exactly the page
	///     area right of the rail, under the header and over the player bar, to the layout.
	/// </summary>
	private static void Fullscreen(ImGui gui, ImRect screen)
	{
		ImRect page = Page(gui, screen);

		gui.Style.Window.Box.BackColor = Color.clear;
		gui.Style.Window.Box.BorderThickness = 0f;
		gui.Style.Window.Box.BorderRadius = 0f;
		gui.Style.Window.ContentPadding.Left = page.X - screen.X;
		gui.Style.Window.ContentPadding.Right = screen.Right - page.Right;
		gui.Style.Window.ContentPadding.Top = screen.Top - page.Top;
		gui.Style.Window.ContentPadding.Bottom = page.Y - screen.Y;
	}

	private static ImRect Header(ImGui gui, ImRect screen)
	{
		ImRect span = Span(screen);
		float height = gui.GetRowHeight() * (_titleSize * 1.6f + 1.3f) + WarningHeight(gui);

		return new ImRect(span.X, screen.Top - UiMetrics.Margin(gui) * 2f - height, span.W, height);
	}

	private static string HoldHint(AthMenuPage page)
	{
		return $"Hold {RailLabel(page)} to {(page == AthMenuPage.HudEditor ? "open" : "start")} it";
	}

	/// <summary>Whether right on the row enters its page. Close ATH Menu closes it and Quickstart starts a hunt, so they wait for A.</summary>
	private static bool LeadsOn(AthMenuPage page)
	{
		return page switch
		{
			AthMenuPage.Exit or AthMenuPage.HudEditor => false,
			AthMenuPage.Root => RunActive(),
			_ => true,
		};
	}

	/// <summary>A row's card. Quickstart lists the rules it starts with.</summary>
	private static ModeDetail NewRailDetail(ImGui gui, AthMenuPage page, string label)
	{
		UiIcon icon = RailIcon(page);

		return new ModeDetail(
			label,
			label,
			RailDescription(page),
			RailRules(page),
			RailAccent(page),
			(square, colour) => UiIcons.Draw(gui, square, icon, colour)
		);
	}

	private static ImRect Page(ImGui gui, ImRect screen)
	{
		ImRect body = Body(gui, screen);
		float left = Rail(gui, screen).Right + UiMetrics.Gap(gui) * 3f;

		return new ImRect(left, body.Y, body.Right - left, body.H);
	}

	/// <summary>The page with room for the focus ring around its edge.</summary>
	private static ImRect PageClip(ImGui gui, ImRect screen)
	{
		ImRect page = Page(gui, screen);
		float gap = UiMetrics.Gap(gui);

		return new ImRect(page.X - gap, page.Y - gap, page.W + gap * 2f, page.H + gap * 2f);
	}

	private static ImRect Rail(ImGui gui, ImRect screen)
	{
		ImRect body = Body(gui, screen);

		return new ImRect(body.X, body.Y, body.W * _railShare, body.H);
	}

	private static Color32 RailAccent(AthMenuPage page)
	{
		return page switch
		{
			AthMenuPage.Root or AthMenuPage.HudEditor => Color.Style.Action.Resume,
			AthMenuPage.Exit => Color.Style.Action.Stop,
			_ => Color.Zeepkist.Medal.Author,
		};
	}

	private static string RailDescription(AthMenuPage page)
	{
		return page switch
		{
			AthMenuPage.Play => "Every way to hunt: the Author Time Hunt and its variants, the other medals, special " +
			                    "level pools, your playlists and the Community Medal Hunt. Or build your own.",
			AthMenuPage.History => "Every hunt this machine has recorded, newest first. Open it and pick one for its " +
			                       "full recap.",
			AthMenuPage.Trophies => "Every trophy there is, how to earn it and how often you did. Only hunts on random " +
			                        "levels earn them.\n-# The mythic ones stay hidden until you earn them",
			AthMenuPage.HudEditor => "Set up the HUD while you drive: click the Hunt Bar, the Level Card, the Medals, the " +
			                         "Splits or the Stopwatch to move it, size it and choose what it shows. A made-up " +
			                         "hunt shows every change. Outside a lobby it opens a private one of its own." +
			                         "\n-# Hold it to open",
			AthMenuPage.Settings => "What the mod shows, where it sits and how loud it is.",
			AthMenuPage.Credits => "Where the icons and the code the mod stands on come from, and how it was made.",
			AthMenuPage.Exit => "Closes this menu.\n-# A running hunt keeps going",
			_ => RootDescription(),
		};
	}

	private static UiIcon RailIcon(AthMenuPage page)
	{
		return page switch
		{
			AthMenuPage.Play => UiIcon.Flag,
			AthMenuPage.History => UiIcon.Hourglass,
			AthMenuPage.Trophies => UiIcon.Trophy,
			AthMenuPage.HudEditor => UiIcon.Sliders,
			AthMenuPage.Settings => UiIcon.Gear,
			AthMenuPage.Credits => UiIcon.Info,
			AthMenuPage.Exit => UiIcon.Exit,
			_ => RunActive() ? UiIcon.Stopwatch : UiIcon.Play,
		};
	}

	private static string RailLabel(AthMenuPage page)
	{
		return page switch
		{
			AthMenuPage.Play => "Play",
			AthMenuPage.History => "History",
			AthMenuPage.Trophies => "Trophies",
			AthMenuPage.HudEditor => "HUD Editor",
			AthMenuPage.Settings => "Settings",
			AthMenuPage.Credits => "Credits",
			AthMenuPage.Exit => "Close ATH Menu",
			_ => RootLabel(),
		};
	}

	private static RunSettings RailRules(AthMenuPage page)
	{
		if (page != AthMenuPage.Root || RunActive() || Plugin.Instance.Services.HasUnfinishedRun)
		{
			return null;
		}

		return Plugin.Instance.Services.Gamemodes.Resolve(_quickstartId)?.CreateSettings();
	}

	private static bool RecapPending()
	{
		IHuntRun run = Plugin.Instance.Services.RunOverlay.ActiveRun;

		return run != null && !run.Ctx.RecapShown;
	}

	private static void ResumeIfPaused(IHuntRun run)
	{
		RunHudView view = RunHudView.ForFrame(run);

		if (view == null || !view.Paused || !ControlPanel.CanPause(view))
		{
			return;
		}

		run.TogglePause();
	}

	private static string RootDescription()
	{
		if (RunActive())
		{
			return "The hunt that is running. Open it for its buttons: skip, report a broken level, pause, restart or " +
			       "end the hunt.";
		}

		if (Plugin.Instance.Services.HasUnfinishedRun)
		{
			return "The hunt you left goes on right where you left it. No new one starts until it is resumed or stopped." +
			       "\n-# Hold it to resume";
		}

		return "An hour of random levels, straight away: the Author Time Hunt as it plays by default.\n-# Hold it to start";
	}

	private static string RootLabel()
	{
		if (RunActive())
		{
			return "Current Hunt";
		}

		return Plugin.Instance.Services.HasUnfinishedRun ? "Resume Hunt" : "Quickstart";
	}

	private static bool RunActive()
	{
		return Plugin.Instance.Services.RunOverlay.ActiveRun != null;
	}

	/// <summary>The menu's own width, centered on the screen.</summary>
	private static ImRect Span(ImRect screen)
	{
		float width = UiScreen.Wide(screen);

		return new ImRect(screen.X + (screen.W - width) * 0.5f, screen.Y, width, screen.H);
	}

	private static bool WaitsForHold(AthMenuPage page)
	{
		return page == AthMenuPage.HudEditor || (page == AthMenuPage.Root && !RunActive());
	}

	/// <summary>The room the menu bar warning takes under the version: a row while it warns, none otherwise.</summary>
	private static float WarningHeight(ImGui gui)
	{
		if (ZeepSdkMenuBar.HasKey)
		{
			return 0f;
		}

		return gui.GetRowHeight() * _warningRows;
	}

	/// <summary>Leaves the page by <paramref name="leave" />: at once, or once the player answered whether to save the setup.</summary>
	private void AfterSaving(Action leave)
	{
		if (_play.AsksToSave(leave))
		{
			return;
		}

		leave();
	}

	private string Breadcrumb()
	{
		return _page switch
		{
			AthMenuPage.Play => PlayBreadcrumb(),
			AthMenuPage.History => "History",
			AthMenuPage.Recap => $"History{_pathStep}Hunt Recap",
			AthMenuPage.Settings => "Settings",
			_ => RailLabel(_page),
		};
	}

	/// <summary>B and Escape step back. Escape lets go of a text field or a slider first.</summary>
	private void Cancel(ImGui gui, ImRect screen)
	{
		LeaveByRail(gui, screen);

		bool escape = Input.GetKeyDown(KeyCode.Escape) && !UiFields.TakesEscape;

		if ((!UiFocus.Cancelled && !escape) || UiFocus.Drop(gui))
		{
			return;
		}

		StepBack();
	}

	/// <summary>Closes the menu, once an unsaved gamemode is dealt with.</summary>
	private void Close()
	{
		AfterSaving(() => Visible = false);
	}

	/// <summary>How many steps back it takes to the cards of the rail.</summary>
	private int Depth()
	{
		if (!_entered)
		{
			return 0;
		}

		if (_page == AthMenuPage.Play)
		{
			return 1 + _play.Depth;
		}

		return Deep ? 2 : 1;
	}

	private void Draw(ImGui gui)
	{
		ImRect screen = UiScreen.Full(gui);
		ImStyleWindow previous = gui.Style.Window;

		Fullscreen(gui, screen);
		_opening.Begin(gui);

		try
		{
			DrawWindow(gui, screen);
		}
		finally
		{
			gui.Style.Window = previous;
			_opening.End(gui);
		}
	}

	/// <summary>
	///     Back at the bottom of the rail, on an entered page only, one step at a time: from a level of a recap to the
	///     recap, then to History, then to the rail. The controller has B for it.
	/// </summary>
	private void DrawBack(ImGui gui, ImRect rest)
	{
		if (!_entered)
		{
			return;
		}

		float height = UiMetrics.ButtonHeight(gui);
		float bottom = Mathf.Min(rest.Y, rest.Top - UiMetrics.Gap(gui) - height);

		if (!UiWidgets.BackButton(gui, new ImRect(rest.X, bottom, rest.W, height)))
		{
			return;
		}

		if (_page == AthMenuPage.Recap && _recap.StepBack())
		{
			return;
		}

		StepOut();
	}

	/// <summary>
	///     The picture, darkened to about 85 %, with the faint hex grid over it. In a lobby only a veil and the grid,
	///     so the race stays in view, and so while the made-up Hunt Bar shows under it.
	/// </summary>
	private void DrawBackdrop(ImGui gui, ImRect screen)
	{
		if (GameStateObserver.IsInOnlineLobby || Plugin.Instance.Services.RunOverlay.Previewing)
		{
			gui.Canvas.Rect(screen, Color.Style.Surface.Veil);
			UiScreen.Pattern(gui, screen, _pattern.Texture);

			return;
		}

		UiScreen.MenuBackdrop(gui, screen, _background.Texture, _pattern.Texture);
		UiScreen.Credit(gui, screen);
	}

	/// <summary>Closes the menu from the top right corner. Only for the mouse: the controller has B.</summary>
	private void DrawCross(ImGui gui, ImRect screen)
	{
		if (UiFocus.PadInUse)
		{
			return;
		}

		ImRect header = Header(gui, screen);
		float size = UiMetrics.ButtonHeight(gui) * _crossSize;

		if (!UiWidgets.GlyphButton(
			    gui,
			    new ImRect(header.Right - size, header.Top - size, size, size),
			    UiIcon.Cross,
			    Color.Style.Status.Bad,
			    true
		    ))
		{
			return;
		}

		Close();
	}

	/// <summary>
	///     The title at the top left with the version under it. Under the version, in yellow, a warning while ZeepSDK's menu bar has no
	///     key.
	/// </summary>
	private void DrawHeader(ImGui gui, ImRect screen)
	{
		ImRect header = Header(gui, screen);
		float text = gui.Style.Layout.TextSize;
		float warningHeight = WarningHeight(gui);
		float crumbHeight = gui.GetRowHeight() * 1.3f;
		ImRect warning = new(header.X, header.Y, header.W, warningHeight);
		ImRect crumb = new(header.X, warning.Top, header.W, crumbHeight);
		ImRect title = new(header.X, crumb.Top, header.W, header.H - crumbHeight - warningHeight);

		UiText.Draw(gui, _title, Color.Zeepkist.Medal.AuthorText, title, text * _titleSize, 0f);
		DrawByline(gui, title, text);
		UiText.Left(gui, $"Version {MyPluginInfo.PLUGIN_VERSION}", Color.Style.Text.Muted, crumb);
		DrawPath(gui, new ImRect(Page(gui, screen).X, crumb.Y, header.Right - Page(gui, screen).X, crumb.H));
		DrawMenuBarWarning(gui, warning, text);
	}

	private void DrawHistory(ImGui gui)
	{
		RunReportView picked = _history.Draw(gui);

		if (picked == null)
		{
			return;
		}

		_recap.Open(picked, Plugin.Instance.Services.SoloRun);
		_page = AthMenuPage.Recap;
		_focusPage = true;
	}

	/// <summary>The card of the row on the rail, or the page once it is entered. Nothing before a row is picked.</summary>
	private void DrawPage(ImGui gui)
	{
		if (!_picked)
		{
			return;
		}

		if (!_entered)
		{
			DrawIsland(gui, RailDetail(gui));

			return;
		}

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
			case AthMenuPage.Trophies:
				_trophies.Draw(gui);
				return;
			case AthMenuPage.Settings:
				_settings.Draw(gui);
				return;
			case AthMenuPage.Credits:
				CreditsPage.Draw(gui);
				return;
			default:
				DrawRoot(gui);
				return;
		}
	}

	/// <summary>The page right of the rail, cut off at its edges so nothing scrolls over the header or the player bar.</summary>
	private void DrawPageClipped(ImGui gui, ImRect screen)
	{
		gui.Canvas.PushClipRect(PageClip(gui, screen));
		SlideInNewPage();
		_paging.Begin(gui);

		try
		{
			FocusPage();
			DrawPage(gui);
		}
		finally
		{
			_paging.End(gui);
			gui.Canvas.PopClipRect();
		}
	}

	/// <summary>Where the open page is, over it: "Play / Create Gamemode", the page itself the brightest.</summary>
	private void DrawPath(ImGui gui, ImRect rect)
	{
		if (!_entered)
		{
			return;
		}

		float size = gui.Style.Layout.TextSize * _pathSize;
		string path = Breadcrumb();
		int last = path.LastIndexOf(_pathStep, StringComparison.Ordinal);
		string above = last < 0 ? "" : path.Substring(0, last + _pathStep.Length);
		float x = UiText.Run(gui, above, Color.Style.Text.Muted, rect, rect.X, size);

		UiText.Run(gui, path.Substring(above.Length), Color.Style.Text.Strong, rect, x, size);
	}

	private void DrawPlay(ImGui gui)
	{
		if (!_play.Draw(gui))
		{
			return;
		}

		AfterSaving(StartPicked);
	}

	/// <summary>
	///     The pages, one row each, top down. Pointing at a row shows its card; a press enters its page, which then
	///     holds the menu until Back, B or a press on another row. While a hunt runs, Resume Run stands on top. Back is
	///     always in the same place, at the bottom.
	/// </summary>
	private void DrawRail(ImGui gui, ImRect screen)
	{
		ImRect rail = Rail(gui, screen);
		UiColumn rows = new(rail, gui.GetRowHeight());

		DrawResume(gui, rows);

		foreach (AthMenuPage page in RunActive() ? _runRailPages : _railPages)
		{
			DrawRailRow(gui, rail, rows.Row(_railRows), page);
		}

		DrawBack(gui, rows.Rest());
	}

	private void DrawRailRow(ImGui gui, ImRect rail, ImRect rect, AthMenuPage page)
	{
		bool selected = _picked && RailPage() == page;
		uint id = gui.GetNextControlId();
		CardState state = UiWidgets.MenuRow(gui, rect, RailLabel(page), RailAccent(page), selected, LeadsOn(page));

		DrawBadge(gui, rect, page);
		Refocus(selected, rail);
		HoldToStart(gui, rect, id, page, state);

		if (state == CardState.Idle)
		{
			return;
		}

		if (state == CardState.Pressed)
		{
			AfterSaving(() => Press(page));

			return;
		}

		if (_entered)
		{
			return;
		}

		Open(page);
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

	/// <summary>
	///     Resume Run, apart from the rows under it: back to the hunt at once - the menu closes, and a paused hunt
	///     goes on.
	/// </summary>
	private void DrawResume(ImGui gui, UiColumn rows)
	{
		IHuntRun run = Plugin.Instance.Services.RunOverlay.ActiveRun;

		if (run == null)
		{
			return;
		}

		ImRect rect = rows.Row(_railRows);

		rows.Space(_resumeGap);

		if (!UiWidgets.IconButton(gui, rect, UiIcon.Play, "Resume Hunt", Color.Style.Action.Resume))
		{
			return;
		}

		AfterSaving(() => Resume(run));
	}

	/// <summary>The running hunt's five buttons. Its card once the hunt is over.</summary>
	private void DrawRoot(ImGui gui)
	{
		IHuntRun run = Plugin.Instance.Services.RunOverlay.ActiveRun;
		RunHudView view = RunHudView.ForFrame(run);

		if (view == null)
		{
			DrawIsland(gui, RailDetail(gui));

			return;
		}

		float height = gui.GetRowHeight() * _runTileRows;

		ImRect row = UiMetrics.CardRow(gui, height);

		ControlPanel.Buttons(gui, ControlPanel.Centred(gui, row, height), run, view, _endRunLabel);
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
			Cancel(gui, screen);
			DrawBackdrop(gui, screen);
			DrawHeader(gui, screen);
			DrawRail(gui, screen);
			DrawPageClipped(gui, screen);
			DrawCross(gui, screen);
			PlayerBar.Draw(gui, Bar(gui, screen), true);
			UiScroll.Wheel(gui, screen);
			UiScroll.Stick(gui);
			ButtonHints.Draw(gui, screen, _entered ? "Back" : null, _entered ? "Back" : "Close");
		}
		finally
		{
			UiFocus.End(gui);
			gui.EndWindow();
		}
	}

	/// <summary>
	///     Shows the page in place of its card, with the focus on its first widget. History reads the records again,
	///     Trophies counts them again.
	/// </summary>
	private void Enter()
	{
		_entered = true;
		_picked = true;
		_focusPage = true;

		switch (_page)
		{
			case AthMenuPage.History:
				_history.Refresh();
				return;
			case AthMenuPage.Trophies:
				_trophies.Refresh();
				return;
		}
	}

	/// <summary>Puts the focus on the first widget of a page just entered.</summary>
	private void FocusPage()
	{
		if (!_focusPage)
		{
			return;
		}

		_focusPage = false;
		UiFocus.FocusNext();
	}

	/// <summary>Up from a deep page: on the Play page from the playlists or the setup a step back, from a recap to History.</summary>
	private void GoBack()
	{
		if (_page == AthMenuPage.Recap)
		{
			_recap.Close();
			_page = AthMenuPage.History;
			_history.Refocus();

			return;
		}

		_play.GoBack();
	}

	/// <summary>What a row does once held.</summary>
	private Action HeldAction(AthMenuPage page)
	{
		if (page == AthMenuPage.HudEditor)
		{
			return AthRequests.AdjustUi;
		}

		return Plugin.Instance.Services.HasUnfinishedRun ? AthRequests.Resume : Quickstart;
	}

	/// <summary>Quickstart, Resume Run and the HUD Editor start only once held, so a stray click on the rail cannot.</summary>
	private void HoldToStart(ImGui gui, ImRect rect, uint id, AthMenuPage page, CardState state)
	{
		if (!WaitsForHold(page))
		{
			return;
		}

		if (!UiHold.Track(gui, rect, id, state == CardState.Pressed, HoldHint(page), UiHold.StartSeconds))
		{
			return;
		}

		AfterSaving(HeldAction(page));
	}

	/// <summary>Out of the page to its card, with the focus on the page's row of the rail.</summary>
	private void Leave()
	{
		if (_page == AthMenuPage.Recap)
		{
			_recap.Close();
			_page = AthMenuPage.History;
		}

		_entered = false;
		_refocusRail = true;
		_play.Reset();
	}

	/// <summary>
	///     Left out of a page lands the focus on the page's own row of the rail, which leaves the page the way B does.
	/// </summary>
	private void LeaveByRail(ImGui gui, ImRect screen)
	{
		if (!_entered || !UiFocus.MovedInto(Rail(gui, screen)))
		{
			return;
		}

		AfterSaving(Leave);
	}

	/// <summary>Puts a row of the rail on screen as its card: a page entered before is left, fresh.</summary>
	private void Open(AthMenuPage page)
	{
		_picked = true;

		if (_page == page && !_entered)
		{
			return;
		}

		if (_page == AthMenuPage.Recap)
		{
			_recap.Close();
		}

		_play.Reset();
		_page = page;
		_entered = false;
	}

	private string PlayBreadcrumb()
	{
		if (_play.PickingPlaylist)
		{
			return $"Play{_pathStep}Pick Your Levels";
		}

		return _play.Customizing ? $"Play{_pathStep}Create Gamemode" : "Play";
	}

	/// <summary>
	///     A click or A on a row of the rail: Close ATH Menu closes it, Quickstart and HUD Editor wait for their hold, every
	///     other row enters its page.
	/// </summary>
	private void Press(AthMenuPage page)
	{
		Open(page);

		if (page == AthMenuPage.Exit)
		{
			Visible = false;

			return;
		}

		if (WaitsForHold(page))
		{
			return;
		}

		Enter();
	}

	/// <summary>The card of the row on the rail, made the first time that row is pointed at.</summary>
	private ModeDetail RailDetail(ImGui gui)
	{
		string label = RailLabel(_page);

		if (_railDetails.TryGetValue(label, out ModeDetail cached))
		{
			return cached;
		}

		ModeDetail detail = NewRailDetail(gui, _page, label);

		_railDetails[label] = detail;

		return detail;
	}

	/// <summary>The rail's row of the page on screen: a recap belongs to History.</summary>
	private AthMenuPage RailPage()
	{
		return _page == AthMenuPage.Recap ? AthMenuPage.History : _page;
	}

	/// <summary>
	///     The page's row is where a step left out of the page lands, and where the focus goes back to when B asked
	///     for it.
	/// </summary>
	private void Refocus(bool selected, ImRect rail)
	{
		if (!selected)
		{
			return;
		}

		UiFocus.Entry(rail);

		if (!_refocusRail)
		{
			return;
		}

		_refocusRail = false;
		UiFocus.FocusLast();
	}

	private void Resume(IHuntRun run)
	{
		Visible = false;
		ResumeIfPaused(run);
	}

	/// <summary>Another page, another column of the Play page, or another row's card: it slides in, a step back from the left.</summary>
	private void SlideInNewPage()
	{
		string shown = $"{Breadcrumb()} {_entered}";

		if (shown == _shownPage)
		{
			return;
		}

		int depth = Depth();

		_paging.Restart(depth < _shownDepth);
		_shownPage = shown;
		_shownDepth = depth;
	}

	private void Start()
	{
		Visible = false;
		AthRequests.Start();
	}

	private void StartPicked()
	{
		Visible = false;
		PlayPage.Start();
	}

	/// <summary>
	///     A column back on the Play page or in the recap, else out of the page to its row on the rail, and from the rail out
	///     of the menu.
	/// </summary>
	private void StepBack()
	{
		if (_page == AthMenuPage.Play && _play.StepBack())
		{
			return;
		}

		if (_page == AthMenuPage.Recap && _recap.StepBack())
		{
			return;
		}

		if (_page == AthMenuPage.Settings && _settings.Dismiss())
		{
			return;
		}

		if (_entered)
		{
			StepOut();

			return;
		}

		Visible = false;
	}

	/// <summary>Back and B: up from a deep page, else out of the page to its card, with the focus on its row.</summary>
	private void StepOut()
	{
		if (Deep)
		{
			GoBack();

			return;
		}

		Leave();
	}

	/// <summary>
	///     The ATH Menu Key opens the menu, in place of the game's pause menu if that is open, and closes it. It does not
	///     open over another full screen of ATH, like the recap.
	/// </summary>
	private void ToggleOnKey(ImGui gui)
	{
		if (!UiFields.Pressed(gui, Plugin.Instance.MyConfig.AthMenuKey))
		{
			return;
		}

		if ((!Visible && Plugin.Instance.Services.KeepsPauseMenuShut) || Plugin.Instance.Services.Recap.CoversMenu)
		{
			return;
		}

		Plugin.Instance.Services.PauseMenu.Close();
		Toggle();
	}
}
