using System;
using System.Linq;
using AuthorTimeHunting.Service;
using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.Util;
using Imui.Controls;
using Imui.Core;
using UnityEngine;

namespace AuthorTimeHunting.Menu;

/// <summary>
///     The page a playlist hunt gets its levels on: any number of saved playlists, single levels, and the rules for
///     what comes when.
/// </summary>
public class PlaylistPicker
{
	private const int _perPage = 10;

	/// <summary>How much of the row over the tabs says what is picked, beside the button.</summary>
	private const float _summaryShare = 0.6f;

	private static readonly PickTab[] _tabs = [PickTab.Playlists, PickTab.Levels, PickTab.Rules];

	private readonly LevelPicker _levels = new();

	private readonly UiPager _pager = new(_perPage);

	private readonly UiScrollColumn _rows = new();

	private readonly UiTabs _tabBar = new();

	private PickTab _tab = PickTab.Playlists;

	private static PlaylistPicks Picks => Plugin.Instance.Services.PlaylistPicks;

	/// <summary><paramref name="rules" /> draws the last tab. The button starts the hunt if it <paramref name="starts" />.</summary>
	/// <returns>True once the button was pressed: the picks are made.</returns>
	public bool Draw(ImGui gui, Action rules, bool starts)
	{
		ImRect view = gui.AddLayoutRect(gui.GetLayoutWidth(), gui.GetLayoutHeight());
		ImRect column = new(view.X, view.Y, view.W - UiScrollColumn.Aside(gui), view.H);
		bool done = false;

		_rows.Draw(gui, column, view, () => done = DrawHeader(gui, starts), () => DrawTab(gui, rules));

		return done;
	}

	/// <summary>Reads the playlists again and turns to the first picked one.</summary>
	public void Open()
	{
		Picks.Reload();
		_pager.Show(Picks.Saved.ToList().FindIndex(playlist => Picks.PlaceOf(playlist) > 0));
	}

	private static bool DrawDone(ImGui gui, ImRect rect)
	{
		return UiWidgets.IconButton(gui, rect, UiIcon.Check, "Done", Color.Style.Action.Resume);
	}

	private static void DrawPlaylist(ImGui gui, PlaylistSaveJSON playlist)
	{
		int place = Picks.PlaceOf(playlist);
		string levels = $"{playlist.levels.Count} {UiNumbers.Noun(playlist.levels.Count, "level")}";

		if (!PickRow.Draw(gui, playlist.name, place > 0 ? $"No. {place}, {levels}" : levels, place > 0))
		{
			return;
		}

		Picks.Toggle(playlist);
	}

	/// <summary>Held, like everything that starts a hunt. Gray until something is picked.</summary>
	private static bool DrawStart(ImGui gui, ImRect rect, bool picked)
	{
		return UiHold.Button(
			gui,
			rect,
			"Hold Start Hunt to start it",
			UiHold.StartSeconds,
			() => UiWidgets.IconButton(gui, rect, UiIcon.Play, "Start Hunt", Color.Style.Action.Resume, picked)
		) && picked;
	}

	private static string Summary(PlaylistSaveJSON picked)
	{
		return $"{picked.name}: {picked.levels.Count} {UiNumbers.Noun(picked.levels.Count, "level")}";
	}

	private static string TabName(PickTab tab)
	{
		return tab switch
		{
			PickTab.Levels => "Single Levels",
			PickTab.Rules => "Order and End",
			_ => "Playlists",
		};
	}

	/// <summary>How many levels are picked, the button that is done with picking, and the tabs.</summary>
	private bool DrawHeader(ImGui gui, bool starts)
	{
		PlaylistSaveJSON picked = Picks.Picked();
		ImRect row = UiMetrics.ButtonRow(gui);
		ImRect summary = row.TakeLeft(row.W * _summaryShare, UiMetrics.Gap(gui), out ImRect button);
		string words = picked == null ? "Pick playlists or single levels." : Summary(picked);

		UiText.Draw(
			gui,
			words,
			Color.Style.Text.Strong,
			summary,
			UiText.Fit(gui, words, gui.Style.Layout.TextSize, summary.W),
			0f
		);

		bool done = starts ? DrawStart(gui, button, picked != null) : DrawDone(gui, button);

		gui.AddSpacing(UiMetrics.Gap(gui));

		PickTab open = _tabBar.Bar(gui, _tabs, _tab, TabName, _ => false);

		if (open == _tab)
		{
			return done;
		}

		_tab = open;
		_rows.ToTop();

		return done;
	}

	/// <summary>The saved playlists. A click picks one or takes it out again; several drive one after the other.</summary>
	private void DrawPlaylists(ImGui gui)
	{
		if (Picks.Saved.Count == 0)
		{
			UiText.Paragraph(
				gui,
				"No saved playlist has a workshop level. Make one in the game's playlist menu, " + "or pick single levels.",
				Color.Style.Text.Muted
			);
			return;
		}

		UiText.Paragraph(gui, "Pick as many as you like. They come in the order you picked them.", Color.Style.Text.Muted);

		foreach (PlaylistSaveJSON playlist in Picks.Saved.Skip(_pager.First).Take(_perPage).ToList())
		{
			DrawPlaylist(gui, playlist);
		}

		_pager.Draw(gui, Picks.Saved.Count);
	}

	/// <summary>The rows of the open tab, in its folder.</summary>
	private bool DrawTab(ImGui gui, Action rules)
	{
		_tabBar.Begin(gui);

		switch (_tab)
		{
			case PickTab.Levels:
				_levels.Draw(gui);
				break;
			case PickTab.Rules:
				rules();
				break;
			default:
				DrawPlaylists(gui);
				break;
		}

		_tabBar.End(gui);

		return true;
	}
}
