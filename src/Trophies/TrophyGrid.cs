using System.Collections.Generic;
using System.Linq;
using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.Util;
using Imui.Controls;
using Imui.Core;
using UnityEngine;

namespace AuthorTimeHunting.Trophies;

/// <summary>
///     The trophies a hunt can earn as small tiles, as big as they all fit under one line. It counts the collected ones,
///     which have a check, and says how to earn the one under the pointer.
/// </summary>
public static class TrophyGrid
{
	/// <summary>How much of its tier's color a tile has, and one under the pointer.</summary>
	private const byte _tint = 60;

	private const byte _pointedTint = 130;

	/// <summary>The biggest a tile gets, in rows, when there are only a few.</summary>
	private const float _biggest = 2f;

	/// <summary>The room around a symbol and the size of the check, as a share of the tile.</summary>
	private const float _pad = 0.14f;

	private const float _checkShare = 0.42f;

	public static void Draw(ImGui gui, ImRect area, IReadOnlyList<TrophyKind> trophies)
	{
		float text = gui.Style.Layout.TextSize;
		float line = UiText.LineHeight(gui, text);
		float gap = UiMetrics.Gap(gui) * 0.5f;
		ImRect title = new(area.X, area.Top - line, area.W, line);
		ImRect room = new(area.X, area.Y, area.W, area.H - line - gap);
		float size = Fitted(room, trophies.Count, gap, gui.GetRowHeight() * _biggest);
		int columns = Mathf.Max(1, Mathf.FloorToInt((room.W + gap) / (size + gap) + 0.001f));
		TrophyKind pointed = null;

		for (int i = 0; i < trophies.Count; i++)
		{
			ImRect tile = new(room.X + i % columns * (size + gap), room.Top - size - i / columns * (size + gap), size, size);
			bool under = tile.Contains(gui.Input.MousePosition);

			DrawTile(gui, tile, trophies[i], under);
			pointed = under ? trophies[i] : pointed;
		}

		DrawTitle(gui, title, trophies, pointed);
	}

	private static void DrawTile(ImGui gui, ImRect tile, TrophyKind trophy, bool pointed)
	{
		Color32 tier = TrophyCatalog.ColorOf(trophy.Tier);

		gui.Canvas.Rect(tile, new Color32(tier.r, tier.g, tier.b, pointed ? _pointedTint : _tint), tile.H * 0.2f);
		AwardChips.DrawSymbol(gui, tile.WithPadding(tile.H * _pad), trophy, tier, trophy.Hidden);

		if (!IsCollected(trophy))
		{
			return;
		}

		float side = tile.H * _checkShare;

		UiIcons.Draw(gui, new ImRect(tile.Right - side, tile.Y, side, side), UiIcon.Check, Color.Style.Status.Good);
	}

	/// <summary>The heading, and beside it the trophy under the pointer, or how many are collected.</summary>
	private static void DrawTitle(ImGui gui, ImRect row, IReadOnlyList<TrophyKind> trophies, TrophyKind pointed)
	{
		const string heading = "ELIGIBLE TROPHIES";
		float text = gui.Style.Layout.TextSize;
		float width = UiText.Width(gui, heading, text * UiWidgets.HeadingSize);
		ImRect name = row.TakeLeft(width, UiMetrics.Gap(gui) * 2f, out ImRect words);

		UiWidgets.Heading(gui, name, heading);

		if (pointed != null)
		{
			string how = $"{pointed.ShownTitle}: {pointed.ShownHowTo}";

			UiText.Draw(gui, how, TrophyCatalog.ColorOf(pointed.Tier), words, UiText.Fit(gui, how, text, words.W), 1f);
			return;
		}

		int collected = trophies.Count(IsCollected);

		UiText.Draw(
			gui,
			$"{UiNumbers.Text(collected)} of {UiNumbers.Text(trophies.Count)} collected",
			Color.Style.Text.Default,
			words,
			text,
			1f
		);
	}

	/// <summary>The biggest square of which <paramref name="count" /> fit into the room.</summary>
	private static float Fitted(ImRect room, int count, float gap, float biggest)
	{
		for (int columns = 1; columns <= count; columns++)
		{
			float size = Mathf.Min(biggest, (room.W - gap * (columns - 1)) / columns);
			int rows = (count + columns - 1) / columns;

			if (rows * (size + gap) - gap <= room.H)
			{
				return size;
			}
		}

		return Mathf.Min(biggest, room.H);
	}

	private static bool IsCollected(TrophyKind trophy)
	{
		return Plugin.Instance.Services.Trophies.Of(trophy.Title) != null;
	}
}
