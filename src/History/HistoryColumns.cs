using System.Collections.Generic;
using System.Linq;
using AuthorTimeHunting.Gamemodes;
using AuthorTimeHunting.Menu;
using AuthorTimeHunting.Share;
using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.Util;
using Imui.Controls;
using Imui.Core;
using UnityEngine;
using ZeepkistClient;

namespace AuthorTimeHunting.History;

/// <summary>
///     The ATH Menu's History page, as a console game lists past matches: every recorded hunt as a row, and beside
///     them the card of the one under the pointer or the focus, with a button that plays its recap and one that copies its
///     rule code. A press opens its details. The newest come first, or the ones with the most medals.
/// </summary>
public class HistoryColumns
{
	/// <summary>How much of the page's width the runs take. The card has the rest.</summary>
	private const float _listShare = 0.42f;

	/// <summary>How tall a run's row is, in rows.</summary>
	private const float _rowRows = 1.6f;

	/// <summary>The runs with the most of their goal medal first, rather than the newest.</summary>
	private bool _byMedals;

	/// <summary>The card of <see cref="_selected" />, made once when it is picked.</summary>
	private ModeDetail _detail;

	/// <summary>B came back from a recap: the next frame puts the focus back on its run.</summary>
	private bool _refocusRun;

	/// <summary>Show Recap was pressed: once the menu is back, its button takes the focus again.</summary>
	private bool _refocusShow;

	private IReadOnlyList<HistoryRow> _runs = [];

	/// <summary>The run the card describes, or null for the newest.</summary>
	private RunRecord _selected;

	/// <summary><see cref="_runs" /> in the order the list shows them.</summary>
	private IReadOnlyList<HistoryRow> _shown = [];

	/// <summary>Reads the records again, so a hunt finished since the last look shows up.</summary>
	public void Refresh()
	{
		_runs = RunReportView.HistoryOnly(ZeepkistNetwork.LocalPlayer?.Username,
			Plugin.Instance.Services.History.Records).History;
		_selected = null;
		_detail = null;
		Sort();
	}

	/// <summary>Puts the focus back on the run whose recap was open.</summary>
	public void Refocus()
	{
		_refocusRun = true;
	}

	/// <returns>The report of the run pressed this frame, else null. The menu shows its recap.</returns>
	public RunReportView Draw(ImGui gui)
	{
		if (_runs.Count == 0)
		{
			UiText.Left(gui, "No runs recorded yet.", Color.Style.Text.Muted, UiMetrics.Row(gui, 1f));

			return null;
		}

		ImRect view = gui.Layout.GetBoundsRect();
		float gap = UiMetrics.Gap(gui) * 2f;
		float width = view.W * _listShare;
		RunRecord selected = _selected ?? _shown[0].Record;

		DrawSortButton(gui, width);

		RunReportView picked = DrawRows(gui, width, selected);
		ImRect island = new(view.X + width + gap, view.Y, view.W - width - gap, view.H);

		float button = UiMetrics.ButtonHeight(gui);

		ImRect actions = new(island.X, island.Top - button, island.W, button);

		DrawShowRecap(gui, UiWidgets.Column(gui, actions, 0, 2));
		DrawCopyButton(gui, UiWidgets.Column(gui, actions, 1, 2));
		ModeDetailCard.Draw(gui, new ImRect(island.X, island.Y, island.W, island.H - button - UiMetrics.Gap(gui)),
			Detail(gui), null);

		return picked;
	}

	/// <summary>Plays the recap of the run on the card, trophies first, as it came up after the run.</summary>
	private void DrawShowRecap(ImGui gui, ImRect rect)
	{
		bool pressed = UiWidgets.ActionButton(gui, rect, UiIcon.Trophy, "Show Recap", Color.Style.Action.Resume, true);

		if (_refocusShow)
		{
			_refocusShow = false;
			UiFocus.FocusLast();
		}

		if (!pressed)
		{
			return;
		}

		_refocusShow = true;
		Plugin.Instance.Services.Recap.ShowPast(HistoryPage.Report(_selected ?? _shown[0].Record));
	}

	/// <summary>Copies the rule code of the run on the card. Runs from before there were codes have none.</summary>
	private void DrawCopyButton(ImGui gui, ImRect rect)
	{
		string code = (_selected ?? _shown[0].Record).RuleCode;
		bool hasCode = !string.IsNullOrEmpty(code);

		if (!UiWidgets.ActionButton(gui, rect, UiIcon.Copy, hasCode ? "Copy Code" : "No Code",
			    Color.Zeepkist.Medal.Author, hasCode))
		{
			return;
		}

		RuleCodeClipboard.Copy(code);
	}

