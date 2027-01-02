using System;
using System.Collections.Generic;
using System.Linq;
using AuthorTimeHunting.Gamemodes;
using AuthorTimeHunting.Hud;
using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.Util;
using Imui.Controls;
using Imui.Core;
using UnityEngine;

namespace AuthorTimeHunting.Duel;

/// <summary>
///     The vertical Duel Progress: "Timo vs Akane" side by side, each with the Hunt Bar's timeline standing up and their state
///     under it.
/// </summary>
public static class DuelColumns
{
	private const string _versus = "vs";

	/// <summary>The row of "#1" and "#2" over the names.</summary>
	private const float _rankRows = 1f;

	private const float _nameRows = 1.1f;

	private const float _barRows = 5f;

	/// <summary>How wide the timeline is, in rows.</summary>
	private const float _barWidth = 0.6f;

	private const float _lineRows = 1.05f;

	private const float _lineSize = 0.9f;

	/// <summary>How big the clock is, the number the players compare the most.</summary>
	private const float _clockSize = 1.25f;

	private const float _minuteMs = 60000f;

	/// <summary>The room a medal and its number take, in symbols.</summary>
	private const int _symbolsForCount = 3;

	/// <summary>The room between two columns that belongs to the "vs", in rows.</summary>
	private const float _versusRows = 0.9f;

	/// <summary>
	///     <paramref name="budgetMs" /> is the time a whole timeline stands for. Compact tucks away the ranks, the skips and
	///     everything under the clocks.
	/// </summary>
	public static void Draw(ImGui gui, IReadOnlyList<DuelEntry> entries, RunSettings rules, int budgetMs, HudFolds folds)
	{
		float size = gui.Style.Layout.TextSize;

		folds.Draw(
			gui,
			"Ranks",
			() => DrawLine(gui, entries, _rankRows, size, entry => entry.RankText, entry => entry.RankColor)
		);
		DrawNames(gui, entries);
		gui.AddSpacing(UiMetrics.Gap(gui));
		DrawBars(gui, entries, rules, budgetMs);
		gui.AddSpacing(UiMetrics.Gap(gui));
		DrawTargets(gui, entries, rules);
		DrawLives(gui, entries, rules.LifeCount);
		folds.Draw(gui, "Skips", () => DrawSkips(gui, entries, rules));
		gui.AddSpacing(UiMetrics.Gap(gui));

		DrawLine(gui, entries, _nameRows, size * _clockSize, entry => entry.TimeOn(rules), _ => Color.Style.Text.Strong);
		DrawLine(gui, entries, _lineRows, size, entry => entry.LeadOn(rules), _ => Color.Style.Status.Positive);
		folds.Draw(gui, "Level", () => DrawLevel(gui, entries, size * _lineSize));
	}

	/// <summary>What they do right now, and the number of their attempt.</summary>
	private static void DrawAttempt(ImGui gui, ImRect cell, DuelEntry entry, float size)
	{
		ImRect activity = cell.TakeLeft(cell.H, gui.Style.Layout.InnerSpacing, out ImRect attempt);

		UiIcons.Draw(gui, activity.WithPadding(cell.H * 0.1f), entry.ActivityIcon, entry.ActivityColor);
		DuelBadges.DrawValue(gui, attempt, UiIcon.Repeat, entry.Score.Attempt.ToString(), Color.Style.Attempt.Number, size);
	}

	private static void DrawBars(ImGui gui, IReadOnlyList<DuelEntry> entries, RunSettings rules, int budgetMs)
	{
		ImRect row = UiMetrics.Row(gui, _barRows);
		float width = gui.GetRowHeight() * _barWidth;

		for (int i = 0; i < entries.Count; i++)
		{
			ImRect cell = UiWidgets.CardColumn(gui, row, i, entries.Count);
			ImRect bar = new(cell.Center.x - width * 0.5f, cell.Y, width, cell.H);

			UiWidgets.TimelineDown(gui, bar, entries[i].TimelineOf(rules, budgetMs), _minuteMs / budgetMs);
		}
	}

	/// <summary>One row with a cell for every player.</summary>
	private static void DrawCells(ImGui gui, IReadOnlyList<DuelEntry> entries, Action<ImRect, DuelEntry> draw)
	{
		ImRect row = UiMetrics.Row(gui, _lineRows);

		for (int i = 0; i < entries.Count; i++)
		{
			draw(UiWidgets.CardColumn(gui, row, i, entries.Count), entries[i]);
		}
	}

