using System;
using System.Collections.Generic;
using System.Linq;
using AuthorTimeHunting.History;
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
///     Adjust UI: every HUD setting in a window beside a made-up hunt on the HUD, so each change is seen as it is
///     made, buttons that simulate what the hunt can come to, a recap and a Level Summary to look at, and Done.
/// </summary>
public class AdjustUiWindow : IZeepGUIDrawer
{
	private const string _windowTitle = "Adjust UI";

	private const ImWindowFlag _windowFlags = ImWindowFlag.NoResizing;

	private const float _widthFraction = 0.26f;
	private const float _minWidth = 420f;
	private const float _maxWidth = 640f;

	/// <summary>How much of the screen's height the window may take at most.</summary>
	private const float _heightShare = 0.8f;

	/// <summary>How tall the window is taken to be before it has been drawn once, in rows.</summary>
	private const float _fallbackRows = 12f;

	/// <summary>How many simulate buttons stand in a row, and how tall they are, in buttons.</summary>
	private const int _deckColumns = 4;

	private const float _deckButtons = 1.6f;

	/// <summary>How many made-up cards Preview Recap hands out of each tier.</summary>
	private const int _cardsPerTier = 5;

	private const string _intro = "Drive, and see how the HUD answers. The Run Bar and the Level Card show a made-up "
	                              + "hunt on the level you are on; Quick Edit below sets each of them up.";

	private const string _quickEditHeading = "QUICK EDIT";

	private const float _headingRows = 0.85f;

	private static readonly (HudSimulation Simulation, UiIcon Icon, string Label)[] _deck =
	[
		(HudSimulation.LowTime, UiIcon.Hourglass, "Low Time"),
		(HudSimulation.SkipEndsRun, UiIcon.Warning, "Skip Ends Run"),
		(HudSimulation.LastMinute, UiIcon.Stopwatch, "Last Minute"),
		(HudSimulation.LastTenSeconds, UiIcon.Alarm, "Last 10 Seconds"),
		(HudSimulation.Overtime, UiIcon.Fire, "Overtime"),
		(HudSimulation.Break, UiIcon.Pause, "Break"),
		(HudSimulation.GoldTaken, UiIcon.Award, "Gold Taken"),
		(HudSimulation.AuthorTaken, UiIcon.Trophy, "Author Taken")
	];

	/// <summary>The hunt on the HUD before Adjust UI took its place, and whether its bar and card showed.</summary>
	private IHuntRun _hunt;

	private bool _levelCardShown;

	/// <summary>Whether the window is folded down to one button, so the HUD behind it can be seen.</summary>
	private bool _minimized;

	/// <summary>How tall the content came out last frame; the window is sized to it.</summary>
	private float _contentHeight;

	private bool _mouseOverWindow;

	private bool _runBarShown;

	/// <summary>The made-up hunt on the HUD while the window is open.</summary>
	private AdjustUiRun _sample;

	public bool Visible { get; private set; }

