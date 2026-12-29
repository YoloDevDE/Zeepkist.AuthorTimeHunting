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
///     The Simulate window beside the HUD Editor: buttons, side by side like a stream deck, that make the made-up
///     hunt show and sound what a hunt can come to, and a recap and a Level Summary to look at. Its X or the ATH
///     dropdown's UI menu puts it away.
/// </summary>
public class HudSimulateWindow : IZeepGUIDrawer
{
	private const string _windowTitle = "Simulate";

	private const ImWindowFlag _windowFlags = ImWindowFlag.NoResizing;

	private const float _widthFraction = 0.22f;
	private const float _minWidth = 360f;
	private const float _maxWidth = 520f;

	/// <summary>How tall the window is taken to be before it has been drawn once, in rows.</summary>
	private const float _fallbackRows = 8f;

	/// <summary>How many simulate buttons stand in a row, and how tall they are, in buttons.</summary>
	private const int _deckColumns = 3;

	private const float _deckButtons = 1.6f;

	/// <summary>How many made-up cards Preview Recap hands out of each tier.</summary>
	private const int _cardsPerTier = 5;

	private static readonly (HudSimulation Simulation, UiIcon Icon, string Label)[] _deck =
	[
		(HudSimulation.HalfTime, UiIcon.Flag, "Half Time"),
		(HudSimulation.LowTime, UiIcon.Hourglass, "Low Time"),
		(HudSimulation.SkipEndsRun, UiIcon.Warning, "Skip Ends Hunt"),
		(HudSimulation.LastMinute, UiIcon.Stopwatch, "Last Minute"),
		(HudSimulation.LastTenSeconds, UiIcon.Alarm, "Last 10 Seconds"),
		(HudSimulation.Overtime, UiIcon.Fire, "Overtime"),
		(HudSimulation.Break, UiIcon.Pause, "Break"),
		(HudSimulation.GoldTaken, UiIcon.Award, "Gold Taken"),
		(HudSimulation.AuthorTaken, UiIcon.Trophy, "Author Taken")
	];

	/// <summary>How tall the content came out last frame; the window is sized to it.</summary>
	private float _contentHeight;

	private bool _mouseOverWindow;

	/// <summary>Where the window was drawn last frame, so a click on it never picks the HUD window behind it.</summary>
	private ImRect _rect;

	/// <summary>Whether the player wants the window, while the HUD Editor is open.</summary>
	public bool Shown { get; set; } = true;

	/// <summary>Shown, beside an open HUD Editor, and no recap or Level Summary over the screen.</summary>
	private bool Showing
	{
		get
		{
			ModServices services = Plugin.Instance.Services;

			return Shown && services.AdjustUi.Sample != null && !services.Recap.Visible
			       && !services.LevelSummary.Visible;
		}
	}

	public void OnZeepGUI(ImGui gui)
	{
		UiTheme.Read(gui);

		if (!Showing)
		{
			return;
		}

		try
		{
			DrawWithoutBar(gui);
		}
		catch (Exception e)
		{
			Logger.LogError($"HudSimulateWindow: Draw failed: {e.Message}\n{e.StackTrace}");
		}
	}

	/// <summary>Whether <paramref name="pointer" /> is on the window.</summary>
	public bool Covers(Vector2 pointer)
	{
		return Showing && _rect.Contains(pointer);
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
			new RunAward(kind, UiNumbers.Text(i + 1), "made up for the HUD Editor's Preview Recap", "Sample trophy",
				levels, TrophyCatalog.ColorOf(kind.Tier)));
	}

	/// <summary>
	///     The window without a scroll bar: one coming and going would change the width the content is laid out in,
	///     and with it the height, every frame.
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
		float height = UiMetrics.WindowHeight(gui, _contentHeight, _fallbackRows);
		ImRect rect = ImWindowPlacement.PlaceAutoSized(gui, _windowTitle.AsSpan(), width, height,
			ImWindowAnchor.MiddleRight);
		bool open = true;
		ImStyleWindow style = UiWindow.Translucent(gui);
		bool began = gui.BeginWindow(_windowTitle, ref open, ref _mouseOverWindow, rect, _windowFlags);

		_rect = rect;
		gui.Style.Window = style;

		if (!began)
		{
			return;
		}

		try
		{
			_contentHeight = UiBlock.Draw(gui, gui.GetLayoutWidth() - gui.Style.Layout.InnerSpacing,
				() => DrawDeck(gui, Plugin.Instance.Services.AdjustUi.Sample));
		}
		finally
		{
			gui.EndWindow();
		}

		if (open)
		{
			return;
		}

		Shown = false;
	}

	/// <summary>
	///     The start lights once, then each state of the hunt on and off, lit while it is on, each with the sound a
	///     hunt plays for it. Under them the recap and the Level Summary to look at.
	/// </summary>
	private static void DrawDeck(ImGui gui, AdjustUiRun sample)
	{
		float height = UiMetrics.ButtonHeight(gui) * _deckButtons;
		ImRect row = UiMetrics.CardRow(gui, height);

		if (UiWidgets.IconTile(gui, UiWidgets.CardColumn(gui, row, 0, _deckColumns), UiIcon.Stopwatch, "Start Lights",
			    Color.Style.Action.Skip, true))
		{
			sample.SimulateStartLights();
		}

		for (int i = 0; i < _deck.Length; i++)
		{
			int slot = i + 1;

			if (slot % _deckColumns == 0)
			{
				row = UiMetrics.CardRow(gui, height);
			}

			DrawSimulation(gui, UiWidgets.CardColumn(gui, row, slot % _deckColumns, _deckColumns), sample, _deck[i]);
		}

		DrawPreviews(gui, UiMetrics.CardRow(gui, height), sample);
	}

	/// <summary>The recap and the Level Summary, two wide tiles in a color of their own: they show, not simulate.</summary>
	private static void DrawPreviews(ImGui gui, ImRect row, AdjustUiRun sample)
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

		Plugin.Instance.Services.LevelSummary.Show(sample);
	}

	private static void DrawSimulation(ImGui gui, ImRect rect, AdjustUiRun sample,
		(HudSimulation Simulation, UiIcon Icon, string Label) button)
	{
		bool on = sample.Simulated.HasFlag(button.Simulation);
		Color32 accent = on ? Color.Style.Action.Resume : Color.Style.Surface.Track;

		if (!UiWidgets.IconTile(gui, rect, button.Icon, button.Label, accent, true))
		{
			return;
		}

		sample.Simulate(Toggled(sample.Simulated, button.Simulation), Plugin.Instance.Services.Sounds);
		RunHudView.Clear();
	}
}
