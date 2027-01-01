using System.Collections.Generic;
using AuthorTimeHunting.Cards;
using AuthorTimeHunting.States.Ath;
using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.Util;
using Imui.Core;
using UnityEngine;

namespace AuthorTimeHunting.LevelCard;

/// <summary>
///     The cards of a hunt that deals them, one line each: those that count on this level, the cards still doubled, and how the
///     levels went that count toward the next card.
/// </summary>
public static class CardRows
{
	private const string _next = "Next Card";

	/// <summary>The most a symbol grows to in a taller row, as a multiple of the text beside it.</summary>
	private const float _iconSize = 1.2f;

	/// <summary>How big a level's dot is, and how far the dots are apart, against the text.</summary>
	private const float _dotSize = 0.35f;

	private const float _dotStep = 1.1f;

	public static int Count(AthCtx ctx)
	{
		if (!ctx.Settings.DealsCards)
		{
			return 0;
		}

		int doubles = ctx.Cards.DoublesLeft > 0 ? 1 : 0;
		int next = ctx.Settings.Duel ? 0 : 1;

		return ctx.Cards.On(ctx.LevelNumber).Count + doubles + next;
	}

	public static void Draw(ImGui gui, UiColumn rows, AthCtx ctx)
	{
		if (!ctx.Settings.DealsCards)
		{
			return;
		}

		foreach (ActiveCard card in ctx.Cards.On(ctx.LevelNumber))
		{
			int left = card.LeftOn(ctx.LevelNumber);

			DrawCard(gui, card.Card, left == 1 ? "last level" : $"{left} levels", rows.Row(1f));
		}

		int doubles = ctx.Cards.DoublesLeft;

		if (doubles > 0)
		{
			DrawCard(gui, HuntCards.DoubleDown, doubles == 1 ? "1 card" : $"{doubles} cards", rows.Row(1f));
		}

		if (ctx.Settings.Duel)
		{
			return;
		}

		DrawNext(gui, ctx.Cards.Collected, rows.Row(1f));
	}

	/// <summary>A card's symbol and name in its color, and how long it still counts.</summary>
	private static void DrawCard(ImGui gui, HuntCard card, string left, ImRect row)
	{
		float size = gui.Style.Layout.TextSize;
		float icon = Mathf.Min(row.H * 0.8f, size * _iconSize);
		float gap = gui.Style.Layout.InnerSpacing;
		float room = UiText.Width(gui, left, size);
		Color32 accent = CardFace.Accent(card);

		UiIcons.Draw(gui, new ImRect(row.X, row.Y + (row.H - icon) * 0.5f, icon, icon), card.Icon, accent);
		UiText.Left(gui, card.Name, accent, new ImRect(row.X + icon + gap, row.Y, row.W - icon - room - gap * 2f, row.H));
		UiText.Right(gui, left, UiText.Muted(gui), row, size);
	}

	/// <summary>A dot for each level until the next card: green for one taken, red for one lost, gray for one still to come.</summary>
	private static void DrawNext(ImGui gui, IReadOnlyList<bool> collected, ImRect row)
	{
		float size = gui.Style.Layout.TextSize;
		float right = row.Right - size * _dotSize;

		UiText.Left(gui, _next, UiText.Muted(gui), row);

		for (int level = 0; level < CardEffects.LevelsPerDeal; level++)
		{
			float x = right - (CardEffects.LevelsPerDeal - 1 - level) * size * _dotStep;

			gui.Canvas.Circle(new Vector2(x, row.Center.y), size * _dotSize, DotColor(collected, level));
		}
	}

	private static Color32 DotColor(IReadOnlyList<bool> collected, int level)
	{
		if (level >= collected.Count)
		{
			return Color.Style.Surface.Unlit;
		}

		return collected[level] ? Color.Style.Status.Positive : Color.Style.Status.Bad;
	}
}
