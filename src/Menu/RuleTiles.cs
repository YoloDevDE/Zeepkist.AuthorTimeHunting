using System.Collections.Generic;
using AuthorTimeHunting.Gamemodes;
using AuthorTimeHunting.History;
using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.Util;
using Imui.Core;
using UnityEngine;

namespace AuthorTimeHunting.Menu;

/// <summary>
///     A hunt's rules as tiles, each with its own symbol in its own color, wherever the mod shows them at a
///     glance: Create Gamemode, the Start Window and the question about an unfinished run.
/// </summary>
public static class RuleTiles
{
	/// <summary>A rule: its symbol in its own color at the left, its name small over what it is set to.</summary>
	public static void Draw(ImGui gui, ImRect tile, ReportRow rule, RunSettings setup, float hop)
	{
		Color32 accent = Accent(rule.Label);

		UiTile.Draw(gui, tile, rule.Label, rule.Value, accent, square => DrawSymbol(gui, square, rule.Label, accent, setup), hop);
	}

	/// <summary>Every rule in <paramref name="area" />. A hop runs along them from <paramref name="since" /> on.</summary>
	public static void DrawAll(
		ImGui gui,
		ImRect area,
		IReadOnlyList<ReportRow> rules,
		RunSettings setup,
		int columns,
		float since
	)
	{
		float gap = UiMetrics.Gap(gui) * 0.5f;

		for (int index = 0; index < rules.Count; index++)
		{
			Draw(gui, Place(area, index, rules.Count, columns, gap), rules[index], setup, UiMotion.Wave(since, index));
		}
	}

	/// <summary>Where a tile goes in the area. The last row spreads over the whole width, however few are in it.</summary>
	public static ImRect Place(ImRect area, int index, int count, int columns, float gap)
	{
		int rows = Rows(count, columns);
		int row = index / columns;
		int inRow = Mathf.Min(columns, count - row * columns);
		float width = (area.W - gap * (inRow - 1)) / inRow;
		float height = (area.H - gap * (rows - 1)) / rows;

		return new ImRect(area.X + index % columns * (width + gap), area.Top - row * (height + gap) - height, width, height);
	}

	/// <summary>How many rows of up to <paramref name="columns" /> tiles <paramref name="count" /> rules take.</summary>
	public static int Rows(int count, int columns)
	{
		return (count + columns - 1) / columns;
	}

	private static Color32 Accent(string label)
	{
		return label switch
		{
			RuleRows.PlayersLabel => Color.Style.Status.Info,
			RuleRows.ClockLabel => Color.Style.Clock.Overtime,
			RuleRows.TimeGainLabel => Color.Style.Status.Positive,
			RuleRows.EndsAfterLabel or RuleRows.CardsLabel => Color.Style.Tier.Mythic,
			RuleRows.LevelsLabel => Color.Style.Text.LevelName,
			RuleRows.PerSkipLabel or RuleRows.LivesLabel => Color.Style.Status.Bad,
			RuleRows.LevelTimeLabel => Color.Style.Clock.Overtime,
			RuleRows.FreeSkipsLabel => Color.Style.Skip.Free,
			_ => Color.Style.Tier.Epic,
		};
	}

	/// <summary>The game's own art where it has some for the rule, else a symbol in the rule's color.</summary>
	private static void DrawSymbol(ImGui gui, ImRect rect, string label, Color32 accent, RunSettings setup)
	{
		MedalArt art = Plugin.Instance.Services.Medals;

		switch (label)
		{
			case RuleRows.PerSkipLabel:
				UiWidgets.Medal(gui, rect, art.Skull, accent);
				return;
			case RuleRows.FreeSkipsLabel:
				UiWidgets.Medal(gui, rect, art.Supercoin, accent);
				return;
			case RuleRows.AttemptsLabel when setup.AttemptLimit == 1:
				UiWidgets.Medal(gui, rect, art.YannicEyes, accent);
				return;
			case RuleRows.LevelsLabel when !setup.RandomPlaylist:
				UiIcons.Draw(gui, rect, UiIcon.Playlist, accent);
				return;
			case RuleRows.PlayersLabel when !setup.HasOthers:
				UiIcons.Draw(gui, rect, UiIcon.One, accent);
				return;
			default:
				UiIcons.Draw(gui, rect, Icon(label), accent);
				return;
		}
	}

	private static UiIcon Icon(string label)
	{
		return label switch
		{
			RuleRows.PlayersLabel => UiIcon.People,
			RuleRows.ClockLabel => UiIcon.Alarm,
			RuleRows.TimeGainLabel => UiIcon.Hourglass,
			RuleRows.EndsAfterLabel => UiIcon.Flag,
			RuleRows.LevelsLabel => UiIcon.Dice,
			RuleRows.LivesLabel => UiIcon.Heart,
			RuleRows.CardsLabel => UiIcon.LayersFull,
			RuleRows.LevelTimeLabel => UiIcon.Stopwatch,
			_ => UiIcon.Repeat,
		};
	}
}
