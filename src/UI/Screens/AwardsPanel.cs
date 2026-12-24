using System;
using System.Collections.Generic;
using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.UI.Views;
using AuthorTimeHunting.Util;
using Imui.Controls;
using Imui.Core;
using UnityEngine;

namespace AuthorTimeHunting.UI.Screens;

/// <summary>
///     The trophies of the run as cards in a grid, turned over one after another the way a party game hands out its
///     prizes: each one fades in and rises into its place a moment after the one before. Every card can be pressed;
///     one earned on levels shows their pictures, up to four, and opens them.
/// </summary>
public static class AwardsPanel
{
	/// <summary>The time between two cards starting to appear.</summary>
	private const float _stepSeconds = 0.45f;

	/// <summary>How long one card takes to fade in and settle.</summary>
	private const float _appearSeconds = 0.35f;

	/// <summary>How tall a card's text is, in rows: title, number, caption, detail.</summary>
	private const float _cardRows = 4.2f;

	/// <summary>How far a card rises into its place, in rows.</summary>
	private const float _riseRows = 0.6f;

	private const float _minCardWidth = 230f;

	private const float _titleSize = 0.8f;

	private const float _valueSize = 2f;

	private const float _stripeWidth = 4f;

	/// <summary>How much of a card's width the levels' pictures take, on its right.</summary>
	private const float _pictureShare = 0.38f;

	/// <summary>The most pictures a card shows; past that the last place says how many more there are.</summary>
	private const int _maxPictures = 4;

	/// <summary>
	///     Draws every card that has started to appear <paramref name="since" /> seconds after the recap opened, and
	///     says how many that is, so the caller can sound each one as it comes. A pressed card earned on levels goes
	///     to <paramref name="open" />; the card of <paramref name="refocus" />, the trophy just come back from, takes
	///     the focus.
	/// </summary>
	public static int Draw(ImGui gui, IReadOnlyList<RunAward> awards, float since, int maxColumns, RunAward refocus,
		Action<RunAward> open)
	{
		float width = gui.GetLayoutWidth();
		float gap = gui.Style.Layout.Spacing * 2f;
		int columns = Columns(width, gap, awards.Count, maxColumns);
		int rows = (awards.Count + columns - 1) / columns;
		float cardWidth = (width - gap * (columns - 1)) / columns;
		float cardHeight = CardHeight(gui);
		ImRect area = gui.AddLayoutRectWithSpacing(width, rows * cardHeight + (rows - 1) * gap);
		int shown = 0;

		for (int i = 0; i < awards.Count; i++)
		{
			float appear = Mathf.Clamp01((since - i * _stepSeconds) / _appearSeconds);

			if (appear <= 0f)
			{
				continue;
			}

			shown++;

			float x = area.X + i % columns * (cardWidth + gap);
			float top = area.Top - i / columns * (cardHeight + gap);
			ImRect rect = new(x, top - cardHeight, cardWidth, cardHeight);
			bool pressed = DrawCard(gui, rect, awards[i], UiMotion.Ease(appear));

			Refocus(awards[i], refocus);

			if (!pressed || awards[i].LevelUids.Count == 0)
			{
				continue;
			}

			open(awards[i]);
		}

		return shown;
	}

	private static void Refocus(RunAward award, RunAward refocus)
	{
		if (!ReferenceEquals(award, refocus))
		{
			return;
		}

		UiFocus.FocusLast();
	}

	public static float CardHeight(ImGui gui)
	{
		return gui.GetRowHeight() * _cardRows + Padding(gui) * 2f;
	}

