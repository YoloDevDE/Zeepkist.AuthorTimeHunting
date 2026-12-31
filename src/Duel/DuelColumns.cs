using System;
using System.Collections.Generic;
using System.Linq;
using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.Util;
using Imui.Controls;
using Imui.Core;
using UnityEngine;

namespace AuthorTimeHunting.Duel;

/// <summary>The vertical Duel Progress: the players side by side, each with a bar that fills upward and their state under it.</summary>
public static class DuelColumns
{
	private const float _nameRows = 1.2f;

	private const float _barRows = 5f;

	/// <summary>How wide the bar is, in rows.</summary>
	private const float _barWidth = 1.2f;

	private const float _lineRows = 0.95f;

	private const float _lineSize = 0.85f;

	/// <summary>The most medals the bar still marks one by one.</summary>
	private const int _mostNotches = 20;

	private const float _notchThickness = 2f;

	/// <summary><paramref name="full" /> is how many medals fill a bar.</summary>
	public static void Draw(ImGui gui, IReadOnlyList<DuelEntry> entries, int full, Func<DuelEntry, string> count)
	{
		float size = gui.Style.Layout.TextSize;

		DrawLine(gui, entries, _nameRows, size, entry => entry.Name, entry => entry.NameColor);
		DrawLine(gui, entries, _nameRows, size, count, _ => Color.Style.Text.Strong);
		DrawBars(gui, entries, full);
		gui.AddSpacing(UiMetrics.Gap(gui));

		size *= _lineSize;
		DrawLine(gui, entries, _lineRows, size, entry => entry.Activity, entry => entry.ActivityColor);
		DrawLine(gui, entries, _lineRows, size, entry => entry.LevelName, _ => Color.Style.Text.LevelName);
		DrawLine(gui, entries, _lineRows, size, entry => entry.Attempt, _ => Color.Style.Text.Default);
		DrawLine(gui, entries, _lineRows, size, entry => entry.Best, _ => Color.Style.Text.Default);
		DrawLine(gui, entries, _lineRows, size, entry => entry.LevelTime, _ => Color.Style.Text.Default);
		gui.AddSpacing(UiMetrics.Gap(gui));
		DrawLine(gui, entries, _lineRows, size, entry => entry.Clock, _ => Color.Style.Text.Muted);
		DrawLine(gui, entries, _lineRows, size, entry => entry.Reserve, _ => Color.Style.Text.Muted);

		if (entries.All(entry => entry.Score.Cards == null))
		{
			return;
		}

		DrawLine(gui, entries, _lineRows, size, entry => entry.Cards, _ => Color.Style.Status.Bad);
	}

	/// <summary>The same line for every player, each in the middle of their column.</summary>
	private static void DrawLine(ImGui gui, IReadOnlyList<DuelEntry> entries, float rows, float size,
		Func<DuelEntry, string> text, Func<DuelEntry, Color32> color)
	{
		ImRect row = UiMetrics.Row(gui, rows);

		for (int i = 0; i < entries.Count; i++)
		{
			ImRect cell = UiWidgets.CardColumn(gui, row, i, entries.Count);
			string line = text(entries[i]);

			UiText.Centre(gui, line, color(entries[i]), cell, UiText.Fit(gui, line, size, cell.W));
		}
	}

	private static void DrawBars(ImGui gui, IReadOnlyList<DuelEntry> entries, int full)
	{
		ImRect row = UiMetrics.Row(gui, _barRows);
		float width = gui.GetRowHeight() * _barWidth;

		for (int i = 0; i < entries.Count; i++)
		{
			ImRect cell = UiWidgets.CardColumn(gui, row, i, entries.Count);
			ImRect bar = new(cell.Center.x - width * 0.5f, cell.Y, width, cell.H);

			DrawBar(gui, bar, entries[i], full);
			DrawNotches(gui, bar, full);
		}
	}

	private static void DrawBar(ImGui gui, ImRect bar, DuelEntry entry, int full)
	{
		float radius = bar.W * 0.25f;
		float share = Mathf.Clamp01((float)entry.Score.Targets / full);

		gui.Canvas.Rect(bar, Color.Style.Surface.TileHovered, radius);

		if (share <= 0f)
		{
			return;
		}

		gui.Canvas.Rect(new ImRect(bar.X, bar.Y, bar.W, bar.H * share), entry.NameColor, radius);
	}

	/// <summary>A line between every two medals.</summary>
	private static void DrawNotches(ImGui gui, ImRect bar, int full)
	{
		if (full > _mostNotches)
		{
			return;
		}

		for (int medal = 1; medal < full; medal++)
		{
			float y = bar.Y + bar.H * medal / full - _notchThickness * 0.5f;

			gui.Canvas.Rect(new ImRect(bar.X, y, bar.W, _notchThickness), Color.Style.Surface.Panel);
		}
	}
}
