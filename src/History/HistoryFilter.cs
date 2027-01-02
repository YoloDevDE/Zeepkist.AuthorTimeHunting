using System;
using System.Collections.Generic;
using System.Linq;
using AuthorTimeHunting.Gamemodes;
using AuthorTimeHunting.Trophies;
using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.Util;
using Imui.Controls;
using Imui.Core;
using UnityEngine;

namespace AuthorTimeHunting.History;

/// <summary>
///     Which runs the History shows and in what order: a search, and behind the button beside it the filters and the
///     sorting. A mythic trophy that is not revealed can neither be searched nor picked.
/// </summary>
public class HistoryFilter
{
	/// <summary>How many times rarer a tier counts than the one under it, more than a run has trophies.</summary>
	private const double _tierWeight = 100;

	private const string _all = "All";

	private static readonly HistorySort[] _sorts =
	[
		HistorySort.Date, HistorySort.Medals, HistorySort.Trophies, HistorySort.TrophyRarity, HistorySort.Levels,
		HistorySort.TimeDriven,
	];

	private static readonly bool[] _orders = [false, true];

	private static readonly TrophyTier?[] _tiers =
	[
		null, TrophyTier.Mythic, TrophyTier.Legendary, TrophyTier.Epic, TrophyTier.Rare, TrophyTier.Uncommon,
		TrophyTier.Common,
	];

	/// <summary>The lowest or the oldest first.</summary>
	private bool _ascending;

	private string _mode;

	/// <summary>The gamemodes there are runs of, after null for all.</summary>
	private List<string> _modes = [null];

	private bool _open;

	private IReadOnlyList<HistoryRow> _runs = [];

	private string _search = "";

	private HistorySort _sort = HistorySort.Date;

	private HuntMedal? _target;

	private List<HuntMedal?> _targets = [null];

	private TrophyTier? _tier;

	/// <summary>The trophies the runs earned, by name, after null for all.</summary>
	private List<TrophyKind> _trophies = [null];

	private TrophyKind _trophy;

	/// <summary>Whether it leaves any run out.</summary>
	public bool Narrows => NarrowsByChoice || _search.Trim().Length > 0;

	private bool NarrowsByChoice => _mode != null || _target != null || _tier != null || _trophy != null;

	public IReadOnlyList<HistoryRow> Apply()
	{
		IEnumerable<HistoryRow> shown = _runs.Where(Shows);
		IOrderedEnumerable<HistoryRow> sorted = _ascending ? shown.OrderBy(SortKey) : shown.OrderByDescending(SortKey);

		return sorted.ThenByDescending(run => run.Record.EndedAt).ToList();
	}

	/// <summary>The search, the button that shows every run again, and the one that opens the filters.</summary>
	/// <returns>Whether the list is another one now.</returns>
	public bool DrawBar(ImGui gui)
	{
		ImRect row = UiMetrics.ButtonRow(gui);
		float gap = gui.Style.Layout.InnerSpacing;
		ImRect filters = new(row.Right - row.H, row.Y, row.H, row.H);
		ImRect reset = new(filters.X - gap - row.H, row.Y, row.H, row.H);
		bool searched = DrawSearch(gui, new ImRect(row.X, row.Y, reset.X - gap - row.X, row.H));
		bool opened = DrawFilterButton(gui, filters);

		return DrawReset(gui, reset) || searched || opened;
	}

	/// <summary>The filters and the sorting, while they are open.</summary>
	/// <returns>Whether the list is another one now.</returns>
	public bool DrawChoices(ImGui gui)
	{
		if (!_open)
		{
			return false;
		}

		(string, HuntMedal?, TrophyTier?, TrophyKind, HistorySort, bool) before = Choices();

		_sort = UiFields.Dropdown(gui, "Sort by", _sort, _sorts, SortName, null);
		_ascending = UiFields.Choice(gui, "Order", _ascending, _orders, OrderName, null);
		_mode = UiFields.Dropdown(gui, "Gamemode", _mode, _modes, mode => mode ?? _all, null);
		_target = UiFields.Dropdown(gui, "Target", _target, _targets, TargetName, null);
		_tier = UiFields.Dropdown(gui, "Trophy Tier", _tier, _tiers, tier => tier?.ToString() ?? _all, null);
		_trophy = UiFields.Dropdown(gui, "Trophy", _trophy, _trophies, trophy => trophy?.Title ?? _all, null);

		return DrawReveal(gui) || before != Choices();
	}

	/// <summary>The runs there are. A choice none of them has any more is dropped.</summary>
	public void Read(IReadOnlyList<HistoryRow> runs)
	{
		_runs = runs;
		_modes = [null, .. runs.Select(run => run.Gamemode).Distinct().OrderBy(mode => mode)];
		_targets = [null, .. runs.Select(run => (HuntMedal?)run.Goal).Distinct().OrderBy(medal => medal)];
		_mode = _modes.Contains(_mode) ? _mode : null;
		_target = _targets.Contains(_target) ? _target : null;
		ReadTrophies();
	}

