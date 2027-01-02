using System.Collections.Generic;
using System.Linq;
using AuthorTimeHunting.Gamemodes;
using AuthorTimeHunting.Menu;
using AuthorTimeHunting.Share;
using AuthorTimeHunting.Trophies;
using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.Util;
using Imui.Controls;
using Imui.Core;
using UnityEngine;
using ZeepkistClient;

namespace AuthorTimeHunting.History;

/// <summary>
///     The ATH Menu's History page, as a console game lists past matches: every recorded hunt as a row with its
///     trophies, and beside them the card of the one under the pointer or the focus, with a button that plays its
///     recap and one that copies its rule code. A press opens its details. A <see cref="HistoryFilter" /> searches,
///     filters and sorts them.
/// </summary>
public class HistoryColumns
{
	/// <summary>How much of the page's width the runs take. The card has the rest.</summary>
	private const float _listShare = 0.52f;

	/// <summary>How tall a run's row is, in rows.</summary>
	private const float _rowRows = 2.5f;

	/// <summary>How much of a run's row its name takes. Its trophies have the rest.</summary>
	private const float _nameShare = 0.54f;

	private readonly HistoryFilter _filter = new();

	private readonly UiScrollColumn _list = new();

	/// <summary>The card of <see cref="_selected" />, made once when it is picked.</summary>
	private ModeDetail _detail;

	/// <summary>B came back from a recap: the next frame puts the focus back on its run.</summary>
	private bool _refocusRun;

	/// <summary>Show Recap was pressed: once the menu is back, its button takes the focus again.</summary>
	private bool _refocusShow;

	private IReadOnlyList<HistoryRow> _runs = [];

	/// <summary>The run the card describes, or null for the newest.</summary>
	private RunRecord _selected;

	/// <summary>The runs the filter shows, in its order.</summary>
	private IReadOnlyList<HistoryRow> _shown = [];

	/// <returns>The report of the run pressed this frame, else null. The menu shows its recap.</returns>
	public RunReportView Draw(ImGui gui)
	{
		if (_runs.Count == 0)
		{
			UiText.Left(gui, "No hunts recorded yet.", Color.Style.Text.Muted, UiMetrics.Row(gui, 1f));

			return null;
		}

		ImRect view = gui.AddLayoutRect(gui.GetLayoutWidth(), gui.GetLayoutHeight());
		ImRect column = new(view.X, view.Y, view.W * _listShare, view.H);
		RunReportView picked = _list.Draw(gui, column, view, () => DrawHeader(gui), () => DrawRows(gui));
		float left = column.Right + UiScrollColumn.Aside(gui);

		if (_shown.Count > 0)
		{
			DrawIsland(gui, new ImRect(left, view.Y, view.Right - left, view.H));
		}

		return picked;
	}

	/// <summary>Puts the focus back on the run whose recap was open.</summary>
	public void Refocus()
	{
		_refocusRun = true;
	}

	/// <summary>Reads the records again, so a hunt finished since the last look shows up.</summary>
	public void Refresh()
	{
		_runs = RunReportView.HistoryOnly(ZeepkistNetwork.LocalPlayer?.Username, Plugin.Instance.Services.History.Records)
			.History;
		_selected = null;
		_filter.Read(_runs);
		Arrange();
	}

	/// <summary>The medal the run hunted and how many of it the run took, at the right end of its row.</summary>
	/// <returns>Where they start.</returns>
	private static float DrawMedals(ImGui gui, ImRect rect, HistoryRow run)
	{
		float pad = UiMetrics.Gap(gui);
		float icon = rect.H * 0.9f;
		float text = gui.Style.Layout.TextSize;
		string count = UiNumbers.Text(run.AuthorMedals);
		float countWidth = UiText.Width(gui, count, text);
		Color32 colour = run.AuthorMedals == 0 ? Color.Style.Text.Muted : Color.Zeepkist.Medal.AuthorText;
		ImRect number = new(rect.Right - pad - countWidth, rect.Y, countWidth, rect.H);
		ImRect medal = new(number.X - gui.Style.Layout.InnerSpacing - icon, rect.Y + (rect.H - icon) * 0.5f, icon, icon);

		UiWidgets.Medal(gui, medal, Plugin.Instance.Services.Medals.Of(run.Goal), colour);
		UiText.Right(gui, count, colour, number, text);

		return medal.X;
	}

