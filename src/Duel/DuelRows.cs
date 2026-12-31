using System.Collections.Generic;
using AuthorTimeHunting.Gamemodes;
using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.Util;
using Imui.Controls;
using Imui.Core;
using UnityEngine;

namespace AuthorTimeHunting.Duel;

/// <summary>The horizontal Duel Progress: the players one under the other, each with the Hunt Bar's timeline.</summary>
public static class DuelRows
{
	private const string _you = "You ";

	private const string _versus = "vs ";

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

	/// <summary><paramref name="budgetMs" /> is the time a whole timeline stands for.</summary>
	public static void Draw(ImGui gui, IReadOnlyList<DuelEntry> entries, RunSettings rules, int budgetMs)
	{
		for (int i = 0; i < entries.Count; i++)
		{
			gui.AddSpacing(i == 0 ? 0f : gui.GetRowHeight() * _gapRows);
			DrawPlayer(gui, entries[i], rules, budgetMs);
		}
	}

	private static void DrawPlayer(ImGui gui, DuelEntry entry, RunSettings rules, int budgetMs)
	{
		float size = gui.Style.Layout.TextSize;

		DrawHead(gui, UiMetrics.Row(gui, _nameRows), entry, rules);
		UiWidgets.Timeline(gui, UiMetrics.Row(gui, _barRows), entry.TimelineOf(budgetMs), _minuteMs / budgetMs);

		ImRect medals = UiMetrics.Row(gui, _lineRows);
		ImRect targets = medals.TakeLeft(medals.W * _targetShare, gui.Style.Layout.InnerSpacing, out ImRect skips);

		DuelBadges.DrawTargets(gui, targets, entry, rules);
		DuelBadges.DrawSkips(gui, skips, entry, rules);
		DrawNumbers(gui, UiMetrics.Row(gui, _lineRows), entry, rules);
		DuelBadges.DrawValue(gui, UiMetrics.Row(gui, _lineRows), entry.ActivityIcon, entry.LevelName, entry.ActivityColor,
			size * _lineSize);

		if (entry.Cards.Count == 0)
		{
			return;
		}

		DuelBadges.DrawCards(gui, UiMetrics.Row(gui, _lineRows), entry, size * _lineSize);
	}

	/// <summary>"You (Timo)" or "vs Akane" with the name in its chat color, the badge of who is ahead, and the lives.</summary>
	private static void DrawHead(ImGui gui, ImRect head, DuelEntry entry, RunSettings rules)
	{
		float size = gui.Style.Layout.TextSize;
		string before = entry.Own ? _you : _versus;
		string shown = entry.Own ? $"({entry.Name})" : entry.Name;
		ImRect lives = head.TakeRight(DuelBadges.Width(head, rules.LifeCount), out ImRect rest);
		ImRect leader = rest.TakeRight(head.H, out ImRect words);
		ImRect first = words.TakeLeft(UiText.Width(gui, before, size), gui.Style.Layout.InnerSpacing, out ImRect name);

		UiText.Draw(gui, before, entry.Own ? Color.Style.Text.Strong : Color.Style.Text.Muted, first, size, 0f);
		UiText.Draw(gui, shown, entry.NameColor, name, UiText.Fit(gui, shown, size, name.W), 0f);
		DuelBadges.DrawLeader(gui, leader, entry);
		DuelBadges.DrawLives(gui, lives, entry, rules.LifeCount);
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
}
