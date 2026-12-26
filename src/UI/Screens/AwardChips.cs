using System.Collections.Generic;
using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.UI.Views;
using AuthorTimeHunting.Util;
using Imui.Controls;
using Imui.Core;
using UnityEngine;

namespace AuthorTimeHunting.UI.Screens;

/// <summary>
///     Trophies and stats as small calling cards instead of full cards, for the picture a recap is shared as: the
///     symbol in its tier's color, the name - "???" for a mythic -, the value and what it counts - no level pictures,
///     no how to earn it.
/// </summary>
public static class AwardChips
{
	private const int _columns = 6;

	/// <summary>How tall a chip may get, in rows, when there are few of them.</summary>
	private const float _maxRows = 2.4f;

	private const float _titleSize = 0.7f;

	private const float _valueSize = 1.1f;

	private const float _captionSize = 0.65f;

	/// <summary>Every award in <paramref name="area" />, row after row, as small as it takes for all of them to fit.</summary>
	public static void Draw(ImGui gui, ImRect area, IReadOnlyList<RunAward> awards)
	{
		if (awards.Count == 0)
		{
			return;
		}

		float gap = gui.Style.Layout.Spacing * 2f;
		int rows = (awards.Count + _columns - 1) / _columns;
		float width = (area.W - gap * (_columns - 1)) / _columns;
		float height = Mathf.Min(gui.GetRowHeight() * _maxRows, (area.H - gap * (rows - 1)) / rows);

		for (int i = 0; i < awards.Count; i++)
		{
			float x = area.X + i % _columns * (width + gap);
			float top = area.Top - i / _columns * (height + gap);

			DrawChip(gui, new ImRect(x, top - height, width, height), awards[i]);
		}
	}

	/// <summary>
	///     The symbol on the left, the name over the value and its caption on the right, framed in the tier's
	///     color.
	/// </summary>
	private static void DrawChip(ImGui gui, ImRect chip, RunAward award)
	{
		Color32 tier = TrophyCatalog.ColorOf(award.Kind.Tier);
		float radius = chip.H * 0.15f;
		float pad = chip.H * 0.12f;
		float text = gui.Style.Layout.TextSize * chip.H / (gui.GetRowHeight() * _maxRows);
		ImRect icon = new(chip.X + pad, chip.Y + pad, chip.H - pad * 2f, chip.H - pad * 2f);
		ImRect words = new(icon.Right + pad, chip.Y + pad, chip.Right - icon.Right - pad * 2f, chip.H - pad * 2f);
		ImRect title = new(words.X, words.Y + words.H * 0.62f, words.W, words.H * 0.38f);
		ImRect value = new(words.X, words.Y + words.H * 0.22f, words.W, words.H * 0.42f);
		ImRect caption = new(words.X, words.Y, words.W, words.H * 0.24f);

		gui.Canvas.Rect(chip, Color.Style.Surface.Panel, radius);
		gui.Canvas.RectOutline(chip, tier, Mathf.Max(1f, chip.H * 0.03f), radius);
		UiIcons.Draw(gui, icon, award.Kind.Icon, tier);
		string name = award.Kind.SharedTitle;

		UiText.Draw(gui, name, tier, title, UiText.Fit(gui, name, text * _titleSize, title.W), 0f);
		UiText.Draw(gui, award.Value, award.Colour, value, UiText.Fit(gui, award.Value, text * _valueSize, value.W), 0f);
		UiText.Draw(gui, award.Caption, Color.Style.Text.Muted, caption,
			UiText.Fit(gui, award.Caption, text * _captionSize, caption.W), 0f);
	}
}
