using System.Collections.Generic;
using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.Util;
using Imui.Controls;
using Imui.Core;
using UnityEngine;

namespace AuthorTimeHunting.Trophies;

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

	/// <summary>A chip this many times as wide as it is tall has its value beside the name, so both can be bigger.</summary>
	private const float _wideFrom = 4f;

	/// <summary>The text sizes of a wide chip, in heights of the chip.</summary>
	private const float _wideTitle = 0.36f;

	private const float _wideCaption = 0.32f;

	/// <summary>The most of a wide chip's upper line its value takes.</summary>
	private const float _wideValueShare = 0.45f;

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

	/// <summary>The trophy's own small picture, or its symbol in the tier's color; a <paramref name="secret" /> one is a "?".</summary>
	public static void DrawSymbol(ImGui gui, ImRect rect, TrophyKind kind, Color32 tier, bool secret)
	{
		if (secret)
		{
			UiText.Centre(gui, "?", tier, rect, rect.H);
			return;
		}

		Texture2D picture = kind.SmallArt?.Texture;

		if (picture == null)
		{
			UiIcons.Draw(gui, rect, kind.Icon, tier);
			return;
		}

		gui.Image(picture, rect);
	}

	/// <summary>The symbol on the left and the words on the right, framed in the tier's color.</summary>
	private static void DrawChip(ImGui gui, ImRect chip, RunAward award)
	{
		Color32 tier = TrophyCatalog.ColorOf(award.Kind.Tier);
		float radius = chip.H * 0.15f;
		float pad = chip.H * 0.12f;
		ImRect icon = new(chip.X + pad, chip.Y + pad, chip.H - pad * 2f, chip.H - pad * 2f);
		ImRect words = new(icon.Right + pad, chip.Y + pad, chip.Right - icon.Right - pad * 2f, chip.H - pad * 2f);

		gui.Canvas.Rect(chip, Color.Style.Surface.Panel, radius);
		gui.Canvas.RectOutline(chip, tier, Mathf.Max(1f, chip.H * 0.03f), radius);
		DrawSymbol(gui, icon, award.Kind, tier, award.Kind.Tier == TrophyTier.Mythic);

		if (chip.W >= chip.H * _wideFrom)
		{
			DrawWideWords(gui, words, award, tier, chip.H);
			return;
		}

		DrawWords(gui, words, award, tier, gui.Style.Layout.TextSize * chip.H / (gui.GetRowHeight() * _maxRows));
	}

	/// <summary>The name and the value side by side, the caption under them.</summary>
	private static void DrawWideWords(ImGui gui, ImRect words, RunAward award, Color32 tier, float height)
	{
		float size = height * _wideTitle;
		float width = Mathf.Min(UiText.Width(gui, award.Value, size), words.W * _wideValueShare);
		ImRect upper = new(words.X, words.Center.y, words.W, words.H * 0.5f);
		ImRect name = upper.TakeLeft(words.W - width - size * 0.5f, size * 0.5f, out ImRect value);

		UiText.Draw(gui, award.Kind.SharedTitle, tier, name, size, 0f);
		UiText.Draw(gui, award.Value, award.Colour, value, size, 1f);
		UiText.Draw(
			gui,
			award.Caption,
			Color.Style.Text.Default,
			new ImRect(words.X, words.Y, words.W, words.H * 0.5f),
			height * _wideCaption,
			0f
		);
	}

	/// <summary>The name, the value and the caption, one under the other.</summary>
	private static void DrawWords(ImGui gui, ImRect words, RunAward award, Color32 tier, float text)
	{
		ImRect title = new(words.X, words.Y + words.H * 0.62f, words.W, words.H * 0.38f);
		ImRect value = new(words.X, words.Y + words.H * 0.22f, words.W, words.H * 0.42f);
		ImRect caption = new(words.X, words.Y, words.W, words.H * 0.24f);
		string name = award.Kind.SharedTitle;

		UiText.Draw(gui, name, tier, title, UiText.Fit(gui, name, text * _titleSize, title.W), 0f);
		UiText.Draw(gui, award.Value, award.Colour, value, UiText.Fit(gui, award.Value, text * _valueSize, value.W), 0f);
		UiText.Draw(
			gui,
			award.Caption,
			Color.Style.Text.Muted,
			caption,
			UiText.Fit(gui, award.Caption, text * _captionSize, caption.W),
			0f
		);
	}
}