	public void OnZeepGUI(ImGui gui)
	{
		UiTheme.Read(gui);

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

		if (Plugin.Instance.Services.LevelSummary.Visible)
		{
			CloseSummaryOnClick();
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

	/// <summary>Done was pressed. Whoever opened the window decides where that goes.</summary>
	public event Action Finished;

	/// <summary>Puts the made-up hunt on the HUD in place of the one there, and the window beside it.</summary>
	public void Open()
	{
		if (Visible)
		{
			return;
		}

		ModServices services = Plugin.Instance.Services;

		services.CloseMenus();
		_hunt = services.RunOverlay.ActiveRun;
		_runBarShown = services.RunOverlay.Visible;
		_levelCardShown = services.LevelCard.Visible;
		_sample = new AdjustUiRun(services.Gamemodes.ForRun().CreateSettings());
		services.ShowHunt(_sample);
		services.LevelCard.Visible = true;
		_minimized = false;
		Visible = true;
		Logger.LogInfo("AdjustUiWindow: Opened.");
	}

	/// <summary>Puts the hunt that was on the HUD back, as it was.</summary>
	public void Close()
	{
		if (!Visible)
		{
			return;
		}

		ModServices services = Plugin.Instance.Services;

		Visible = false;
		services.QuickEdit.Close();
		services.LevelSummary.Hide();
		_sample.Dispose();
		_sample = null;
		services.ShowHunt(_hunt);
		services.RunOverlay.Visible = _runBarShown;
		services.LevelCard.Visible = _levelCardShown;
		_hunt = null;
		Logger.LogInfo("AdjustUiWindow: Closed.");
	}

	/// <summary>
	///     The simulate buttons, side by side like a stream deck: the start lights once, then each state of the hunt
	///     on and off, lit while it is on, each with the sound a hunt plays for it. Under them the recap and the Level
	///     Summary to look at.
	/// </summary>
	private void DrawDeck(ImGui gui)
	{
		UiWidgets.Heading(gui, UiMetrics.Row(gui, 0.85f), "SIMULATE");

		float height = UiMetrics.ButtonHeight(gui) * _deckButtons;
		ImRect row = UiMetrics.CardRow(gui, height);

		if (UiWidgets.IconTile(gui, UiWidgets.CardColumn(gui, row, 0, _deckColumns), UiIcon.Stopwatch, "Start Lights",
			    Color.Style.Action.Skip, true))
		{
			_sample.SimulateStartLights();
		}

		for (int i = 0; i < _deck.Length; i++)
		{
			int slot = i + 1;

			if (slot % _deckColumns == 0)
			{
				row = UiMetrics.CardRow(gui, height);
			}

			DrawSimulation(gui, UiWidgets.CardColumn(gui, row, slot % _deckColumns, _deckColumns), _deck[i]);
		}

		DrawPreviews(gui, UiMetrics.CardRow(gui, height));
	}

	/// <summary>The recap and the Level Summary, two wide tiles in a color of their own: they show, not simulate.</summary>
	private void DrawPreviews(ImGui gui, ImRect row)
	{
		if (UiWidgets.IconTile(gui, UiWidgets.CardColumn(gui, row, 0, 2), UiIcon.Trophy, "Preview Recap",
			    Color.Style.Action.Restart, true))
		{
			Plugin.Instance.Services.Recap.Show(null, SampleReport(), true);
		}

		if (!UiWidgets.IconTile(gui, UiWidgets.CardColumn(gui, row, 1, 2), UiIcon.Layers, "Preview Level Summary",
			    Color.Style.Action.Restart, true))
		{
			return;
		}

		Plugin.Instance.Services.LevelSummary.Show(_sample);
	}

	private void DrawSimulation(ImGui gui, ImRect rect, (HudSimulation Simulation, UiIcon Icon, string Label) button)
	{
		bool on = _sample.Simulated.HasFlag(button.Simulation);
		Color32 accent = on ? Color.Style.Action.Resume : Color.Style.Surface.Track;

		if (!UiWidgets.IconTile(gui, rect, button.Icon, button.Label, accent, true))
		{
			return;
		}

		_sample.Simulate(Toggled(_sample.Simulated, button.Simulation), Plugin.Instance.Services.Sounds);
		RunHudView.Clear();
	}

	/// <summary>The simulation with <paramref name="flip" /> switched; a clock warning switched on drops the others.</summary>
	private static HudSimulation Toggled(HudSimulation simulated, HudSimulation flip)
	{
		if (simulated.HasFlag(flip))
		{
			return simulated & ~flip;
		}

		if ((flip & AdjustUiRun.ClockWarnings) == 0)
		{
			return simulated | flip;
		}

		return (simulated & ~AdjustUiRun.ClockWarnings) | flip;
	}

	/// <summary>
	///     The last run's report with made-up cards of every tier from Common to Legendary on the levels it drove.
	///     Mythic stays out, so it stays a surprise.
	/// </summary>
	private static RunReportView SampleReport()
	{
		RunRecord last = Plugin.Instance.Services.History.Records.LastOrDefault();
		List<string> levels = (last?.Levels ?? []).Select(level => level.Uid).Where(uid => !string.IsNullOrEmpty(uid))
			.Take(2).ToList();
		List<RunAward> awards = TrophyCatalog.All.Where(kind => kind.Tier < TrophyTier.Mythic)
			.GroupBy(kind => kind.Tier).SelectMany(tier => SampleTier(tier.ToList(), levels)).ToList();

		return RunReportView.FromRecord(last ?? new RunRecord()).WithAwards(awards);
	}

	private static IEnumerable<RunAward> SampleTier(List<TrophyKind> kinds, List<string> levels)
	{
		return Enumerable.Range(0, _cardsPerTier).Select(i => kinds[i % kinds.Count]).Select((kind, i) =>
			new RunAward(kind, UiNumbers.Text(i + 1), "made up for Adjust UI's Preview Recap", "Sample trophy", levels,
				TrophyCatalog.ColorOf(kind.Tier)));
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
		ImStyleWindow style = UiWindow.Translucent(gui);
		bool began = gui.BeginWindow(_windowTitle, ref open, ref _mouseOverWindow, rect, _windowFlags);

		gui.Style.Window = style;

		if (!began)
		{
			return;
		}

		try
		{
			_contentHeight = UiBlock.Draw(gui, gui.GetLayoutWidth() - gui.Style.Layout.InnerSpacing,
				() => DrawContent(gui));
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

	/// <summary>Tall enough for the one button the minimized window shows.</summary>
	private static float MinimizedHeight(ImGui gui)
	{
		float button = UiMetrics.ButtonHeight(gui) + gui.Style.Layout.Spacing;

		return button + UiMetrics.WindowChrome(gui) + UiMetrics.Slack(gui);
	}

	/// <summary>
	///     Minimize, what the window is for, the simulate and preview buttons, Quick Edit under its heading, and
	///     Exit. Minimized, only the button that brings it all back.
	/// </summary>
	private void DrawContent(ImGui gui)
	{
		if (_minimized)
		{
			DrawExpand(gui);
			return;
		}

		DrawMinimize(gui);
		UiText.Paragraph(gui, _intro, Color.Style.Text.Muted);
		DrawDeck(gui);
		gui.AddSpacing();
		UiWidgets.Heading(gui, UiMetrics.Row(gui, _headingRows), _quickEditHeading);
		Plugin.Instance.Services.QuickEdit.DrawPanel(gui);
		gui.AddSpacing();

		if (!UiWidgets.IconButton(gui, UiMetrics.ButtonRow(gui), UiIcon.Exit, "Exit Adjust UI",
			    Color.Style.Action.Stop))
		{
			return;
		}

		Finish();
	}

	private void DrawMinimize(ImGui gui)
	{
		if (!UiWidgets.IconButton(gui, UiMetrics.ButtonRow(gui), UiIcon.Sliders, "Minimize", Color.Style.Text.Default))
		{
			return;
		}

		_minimized = true;
	}

	private void DrawExpand(ImGui gui)
	{
		if (!UiWidgets.IconButton(gui, UiMetrics.ButtonRow(gui), UiIcon.Sliders, "Show Adjust UI",
			    Color.Style.Action.Resume))
		{
			return;
		}

		_minimized = false;
	}

	/// <summary>Done or the close button: the hunt goes back, and whoever opened the window decides where that goes.</summary>
	private void Finish()
	{
		Close();
		Finished?.Invoke();
	}
}
