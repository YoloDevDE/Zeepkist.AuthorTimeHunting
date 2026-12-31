using System.Collections.Generic;
using System.Linq;
using AuthorTimeHunting.Cards;
using AuthorTimeHunting.Entities;
using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.Util;
using Imui.Controls;
using Imui.Core;
using UnityEngine;

namespace AuthorTimeHunting.Recap;

/// <summary>The cards picked in a hunt across the recap's page, in the order they were picked, each with its level.</summary>
public static class CardsBar
{
	/// <summary>How many cards stand side by side, unless that takes more than <see cref="_mostLines" />.</summary>
	private const int _columns = 8;

	private const int _mostLines = 3;

	/// <summary>How tall the title and a card are, in rows.</summary>
	private const float _titleRows = 0.8f;

	private const float _chipRows = 1.7f;

	/// <summary>A card narrower than this many of its heights has no room for its name.</summary>
	private const float _narrow = 2.4f;

	private const float _nameSize = 0.9f;

	private const float _levelSize = 0.75f;

	/// <summary>How tall the cards are with their title, or 0 for a hunt without any.</summary>
	public static float Height(ImGui gui, IReadOnlyList<PickedCard> cards)
	{
		if (cards.Count == 0)
		{
			return 0f;
		}

		int lines = Lines(cards.Count);

		return gui.GetRowHeight() * (_titleRows + _chipRows * lines) + Gap(gui) * (lines + 1);
	}

	public static void Draw(ImGui gui, ImRect area, IReadOnlyList<PickedCard> cards)
	{
		float text = gui.Style.Layout.TextSize;
		float title = gui.GetRowHeight() * _titleRows;
		float gap = Gap(gui);
		int columns = Columns(cards.Count);
		float width = (area.W - gap * (columns - 1)) / columns;
		float height = gui.GetRowHeight() * _chipRows;

		UiText.Draw(gui, "CARDS", Color.Style.Text.Section, new ImRect(area.X, area.Top - title, area.W, title), text * 0.8f,
			0f);

		for (int i = 0; i < cards.Count; i++)
		{
			float x = area.X + i % columns * (width + gap);
			float top = area.Top - title - gap - i / columns * (height + gap);

			DrawChip(gui, new ImRect(x, top - height, width, height), HuntCards.Of(cards[i].Id), cards[i].Level);
		}
	}

	/// <summary>The cards this version of ATH knows: one from another version has no name or symbol here.</summary>
	public static List<PickedCard> Known(IEnumerable<PickedCard> cards)
	{
		return (cards ?? []).Where(card => HuntCards.Of(card.Id) != null).ToList();
	}

	/// <summary>The card's symbol, and beside it its name over the level it was picked after.</summary>
	private static void DrawChip(ImGui gui, ImRect chip, HuntCard card, int level)
	{
		float text = gui.Style.Layout.TextSize;
		float pad = chip.H * 0.16f;
		float icon = chip.H - pad * 2f;
		float radius = chip.H * 0.15f;
		Color32 accent = CardFace.Accent(card);
		bool named = chip.W >= chip.H * _narrow;
		float left = named ? chip.X + pad : chip.Center.x - icon * 0.5f;
		ImRect words = new(left + icon + pad, chip.Y + pad * 0.5f, chip.Right - left - icon - pad * 2f, chip.H - pad);

		gui.Canvas.Rect(chip, Color.Style.Surface.Panel, radius);
		gui.Canvas.RectOutline(chip, accent, Mathf.Max(1f, chip.H * 0.03f), radius);
		UiIcons.Draw(gui, new ImRect(left, chip.Y + pad, icon, icon), card.Icon, accent);

		if (!named)
		{
			return;
		}

		UiText.Draw(gui, card.Name, accent, new ImRect(words.X, words.Center.y, words.W, words.H * 0.5f),
			UiText.Fit(gui, card.Name, text * _nameSize, words.W), 0f);
		UiText.Draw(gui, $"Level {level}", Color.Style.Text.Muted, new ImRect(words.X, words.Y, words.W, words.H * 0.5f),
			text * _levelSize, 0f);
	}

	private static int Columns(int cards)
	{
		return Mathf.Max(_columns, (cards + _mostLines - 1) / _mostLines);
	}

	private static int Lines(int cards)
	{
		return (cards + Columns(cards) - 1) / Columns(cards);
	}

	private static float Gap(ImGui gui)
	{
		return gui.Style.Layout.Spacing * 1.5f;
	}
}
