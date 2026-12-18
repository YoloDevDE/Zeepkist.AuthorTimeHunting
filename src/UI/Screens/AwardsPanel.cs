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
///     The highlights of the run as cards in a grid, turned over one after another the way a party game hands out
///     its prizes: each one fades in and rises into its place a moment after the one before. A card earned on a
///     level shows its picture and opens it.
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

	private const int _maxColumns = 3;

	private const float _titleSize = 0.8f;

	private const float _valueSize = 2f;

	private const float _stripeWidth = 4f;

	/// <summary>How much of a card's width the level's picture takes, on its right.</summary>
	private const float _pictureShare = 0.38f;

	/// <summary>
	///     Draws every card that has started to appear <paramref name="since" /> seconds after the recap opened, and
	///     says how many that is, so the caller can sound each one as it comes. A click on a level's card hands its
	///     uid to <paramref name="openLevel" />.
	/// </summary>
	public static int Draw(ImGui gui, IReadOnlyList<RunAward> awards, float since, Action<string> openLevel)
	{
		float width = gui.GetLayoutWidth();
		float gap = gui.Style.Layout.Spacing * 2f;
		int columns = Columns(width, gap, awards.Count);
		int rows = (awards.Count + columns - 1) / columns;
		float cardWidth = (width - gap * (columns - 1)) / columns;
		float cardHeight = gui.GetRowHeight() * _cardRows + Padding(gui) * 2f;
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

			if (!DrawCard(gui, new ImRect(x, top - cardHeight, cardWidth, cardHeight), awards[i], UiMotion.Ease(appear)))
			{
				continue;
			}

			openLevel(awards[i].LevelUid);
		}

		return shown;
	}

	/// <summary>As many columns as fit, but never more than there are cards.</summary>
	private static int Columns(float width, float gap, int count)
	{
		int fit = Mathf.FloorToInt((width + gap) / (_minCardWidth + gap));

		return Mathf.Clamp(Mathf.Min(fit, count), 1, _maxColumns);
	}

	/// <summary>
	///     The stripe in the award's color, its title, the number big, what it means, and where it was earned. Says
	///     whether the card was clicked, which only a level's card can be.
	/// </summary>
	private static bool DrawCard(ImGui gui, ImRect rect, RunAward award, float appear)
	{
		float text = gui.Style.Layout.TextSize;
		float pad = Padding(gui);
		ImRect card = new(rect.X, rect.Y - gui.GetRowHeight() * _riseRows * (1f - appear), rect.W, rect.H);

		gui.Canvas.Rect(card, Faded(Color.Style.Surface.Tile, appear), pad);
		gui.Canvas.Rect(new ImRect(card.X, card.Y + pad, _stripeWidth, card.H - pad * 2f),
			Faded(award.Colour, appear));

		bool clicked = DrawLevel(gui, card, award, pad);
		UiColumn column = new(TextArea(card, award, pad), gui.GetRowHeight());

		UiText.Draw(gui, award.Title, Faded(award.Colour, appear), column.Row(_titleSize), text * _titleSize, 0f);
		UiText.Draw(gui, award.Value, Faded(Color.Style.Text.Strong, appear), column.Row(1.6f), text * _valueSize,
			0f);
		UiText.Draw(gui, award.Caption, Faded(Color.Style.Text.Muted, appear), column.Row(0.9f), text * 0.9f, 0f);
		UiText.Draw(gui, award.Detail, Faded(Color.Style.Text.LevelName, appear), column.Row(0.9f), text * 0.9f, 0f);

		return clicked;
	}

	/// <summary>The level's picture on the right of the card, and the whole card as its button.</summary>
	private static bool DrawLevel(ImGui gui, ImRect card, RunAward award, float pad)
	{
		if (string.IsNullOrEmpty(award.LevelUid))
		{
			return false;
		}

		bool clicked = UiWidgets.Clickable(gui, card);

		UiThumbnail.Draw(gui, Picture(card, pad), award.LevelUid, pad);

		return clicked;
	}

	/// <summary>The card inside its padding, less the picture where it has one.</summary>
	private static ImRect TextArea(ImRect card, RunAward award, float pad)
	{
		ImRect inner = card.WithPadding(pad);

		if (string.IsNullOrEmpty(award.LevelUid))
		{
			return inner;
		}

		return new ImRect(inner.X, inner.Y, Picture(card, pad).X - pad - inner.X, inner.H);
	}

	private static ImRect Picture(ImRect card, float pad)
	{
		ImRect inner = card.WithPadding(pad);
		float width = inner.W * _pictureShare;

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