	/// <summary>The card of a run: its mode, what it came to, and the rules it ran by.</summary>
	private static ModeDetail RunDetail(ImGui gui, HistoryRow run)
	{
		RunReportView report = HistoryPage.Report(run.Record);
		RunSettings settings = Plugin.Instance.Services.Gamemodes.ParseCode(run.Record.RuleCode);
		Texture2D medal = Plugin.Instance.Services.Medals.Of(report.Goal);
		string levels = run.Levels == "1" ? "1 level" : $"{run.Levels} levels";
		string penalties = run.Penalties == 1 ? "penalty" : "penalties";
		string driven = string.IsNullOrEmpty(run.Driven) ? "" : $", {run.Driven} driven";
		string skipMedals = report.HasSkipMedal ? $", {run.GoldMedals} {RunSettings.NameOf(report.SkipMedal)}" : "";
		string description = $"{run.When}. {report.Headline}{skipMedals}, {run.Penalties} {penalties}. {levels}{driven}.";

		return new ModeDetail(run.Record.RuleCode, report.Mode ?? run.Gamemode, description, settings,
			Color.Zeepkist.Medal.Author, (square, colour) => UiWidgets.Medal(gui, square, medal, colour));
	}

	private RunReportView DrawRows(ImGui gui, float width, RunRecord selected)
	{
		RunReportView picked = null;

		foreach (HistoryRow run in _shown)
		{
			picked = DrawRow(gui, gui.AddLayoutRect(width, gui.GetRowHeight() * _rowRows), run,
				ReferenceEquals(run.Record, selected)) ?? picked;
		}

		return picked;
	}

	/// <summary>A run: when and what, its author medals at the right. Under the pointer or the focus the card shows it.</summary>
	private RunReportView DrawRow(ImGui gui, ImRect rect, HistoryRow run, bool selected)
	{
		Color32 accent = run.IsCurrent ? Color.Style.Status.Positive : Color.Zeepkist.Medal.Author;
		CardState state = UiWidgets.MenuRow(gui, rect, $"{run.When}   {run.Gamemode}", accent, selected, true);

		DrawMedals(gui, rect, run);
		RefocusRun(selected);

		if (state == CardState.Idle)
		{
			return null;
		}

		Select(run);

		if (state != CardState.Pressed)
		{
			return null;
		}

		return HistoryPage.Report(run.Record);
	}

	/// <summary>The medal the run hunted and how many of it the run took, at the right end of its row.</summary>
	private static void DrawMedals(ImGui gui, ImRect rect, HistoryRow run)
	{
		float pad = UiMetrics.Gap(gui);
		float icon = rect.H * 0.6f;
		float text = gui.Style.Layout.TextSize;
		string count = UiNumbers.Text(run.AuthorMedals);
		float countWidth = UiText.Width(gui, count, text);
		Color32 colour = run.AuthorMedals == 0 ? Color.Style.Text.Muted : Color.Zeepkist.Medal.AuthorText;
		ImRect number = new(rect.Right - pad - countWidth, rect.Y, countWidth, rect.H);
		ImRect medal = new(number.X - gui.Style.Layout.InnerSpacing - icon, rect.Y + (rect.H - icon) * 0.5f, icon,
			icon);

		UiWidgets.Medal(gui, medal, Plugin.Instance.Services.Medals.Of(run.Goal), colour);
		UiText.Right(gui, count, colour, number, text);
	}

	/// <summary>Switches the list between the newest first and the most medals first.</summary>
	private void DrawSortButton(ImGui gui, float width)
	{
		ImRect row = gui.AddLayoutRectWithSpacing(width, UiMetrics.ButtonHeight(gui));
		string label = _byMedals ? "Sorted by medals" : "Sorted by date";

		if (!UiWidgets.ActionButton(gui, row, UiIcon.Sliders, label, Color.Zeepkist.Medal.Author, true))
		{
			return;
		}

		_byMedals = !_byMedals;
		Sort();
	}

	/// <summary>The most medals first, the newest first among the same count; or simply the newest first.</summary>
	private void Sort()
	{
		if (!_byMedals)
		{
			_shown = _runs;
			_detail = null;
			return;
		}

		_shown = _runs.OrderByDescending(run => run.AuthorMedals).ThenByDescending(run => run.Record.EndedAt).ToList();
		_detail = null;
	}

	private void RefocusRun(bool selected)
	{
		if (!_refocusRun || !selected)
		{
			return;
		}

		_refocusRun = false;
		UiFocus.FocusLast();
	}

	private void Select(HistoryRow run)
	{
		if (ReferenceEquals(run.Record, _selected))
		{
			return;
		}

		_selected = run.Record;
		_detail = null;
	}

	/// <summary>The card of the selected run, made the first time it is shown.</summary>
	private ModeDetail Detail(ImGui gui)
	{
		if (_detail != null)
		{
			return _detail;
		}

		RunRecord selected = _selected ?? _shown[0].Record;

		foreach (HistoryRow run in _runs)
		{
			if (!ReferenceEquals(run.Record, selected))
			{
				continue;
			}

			_detail = RunDetail(gui, run);
		}

		return _detail;
	}
}
