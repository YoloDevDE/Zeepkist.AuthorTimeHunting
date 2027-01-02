using System.Collections.Generic;
using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.Util;
using Imui.Controls;
using Imui.Core;
using UnityEngine;

namespace AuthorTimeHunting.Trophies;

/// <summary>
///     A run's trophies as a line of small symbols, each on a tile in its tier's color, and how many more there are
///     when they do not all fit. A mythic that is not revealed is a "?".
/// </summary>
public static class TrophyStrip
{
	/// <summary>How much of its tier's color a tile has.</summary>
	private const byte _tint = 60;

	/// <summary>The room between two tiles and around a symbol, in heights of the strip.</summary>
	private const float _gap = 0.2f;

	private const float _pad = 0.12f;

	public static void Draw(ImGui gui, ImRect rect, IReadOnlyList<TrophyKind> trophies)
	{
		float size = rect.H;
		float step = size * (1f + _gap);
		int fit = Mathf.Max(1, Mathf.FloorToInt((rect.W + size * _gap) / step));
		int shown = trophies.Count > fit ? fit - 1 : trophies.Count;

		for (int i = 0; i < shown; i++)
		{
			DrawTile(gui, new ImRect(rect.X + i * step, rect.Y, size, size), trophies[i]);
		}

		if (shown == trophies.Count)
		{
			return;
		}

		UiText.Centre(
			gui,
			$"+{UiNumbers.Text(trophies.Count - shown)}",
			Color.Style.Text.Default,
			new ImRect(rect.X + shown * step, rect.Y, size, size),
			gui.Style.Layout.TextSize
		);
	}

	private static void DrawTile(ImGui gui, ImRect tile, TrophyKind trophy)
	{
		Color32 tier = TrophyCatalog.ColorOf(trophy.Tier);

		gui.Canvas.Rect(tile, new Color32(tier.r, tier.g, tier.b, _tint), tile.H * 0.2f);
		AwardChips.DrawSymbol(gui, tile.WithPadding(tile.H * _pad), trophy, tier, trophy.Hidden);
	}
}