	private static void DrawName(ImGui gui, ImRect rect, HistoryRow run, bool selected)
	{
		float left = DrawMedals(gui, rect, run);
		Color32 color = selected ? Color.Style.Text.Strong : Color.Style.Text.Default;

		UiText.Left(
			gui,
			$"{run.When}   {run.Gamemode}".ToUpperInvariant(),
			color,
			new ImRect(rect.X, rect.Y, left - UiMetrics.Gap(gui) - rect.X, rect.H)
		);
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
		string description =
			$"# {report.Headline}\n{levels}{driven}{skipMedals}, {run.Penalties} {penalties}\n-# {run.When}.{TrophyNames(run)}";

		return new ModeDetail(
			run.Record.RuleCode,
			report.Mode ?? run.Gamemode,
			description,
			settings,
			Color.Zeepkist.Medal.Author,
			(square, colour) => UiWidgets.Medal(gui, square, medal, colour)
		);
	}

	private static string TrophyNames(HistoryRow run)
	{
		if (run.Trophies.Count == 0)
		{
			return "";
		}

		return $" Trophies: {string.Join(", ", run.Trophies.Select(kind => kind.ShownTitle))}.";
	}

	/// <summary>Lists the runs the filter shows, from the top. A run no longer listed gives up its card.</summary>
	private void Arrange()
	{
		_shown = _filter.Apply();
		_selected = _shown.Any(run => ReferenceEquals(run.Record, _selected)) ? _selected : null;
		_detail = null;
		_list.ToTop();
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

	/// <summary>Copies the rule code of the run on the card. Runs from before there were codes have none.</summary>
	private void DrawCopyButton(ImGui gui, ImRect rect)
	{
		string code = (_selected ?? _shown[0].Record).RuleCode;
		bool hasCode = !string.IsNullOrEmpty(code);

		if (!UiWidgets.ActionButton(
			    gui,
			    rect,
			    UiIcon.Copy,
			    hasCode ? "Copy Code" : "No Code",
			    Color.Zeepkist.Medal.Author,
			    hasCode
		    ))
		{
			return;
		}

		RuleCodeClipboard.Copy(code);
	}

	/// <summary>The search and how many runs it shows, over the list whatever its scroll.</summary>
	private void DrawHeader(ImGui gui)
	{
		if (_filter.DrawBar(gui))
		{
			Arrange();
		}

		UiText.Left(gui, _filter.Summary(_shown.Count), Color.Style.Text.Muted, UiMetrics.Row(gui, 1f));
	}

	/// <summary>The card of the selected run under its buttons.</summary>
	private void DrawIsland(ImGui gui, ImRect island)
	{
		float button = UiMetrics.ButtonHeight(gui);

		ImRect actions = new(island.X, island.Top - button, island.W, button);

		DrawShowRecap(gui, UiWidgets.Column(gui, actions, 0, 2));
		DrawCopyButton(gui, UiWidgets.Column(gui, actions, 1, 2));
		ModeDetailCard.Draw(
			gui,
			new ImRect(island.X, island.Y, island.W, island.H - button - UiMetrics.Gap(gui)),
			Detail(gui),
			Detail(gui).Rules,
			null
		);
	}

	/// <summary>A run: when and what, its medals at the right, its trophies below. Under the pointer or the focus the card shows it.</summary>
	private RunReportView DrawRow(ImGui gui, ImRect rect, HistoryRow run, bool selected)
	{
		Color32 accent = run.IsCurrent ? Color.Style.Status.Positive : Color.Zeepkist.Medal.Author;
		CardState state = UiWidgets.MenuRow(gui, rect, "", accent, selected, true);
		ImRect inner = rect.WithPadding(UiMetrics.Gap(gui) * 0.5f);
		float nameHeight = inner.H * _nameShare;
		ImRect name = new(inner.X + UiMetrics.Gap(gui), inner.Top - nameHeight, inner.W - UiMetrics.Gap(gui), nameHeight);

		DrawName(gui, name, run, selected);
		TrophyStrip.Draw(gui, new ImRect(name.X, inner.Y, name.W, inner.H - nameHeight), run.Trophies);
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

	/// <summary>The filters while they are open, then the runs they show.</summary>
	private RunReportView DrawRows(ImGui gui)
	{
		RunReportView picked = null;

		if (_filter.DrawChoices(gui))
		{
			Arrange();
		}

		RunRecord selected = _selected ?? _shown.FirstOrDefault().Record;

		foreach (HistoryRow run in _shown)
		{
			picked = DrawRow(gui, UiMetrics.Row(gui, _rowRows), run, ReferenceEquals(run.Record, selected)) ?? picked;
		}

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
}
