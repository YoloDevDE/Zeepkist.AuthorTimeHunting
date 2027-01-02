using System.Collections.Generic;
using AuthorTimeHunting.History;
using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.Util;
using Imui.Controls;
using Imui.Core;
using UnityEngine;

namespace AuthorTimeHunting.Recap;

/// <summary>
///     A run's levels as one card across the page: how many, and a block in each one's color. Pressed, the page lists
///     them all.
/// </summary>
public static class LevelsBar
{
	/// <summary>How tall the card is, in rows.</summary>
	public const float Rows = 2.6f;

	/// <summary>The card in <paramref name="tile" />. True when it was pressed.</summary>
	public static bool Draw(ImGui gui, ImRect tile, IReadOnlyList<LevelRow> levels)
	{
		float pad = gui.Style.Layout.Spacing * 2f;

		gui.Canvas.Rect(tile, Color.Style.Surface.Panel, tile.H * 0.15f);

		bool pressed = UiWidgets.Clickable(gui, tile);

		Paint(gui, tile.WithPadding(pad), levels, gui.Style.Layout.TextSize);

		return pressed;
	}

	/// <summary>The title and the count on the left, a block for every level on the right.</summary>
	private static void Paint(ImGui gui, ImRect inner, IReadOnlyList<LevelRow> levels, float text)
	{
		ImRect words = new(inner.X, inner.Y, inner.W * 0.3f, inner.H);
		ImRect strip = new(words.Right, inner.Y + inner.H * 0.25f, inner.W - words.W, inner.H * 0.5f);
		string count = levels.Count == 1 ? "1 level" : $"{UiNumbers.Text(levels.Count)} levels";

		UiText.Draw(
			gui,
			"LEVELS",
			Color.Style.Text.Section,
			new ImRect(words.X, words.Center.y, words.W, words.H * 0.5f),
			text * 0.8f,
			0f
		);
		UiText.Draw(
			gui,
			$"{count}  -  press to list them",
			Color.Style.Text.Muted,
			new ImRect(words.X, words.Y, words.W, words.H * 0.5f),
			text * 0.9f,
			0f
		);

		if (levels.Count == 0)
		{
			return;
		}

		float gap = gui.Style.Layout.Spacing * 0.5f;
		float width = Mathf.Min(strip.H * 1.6f, (strip.W - gap * (levels.Count - 1)) / levels.Count);
		float left = strip.Right - levels.Count * (width + gap) + gap;

		for (int i = 0; i < levels.Count; i++)
		{
			gui.Canvas.Rect(
				new ImRect(left + i * (width + gap), strip.Y, width, strip.H),
				levels[i].StatusColour,
				strip.H * 0.2f
			);
		}
	}
}