	/// <summary>
	///     One card, the way the grid draws it: the stripe in the trophy's color, its title, the number big, what it
	///     means, where it was earned and the levels' pictures. Says whether it was pressed.
	/// </summary>
	public static bool DrawCard(ImGui gui, ImRect rect, RunAward award, float appear)
	{
		float text = gui.Style.Layout.TextSize;
		float pad = Padding(gui);
		ImRect card = new(rect.X, rect.Y - gui.GetRowHeight() * _riseRows * (1f - appear), rect.W, rect.H);

		gui.Canvas.Rect(card, Faded(Color.Style.Surface.Tile, appear), pad);

		bool clicked = UiWidgets.Clickable(gui, card);

		gui.Canvas.Rect(new ImRect(card.X, card.Y + pad, _stripeWidth, card.H - pad * 2f),
			Faded(award.Colour, appear));
		DrawPictures(gui, Picture(card, award, pad), award.LevelUids, pad);

		UiColumn column = new(TextArea(card, award, pad), gui.GetRowHeight());

		UiText.Draw(gui, award.Title, Faded(award.Colour, appear), column.Row(_titleSize), text * _titleSize, 0f);
		UiText.Draw(gui, award.Value, Faded(Color.Style.Text.Strong, appear), column.Row(1.6f), text * _valueSize,
			0f);
		UiText.Draw(gui, award.Caption, Faded(Color.Style.Text.Muted, appear), column.Row(0.9f), text * 0.9f, 0f);
		UiText.Draw(gui, award.Detail, Faded(Color.Style.Text.LevelName, appear), column.Row(0.9f), text * 0.9f, 0f);

		return clicked;
	}

	/// <summary>
	///     The levels' pictures in their place: one fills it, two or three stand side by side, four share it as a
	///     square. With more than four, the last square says how many more there are.
	/// </summary>
	public static void DrawPictures(ImGui gui, ImRect area, IReadOnlyList<string> levelUids, float radius)
	{
		int count = levelUids.Count;

		if (count == 0)
		{
			return;
		}

		if (count < _maxPictures)
		{
			DrawSideBySide(gui, area, levelUids, radius);
			return;
		}

		DrawSquare(gui, area, levelUids, radius);
	}

	private static void DrawSideBySide(ImGui gui, ImRect area, IReadOnlyList<string> levelUids, float radius)
	{
		float gap = gui.Style.Layout.Spacing * 0.5f;
		float width = (area.W - gap * (levelUids.Count - 1)) / levelUids.Count;

		for (int i = 0; i < levelUids.Count; i++)
		{
			ImRect slice = new(area.X + i * (width + gap), area.Y, width, area.H);

			UiThumbnail.Draw(gui, slice, levelUids[i], radius);
		}
	}

	private static void DrawSquare(ImGui gui, ImRect area, IReadOnlyList<string> levelUids, float radius)
	{
		float gap = gui.Style.Layout.Spacing * 0.5f;
		float width = (area.W - gap) * 0.5f;
		float height = (area.H - gap) * 0.5f;
		int more = levelUids.Count - _maxPictures;

		for (int i = 0; i < _maxPictures; i++)
		{
			float x = area.X + i % 2 * (width + gap);
			float top = area.Top - i / 2 * (height + gap);
			ImRect quarter = new(x, top - height, width, height);

			UiThumbnail.Draw(gui, quarter, levelUids[i], radius);
		}

		if (more <= 0)
		{
			return;
		}

		ImRect last = new(area.X + width + gap, area.Y, width, height);

		gui.Canvas.Rect(last, Color.Style.Surface.Shade, radius);
		UiText.Centre(gui, $"+{UiNumbers.Text(more + 1)}", Color.Style.Text.Strong, last, gui.Style.Layout.TextSize);
	}

	/// <summary>As many columns as fit, but never more than there are cards.</summary>
	private static int Columns(float width, float gap, int count, int maxColumns)
	{
		int fit = Mathf.FloorToInt((width + gap) / (_minCardWidth + gap));

		return Mathf.Clamp(Mathf.Min(fit, count), 1, maxColumns);
	}

	/// <summary>The card inside its padding, less the pictures where it has some.</summary>
	private static ImRect TextArea(ImRect card, RunAward award, float pad)
	{
		ImRect inner = card.WithPadding(pad);

		if (award.LevelUids.Count == 0)
		{
			return inner;
		}

		return new ImRect(inner.X, inner.Y, Picture(card, award, pad).X - pad - inner.X, inner.H);
	}

	private static ImRect Picture(ImRect card, RunAward award, float pad)
	{
		ImRect inner = card.WithPadding(pad);
		float width = award.LevelUids.Count == 0 ? 0f : inner.W * _pictureShare;

		return new ImRect(inner.Right - width, inner.Y, width, inner.H);
	}

	private static float Padding(ImGui gui)
	{
		return gui.Style.Layout.Spacing * 2f;
	}

	private static Color32 Faded(Color32 colour, float opacity)
	{
		colour.a = (byte)(colour.a * opacity);

		return colour;
	}
}
