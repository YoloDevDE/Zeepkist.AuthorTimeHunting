using System.Collections.Generic;
using AuthorTimeHunting.Gamemodes;
using AuthorTimeHunting.Hud;
using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.Util;
using Imui.Controls;
using Imui.Core;
using UnityEngine;

namespace AuthorTimeHunting.Duel;

/// <summary>The horizontal Duel Progress: the players one under the other, each with the Hunt Bar's timeline.</summary>
public static class DuelRows
{
	/// <summary>The row of "#1" over the name.</summary>
	private const float _rankRows = 0.9f;

	private const float _nameRows = 1.2f;

	private const float _barRows = 0.4f;

	private const float _lineRows = 1.05f;

	private const float _lineSize = 0.9f;

	private const float _minuteMs = 60000f;

	/// <summary>The room between two players, in rows.</summary>
	private const float _gapRows = 0.8f;

	/// <summary>How much of their row the medals have, the skips the rest.</summary>
	private const float _targetShare = 0.6f;

	/// <summary>Clock, lead, attempts, best time.</summary>
	private static readonly float[] _numberColumns = [0.28f, 0.2f, 0.17f, 0.35f];

	/// <summary>
	///     <paramref name="budgetMs" /> is the time a whole timeline stands for. Compact tucks away the rank, the level and the
	///     cards.
	/// </summary>
	public static void Draw(ImGui gui, IReadOnlyList<DuelEntry> entries, RunSettings rules, int budgetMs, HudFolds folds)
	{
		for (int i = 0; i < entries.Count; i++)
		{
			gui.AddSpacing(i == 0 ? 0f : gui.GetRowHeight() * _gapRows);
			DrawPlayer(gui, entries[i], rules, budgetMs, folds);
		}
	}

	/// <summary>The name in its chat color, the host's with a star, and the lives.</summary>
	private static void DrawHead(ImGui gui, ImRect head, DuelEntry entry, RunSettings rules)
	{
		ImRect lives = head.TakeRight(DuelBadges.Width(head, rules.LifeCount), out ImRect name);

		DuelBadges.DrawName(gui, name, entry, 0f);
		DuelBadges.DrawLives(gui, lives, entry, rules.LifeCount);
	}

	/// <summary>What they do on which level, and the cards they have in play.</summary>
	private static void DrawLevel(ImGui gui, DuelEntry entry)
	{
		float size = gui.Style.Layout.TextSize * _lineSize;

		DuelBadges.DrawValue(gui, UiMetrics.Row(gui, _lineRows), entry.ActivityIcon, entry.LevelName, entry.ActivityColor, size);

		if (entry.Cards.Count == 0)
		{
			return;
		}

		DuelBadges.DrawCards(gui, UiMetrics.Row(gui, _lineRows), entry, size);
	}

	/// <summary>The clocks stand right under each other, so the players' time is easy to compare.</summary>
	private static void DrawNumbers(ImGui gui, ImRect row, DuelEntry entry, RunSettings rules)
	{
		float size = gui.Style.Layout.TextSize;
		ImRect lead = UiWidgets.Cell(row, _numberColumns, 1);

		DuelBadges.DrawValue(
			gui,
			UiWidgets.Cell(row, _numberColumns, 0),
			UiIcon.Stopwatch,
			entry.TimeOn(rules),
			Color.Style.Text.Strong,
			size
		);
		UiText.Draw(gui, entry.LeadOn(rules), Color.Style.Status.Positive, lead, size * _lineSize, 0f);
		DuelBadges.DrawValue(
			gui,
			UiWidgets.Cell(row, _numberColumns, 2),
			UiIcon.Repeat,
			entry.Score.Attempt.ToString(),
			Color.Style.Attempt.Number,
			size * _lineSize
		);
		DuelBadges.DrawValue(
			gui,
			UiWidgets.Cell(row, _numberColumns, 3),
			UiIcon.Trophy,
			entry.BestTime,
			Color.Style.Text.Default,
			size * _lineSize
		);
	}

	private static void DrawPlayer(ImGui gui, DuelEntry entry, RunSettings rules, int budgetMs, HudFolds folds)
	{
		folds.Draw(gui, $"Rank of {entry.Name}", () => DrawRank(gui, entry));
		DrawHead(gui, UiMetrics.Row(gui, _nameRows), entry, rules);
		UiWidgets.Timeline(gui, UiMetrics.Row(gui, _barRows), entry.TimelineOf(rules, budgetMs), _minuteMs / budgetMs);

		ImRect medals = UiMetrics.Row(gui, _lineRows);
		ImRect targets = medals.TakeLeft(medals.W * _targetShare, gui.Style.Layout.InnerSpacing, out ImRect skips);

		DuelBadges.DrawTargets(gui, targets, entry, rules);
		DuelBadges.DrawSkips(gui, skips, entry, rules);
		DrawNumbers(gui, UiMetrics.Row(gui, _lineRows), entry, rules);
		folds.Draw(gui, $"Level of {entry.Name}", () => DrawLevel(gui, entry));
	}

	private static void DrawRank(ImGui gui, DuelEntry entry)
	{
		UiText.Draw(gui, entry.RankText, entry.RankColor, UiMetrics.Row(gui, _rankRows), gui.Style.Layout.TextSize, 0f);
	}
}
