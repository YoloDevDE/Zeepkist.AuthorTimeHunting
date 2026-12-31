using System.Collections.Generic;
using AuthorTimeHunting.Gamemodes;
using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.Util;
using Imui.Controls;
using Imui.Core;
using UnityEngine;

namespace AuthorTimeHunting.Duel;

/// <summary>The horizontal Duel Progress: the players one under the other, each with a bar that fills to the right.</summary>
public static class DuelRows
{
	private const float _nameRows = 1.2f;

	private const float _barRows = 0.5f;

	private const float _lineRows = 1.05f;

	private const float _lineSize = 0.9f;

	/// <summary>The room between two players, in rows.</summary>
	private const float _gapRows = 0.8f;

	/// <summary>How much of the name's row the count has.</summary>
	private const float _countShare = 0.2f;

	/// <summary>Clock, lead, attempts, best time.</summary>
	private static readonly float[] _numberColumns = [0.27f, 0.17f, 0.17f, 0.39f];

	/// <summary><paramref name="full" /> is how many medals fill a bar.</summary>
	public static void Draw(ImGui gui, IReadOnlyList<DuelEntry> entries, RunSettings rules, int full)
	{
		for (int i = 0; i < entries.Count; i++)
		{
			gui.AddSpacing(i == 0 ? 0f : gui.GetRowHeight() * _gapRows);
			DrawPlayer(gui, entries[i], rules, full);
		}
	}

	private static void DrawPlayer(ImGui gui, DuelEntry entry, RunSettings rules, int full)
	{
		float size = gui.Style.Layout.TextSize;

		DrawHead(gui, UiMetrics.Row(gui, _nameRows), entry, rules);
		DrawBar(gui, UiMetrics.Row(gui, _barRows), entry, full);
		DuelBadges.DrawLevels(gui, UiMetrics.Row(gui, _lineRows), entry, rules);
		DrawNumbers(gui, UiMetrics.Row(gui, _lineRows), entry, rules);
		DuelBadges.DrawValue(gui, UiMetrics.Row(gui, _lineRows), entry.ActivityIcon, entry.LevelName, entry.ActivityColor,
			size * _lineSize);

		if (entry.Cards.Count == 0)
		{
			return;
		}

		DuelBadges.DrawCards(gui, UiMetrics.Row(gui, _lineRows), entry, size * _lineSize);
	}

	/// <summary>The name, the lives and the medals.</summary>
	private static void DrawHead(ImGui gui, ImRect head, DuelEntry entry, RunSettings rules)
	{
		float size = gui.Style.Layout.TextSize;
		ImRect count = head.TakeRight(head.W * _countShare, out ImRect rest);
		ImRect lives = rest.TakeRight(DuelBadges.Width(rest, rules.LifeCount), out ImRect name);

		UiText.Draw(gui, entry.Name, entry.NameColor, name, UiText.Fit(gui, entry.Name, size, name.W), 0f);
		DuelBadges.DrawLives(gui, lives, entry, rules.LifeCount);
		UiText.Right(gui, entry.CountOf(rules), Color.Style.Text.Strong, count, size);
	}

	/// <summary>The clocks stand right under each other, so the players' time is easy to compare.</summary>
	private static void DrawNumbers(ImGui gui, ImRect row, DuelEntry entry, RunSettings rules)
	{
		float size = gui.Style.Layout.TextSize;
		ImRect lead = UiWidgets.Cell(row, _numberColumns, 1);

		DuelBadges.DrawValue(gui, UiWidgets.Cell(row, _numberColumns, 0), UiIcon.Stopwatch, entry.TimeOn(rules),
			Color.Style.Text.Strong, size);
		UiText.Draw(gui, entry.LeadOn(rules), Color.Style.Status.Positive, lead, size * _lineSize, 0f);
		DuelBadges.DrawValue(gui, UiWidgets.Cell(row, _numberColumns, 2), UiIcon.Repeat, entry.Score.Attempt.ToString(),
			Color.Style.Text.Default, size * _lineSize);
		DuelBadges.DrawValue(gui, UiWidgets.Cell(row, _numberColumns, 3), UiIcon.Trophy, entry.BestTime,
			Color.Style.Text.Default, size * _lineSize);
	}

	private static void DrawBar(ImGui gui, ImRect bar, DuelEntry entry, int full)
	{
		float radius = bar.H * 0.5f;
		float share = Mathf.Clamp01((float)entry.Score.Targets / full);

		gui.Canvas.Rect(bar, Color.Style.Surface.TileHovered, radius);

		if (share <= 0f)
		{
			return;
		}

		gui.Canvas.Rect(new ImRect(bar.X, bar.Y, Mathf.Max(bar.H, bar.W * share), bar.H), entry.NameColor, radius);
	}
}