	/// <summary>The level they are on, what they do there, their best time on it and the cards they have in play.</summary>
	private static void DrawLevel(ImGui gui, IReadOnlyList<DuelEntry> entries, float size)
	{
		DrawLine(gui, entries, _lineRows, size, entry => entry.LevelName, _ => Color.Style.Text.LevelName);
		DrawCells(gui, entries, (cell, entry) => DrawAttempt(gui, cell, entry, size));
		DrawCells(
			gui,
			entries,
			(cell, entry) => DuelBadges.DrawValue(gui, cell, UiIcon.Trophy, entry.BestTime, Color.Style.Text.Default, size)
		);

		if (entries.All(entry => entry.Cards.Count == 0))
		{
			return;
		}

		DrawCells(gui, entries, (cell, entry) => DuelBadges.DrawCards(gui, cell, entry, size));
	}

	/// <summary>The same line for every player, each in the middle of their column.</summary>
	private static void DrawLine(
		ImGui gui,
		IReadOnlyList<DuelEntry> entries,
		float rows,
		float size,
		Func<DuelEntry, string> text,
		Func<DuelEntry, Color32> color
	)
	{
		ImRect row = UiMetrics.Row(gui, rows);

		for (int i = 0; i < entries.Count; i++)
		{
			ImRect cell = UiWidgets.CardColumn(gui, row, i, entries.Count);
			string line = text(entries[i]);

			UiText.Centre(gui, line, color(entries[i]), cell, UiText.Fit(gui, line, size, cell.W));
		}
	}

	private static void DrawLives(ImGui gui, IReadOnlyList<DuelEntry> entries, int lives)
	{
		if (lives == 0)
		{
			return;
		}

		DrawCells(gui, entries, (cell, entry) => DuelBadges.DrawLives(gui, Middle(cell, lives), entry, lives));
	}

	/// <summary>"Timo vs Akane", both in their chat color and the host with a star.</summary>
	private static void DrawNames(ImGui gui, IReadOnlyList<DuelEntry> entries)
	{
		float size = gui.Style.Layout.TextSize;
		float versus = gui.GetRowHeight() * _versusRows;
		ImRect row = UiMetrics.Row(gui, _nameRows);

		for (int i = 0; i < entries.Count; i++)
		{
			DuelEntry entry = entries[i];
			ImRect cell = UiWidgets.CardColumn(gui, row, i, entries.Count);

			DuelBadges.DrawName(gui, new ImRect(cell.X + versus * 0.5f, cell.Y, cell.W - versus, cell.H), entry, 0.5f);

			if (i == 0)
			{
				continue;
			}

			float middle = cell.X - UiMetrics.Gap(gui) * 0.5f;

			UiText.Centre(
				gui,
				_versus,
				Color.Style.Text.Muted,
				new ImRect(middle - versus * 0.5f, row.Y, versus, row.H),
				size * _lineSize
			);
		}
	}

	/// <summary>Only there once somebody has such a skip.</summary>
	private static void DrawSkips(ImGui gui, IReadOnlyList<DuelEntry> entries, RunSettings rules)
	{
		if (entries.All(entry => DuelBadges.SkipsOf(entry).Count == 0))
		{
			return;
		}

		DrawCells(
			gui,
			entries,
			(cell, entry) => DuelBadges.DrawSkips(gui, Middle(cell, DuelBadges.SkipsOf(entry).Count), entry, rules)
		);
	}

	private static void DrawTargets(ImGui gui, IReadOnlyList<DuelEntry> entries, RunSettings rules)
	{
		DrawCells(
			gui,
			entries,
			(cell, entry) =>
			{
				int symbols = DuelBadges.FitsTargets(cell, rules) ? rules.EndTargets : _symbolsForCount;

				DuelBadges.DrawTargets(gui, Middle(cell, symbols), entry, rules);
			}
		);
	}

	/// <summary>The middle of a cell, just wide enough for that many symbols.</summary>
	private static ImRect Middle(ImRect cell, int symbols)
	{
		float width = Mathf.Min(cell.W, DuelBadges.Width(cell, symbols));

		return new ImRect(cell.Center.x - width * 0.5f, cell.Y, width, cell.H);
	}
}
