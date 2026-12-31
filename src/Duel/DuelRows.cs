using System;
using System.Collections.Generic;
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

	private const float _lineRows = 0.95f;

	private const float _lineSize = 0.85f;

	/// <summary>The room between two players, in rows.</summary>
	private const float _gapRows = 0.7f;

	/// <summary>How much of the name's row the count has.</summary>
	private const float _countShare = 0.3f;

	/// <summary><paramref name="full" /> is how many medals fill a bar.</summary>
	public static void Draw(ImGui gui, IReadOnlyList<DuelEntry> entries, int full, Func<DuelEntry, string> count)
	{
		for (int i = 0; i < entries.Count; i++)
		{
			gui.AddSpacing(i == 0 ? 0f : gui.GetRowHeight() * _gapRows);
			DrawPlayer(gui, entries[i], full, count(entries[i]));
		}
	}

	private static void DrawPlayer(ImGui gui, DuelEntry entry, int full, string count)
	{
		float size = gui.Style.Layout.TextSize;
		ImRect head = UiMetrics.Row(gui, _nameRows);
		ImRect name = new(head.X, head.Y, head.W * (1f - _countShare), head.H);

		UiText.Draw(gui, entry.Name, entry.NameColor, name, UiText.Fit(gui, entry.Name, size, name.W), 0f);
		UiText.Right(gui, count, Color.Style.Text.Strong, head, size);
		DrawBar(gui, UiMetrics.Row(gui, _barRows), entry, full);
		DrawLine(gui, $"{entry.Activity} - {entry.LevelName}", entry.ActivityColor);
		DrawLine(gui, $"{entry.Attempt} - {entry.Best} - {entry.LevelTime}", Color.Style.Text.Default);
		DrawLine(gui, $"{entry.Clock} - {entry.Reserve}", Color.Style.Text.Muted);

		if (entry.Score.Cards == null)
		{
			return;
		}

		DrawLine(gui, entry.Cards, Color.Style.Status.Bad);
	}

	private static void DrawLine(ImGui gui, string text, Color32 color)
	{
		ImRect row = UiMetrics.Row(gui, _lineRows);

		UiText.Draw(gui, text, color, row, UiText.Fit(gui, text, gui.Style.Layout.TextSize * _lineSize, row.W), 0f);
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