	/// <summary>How many runs are in the list, and what sorts them.</summary>
	public string Summary(int shown)
	{
		string count = Narrows ? $"{UiNumbers.Text(shown)} of {UiNumbers.Text(_runs.Count)}" : UiNumbers.Text(shown);

		return $"{count} {(_runs.Count == 1 ? "hunt" : "hunts")}, sorted by {SortName(_sort)}";
	}

	private static string SortName(HistorySort sort)
	{
		return sort switch
		{
			HistorySort.TrophyRarity => "Trophy Rarity",
			HistorySort.TimeDriven => "Time Driven",
			_ => sort.ToString(),
		};
	}

	private static string TargetName(HuntMedal? target)
	{
		return target == null ? _all : RunSettings.NameOf(target.Value);
	}

	private (string, HuntMedal?, TrophyTier?, TrophyKind, HistorySort, bool) Choices()
	{
		return (_mode, _target, _tier, _trophy, _sort, _ascending);
	}

	/// <summary>Gray, and blue while the filters are open or leave runs out.</summary>
	private bool DrawFilterButton(ImGui gui, ImRect rect)
	{
		Color32 color = _open || NarrowsByChoice ? Color.Style.Action.Skip : Color.Style.Text.Muted;

		if (!UiWidgets.GlyphButton(gui, rect, UiIcon.Sliders, color, true))
		{
			return false;
		}

		_open = !_open;

		return true;
	}

	/// <summary>Shows every run again. The order stays.</summary>
	private bool DrawReset(ImGui gui, ImRect rect)
	{
		if (!Narrows || !UiWidgets.GlyphButton(gui, rect, UiIcon.Restart, Color.Style.Action.Restart, true))
		{
			return false;
		}

		_search = "";
		_mode = null;
		_target = null;
		_tier = null;
		_trophy = null;

		return true;
	}

	/// <summary>Reveal Mythics, once a run earned one.</summary>
	private bool DrawReveal(ImGui gui)
	{
		if (!_runs.Any(run => run.Trophies.Any(kind => kind.Tier == TrophyTier.Mythic)) ||
		    !MythicSwitch.Draw(gui, UiMetrics.ButtonRow(gui)))
		{
			return false;
		}

		ReadTrophies();

		return true;
	}

	private bool DrawSearch(ImGui gui, ImRect rect)
	{
		bool changed = gui.TextEdit(ref _search, rect, false);

		if (_search.Length == 0)
		{
			UiText.Centre(
				gui,
				"Search gamemode, code, date, level or trophy",
				Color.Style.Text.Muted,
				rect,
				gui.Style.Layout.TextSize
			);
		}

		return changed;
	}

	/// <summary>Every word typed is somewhere in the run: its mode, code, date, target, levels, their authors or its trophies.</summary>
	private bool Matches(HistoryRow run)
	{
		string[] words = _search.Split([' '], StringSplitOptions.RemoveEmptyEntries);

		if (words.Length == 0)
		{
			return true;
		}

		IEnumerable<string> trophies = run.Trophies.Where(kind => !kind.Hidden).Select(kind => kind.Title);
		IEnumerable<string> levels = (run.Record.Levels ?? []).Select(level => $"{level.Name} {level.Author}");
		string text = $"{run.When} {run.Gamemode} {run.Record.RuleCode} {RunSettings.NameOf(run.Goal)} " +
		              $"{string.Join(" ", trophies)} {string.Join(" ", levels)}";

		return words.All(word => text.IndexOf(word, StringComparison.OrdinalIgnoreCase) >= 0);
	}

	private string OrderName(bool ascending)
	{
		if (_sort == HistorySort.Date)
		{
			return ascending ? "Oldest First" : "Newest First";
		}

		return ascending ? "Lowest First" : "Highest First";
	}

	private void ReadTrophies()
	{
		List<TrophyKind> earned = _runs.SelectMany(run => run.Trophies)
			.Where(kind => !kind.Hidden)
			.GroupBy(kind => kind.Title)
			.Select(kinds => kinds.First())
			.OrderBy(kind => kind.Title)
			.ToList();

		_trophies = [null, .. earned];
		_trophy = _trophies.FirstOrDefault(kind => kind != null && kind.Title == _trophy?.Title);
	}

	private bool Shows(HistoryRow run)
	{
		if ((_mode != null && run.Gamemode != _mode) || (_target != null && run.Goal != _target))
		{
			return false;
		}

		if (_tier != null && run.Trophies.All(kind => kind.Tier != _tier))
		{
			return false;
		}

		if (_trophy != null && run.Trophies.All(kind => kind.Title != _trophy.Title))
		{
			return false;
		}

		return Matches(run);
	}

	private double SortKey(HistoryRow run)
	{
		return _sort switch
		{
			HistorySort.Medals => run.AuthorMedals,
			HistorySort.Trophies => run.Trophies.Count,
			HistorySort.TrophyRarity => run.Trophies.Sum(kind => Math.Pow(_tierWeight, (int)kind.Tier)),
			HistorySort.Levels => run.Record.LevelsPlayed,
			HistorySort.TimeDriven => run.Record.DrivenMs,
			_ => run.Record.EndedAt.Ticks,
		};
	}
}
