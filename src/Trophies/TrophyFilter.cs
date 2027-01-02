using System;
using System.Collections.Generic;
using System.Linq;
using AuthorTimeHunting.Gamemodes;
using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.Util;
using Imui.Controls;
using Imui.Core;
using UnityEngine;

namespace AuthorTimeHunting.Trophies;

/// <summary>
///     Which trophies the collection shows and in what order: the search, the tags, the filter, the groups and the
///     sorting. It never tells anything about a mythic trophy not earned yet.
/// </summary>
public class TrophyFilter
{
	private static readonly bool?[] _states = [null, true, false];

	private static readonly bool[] _groupings = [true, false];

	private static readonly TrophySort[] _sorts = [TrophySort.Rarity, TrophySort.Name, TrophySort.Newest, TrophySort.MostEarned];

	private readonly List<TrophyTag> _levels = [new(TrophyKind.RandomTag)];

	private readonly List<TrophyTag> _places =
	[
		new(TrophyCatalog.NameOf(TrophyPlace.Everywhere)), new(TrophyCatalog.NameOf(TrophyPlace.Singleplayer)),
		new(TrophyCatalog.NameOf(TrophyPlace.Multiplayer)),
	];

	/// <summary>Every medal a hunt can go for, also the ones no trophy needs yet.</summary>
	private readonly List<TrophyTag> _targets = RunSettings.Ladder.Where(medal => medal != HuntMedal.AnyTime)
		.Select(medal => new TrophyTag(medal))
		.ToList();

	/// <summary>Only the earned ones, only the others, or null for both.</summary>
	private bool? _earned;

	private string _search = "";

	private TrophySort _sort = TrophySort.Rarity;

	/// <summary>Whether it leaves any trophy out.</summary>
	public bool Narrows => _earned != null || NarrowsByCard;

	/// <summary>Whether a tag or Show leaves trophies out, which only the open filters tell.</summary>
	public bool NarrowsByChoice => _earned != null || Tags.Any(tag => tag.Wanted != null);

	/// <summary>Whether every tier stands under its own heading, sorted within itself.</summary>
	public bool ByTier { get; private set; } = true;

	/// <summary>Whether it leaves trophies out by what their card says, which a secret one never tells.</summary>
	private bool NarrowsByCard => Tags.Any(tag => tag.Wanted != null) || _search.Trim().Length > 0;

	private IEnumerable<TrophyTag> Tags => _places.Concat(_levels).Concat(_targets);

	public List<TrophyKind> Apply(IEnumerable<TrophyKind> kinds, TrophyCabinet cabinet)
	{
		return Sorted(kinds.Where(kind => Shows(kind, cabinet.Of(kind.Title))), cabinet).ToList();
	}

	/// <summary>The rows of tags, the filter, the groups and the sorting. Says whether one changed.</summary>
	public bool DrawChoices(ImGui gui)
	{
		(bool?, bool, TrophySort) before = (_earned, ByTier, _sort);
		bool places = DrawTags(gui, "Tags", _places.Concat(_levels).ToList());
		bool targets = DrawTags(gui, "Minimum Target", _targets);

		_earned = UiFields.Dropdown(gui, "Show", _earned, _states, StateName, null);
		ByTier = UiFields.Choice(gui, "Group by", ByTier, _groupings, GroupName, null);
		_sort = UiFields.Dropdown(gui, "Sort by", _sort, _sorts, SortName, null);

		return places || targets || before != (_earned, ByTier, _sort);
	}

	/// <summary>The search field. Says whether its text changed.</summary>
	public bool DrawSearch(ImGui gui, ImRect rect)
	{
		bool changed = gui.TextEdit(ref _search, rect, false);

		if (_search.Length == 0)
		{
			UiText.Centre(gui, "Search trophies", Color.Style.Text.Muted, rect, gui.Style.Layout.TextSize);
		}

		return changed;
	}

	/// <summary>Shows every trophy again. The groups and the order stay.</summary>
	public void Reset()
	{
		foreach (TrophyTag tag in Tags)
		{
			tag.Reset();
		}

		_earned = null;
		_search = "";
	}

	private static bool DrawTags(ImGui gui, string label, IReadOnlyList<TrophyTag> tags)
	{
		ImRect row = UiMetrics.ButtonRow(gui);
		ImRect labelRect = row.TakeLeft(UiMetrics.LabelWidth(row.W), out ImRect buttons);
		bool changed = false;

		UiText.Left(gui, label, Color.Style.Text.Muted, labelRect);

		for (int index = 0; index < tags.Count; index++)
		{
			changed |= tags[index].Draw(gui, UiWidgets.Column(gui, buttons, index, tags.Count));
		}

		return changed;
	}

	/// <summary>
	///     Tags that rule each other out: the trophy has none of the excluded ones, and one of the included ones if there
	///     are any.
	/// </summary>
	private static bool Fits(TrophyKind kind, List<TrophyTag> tags)
	{
		if (tags.Any(tag => tag.Wanted == false && tag.IsOn(kind)))
		{
			return false;
		}

		return tags.All(tag => tag.Wanted != true) || tags.Any(tag => tag.Wanted == true && tag.IsOn(kind));
	}

	private static string GroupName(bool byTier)
	{
		return byTier ? "Tier" : "None";
	}

	private static bool IsSecret(TrophyKind kind, TrophyRecord record)
	{
		return kind.Hidden || (kind.Tier == TrophyTier.Mythic && record == null);
	}

	private static string SortName(TrophySort sort)
	{
		return sort == TrophySort.MostEarned ? "Most Earned" : sort.ToString();
	}

	private static string StateName(bool? earned)
	{
		return earned switch
		{
			true => "Earned",
			false => "Not Earned",
			_ => "All",
		};
	}

	private static string TargetText(HuntMedal medal)
	{
		return $"{TrophyKind.MinimumTargetTag} {RunSettings.LabelOf(medal)} {RunSettings.NameOf(medal)}";
	}

	/// <summary>Every word typed is somewhere on the card: in its name, how to earn it, its tier or its tags.</summary>
	private bool Matches(TrophyKind kind)
	{
		string target = kind.MinimumTarget == null ? "" : TargetText(kind.MinimumTarget.Value);
		string card = $"{kind.Title} {kind.HowTo} {kind.Tier} {string.Join(" ", kind.Tags)} {target}";

		return _search.Split([' '], StringSplitOptions.RemoveEmptyEntries)
			.All(word => card.IndexOf(word, StringComparison.OrdinalIgnoreCase) >= 0);
	}

	private bool Shows(TrophyKind kind, TrophyRecord record)
	{
		if (_earned != null && _earned != (record != null))
		{
			return false;
		}

		if (IsSecret(kind, record))
		{
			return !NarrowsByCard;
		}

		return Fits(kind, _places) && Fits(kind, _levels) && Fits(kind, _targets) && Matches(kind);
	}

	private IEnumerable<TrophyKind> Sorted(IEnumerable<TrophyKind> kinds, TrophyCabinet cabinet)
	{
		return _sort switch
		{
			TrophySort.Name => kinds.OrderBy(kind => IsSecret(kind, cabinet.Of(kind.Title)))
				.ThenBy(kind => kind.Title, StringComparer.OrdinalIgnoreCase),
			TrophySort.Newest => kinds.OrderByDescending(kind => cabinet.Of(kind.Title)?.LastEarned ?? DateTime.MinValue),
			TrophySort.MostEarned => kinds.OrderByDescending(kind => cabinet.Of(kind.Title)?.Count ?? 0),
			_ => kinds.OrderByDescending(kind => kind.Tier),
		};
	}
}
