using System;
using AuthorTimeHunting.Util;
using Imui.Controls;
using Imui.Core;
using UnityEngine;

namespace AuthorTimeHunting.UI.Toolkit;

/// <summary>
///     A page of rows in a column on the left that scrolls under a fixed header, and a card on the right that says what
///     the row under the pointer or the focus does, the way the game's mod settings do. A second card over it can say
///     what the whole page is about.
/// </summary>
public class UiDescribedPage
{
	/// <summary>How much of the page the rows take; the card has the rest.</summary>
	private const float _rowsShare = 0.58f;

	/// <summary>How much of its color the card of the pointed row is tinted with, when it stands under another card.</summary>
	private const byte _tint = 36;

	private readonly UiScrollColumn _rows = new();

	/// <summary>The row described on the right: the one last under the pointer or the focus.</summary>
	private (string Label, string Description)? _described;

	/// <summary>What the page is about, on a card of its own that always shows. Null for none.</summary>
	public (string Label, string Description)? About { get; set; }

	/// <summary>The room left under the cards, from the last draw.</summary>
	public ImRect Below { get; private set; }

	/// <summary>
	///     Draws the <paramref name="header" />, which stays while the rows scroll, then the rows and the cards. Until a
	///     row was pointed at, its card shows <paramref name="title" /> and <paramref name="text" />.
	/// </summary>
	/// <returns>What the rows returned.</returns>
	public bool Draw(ImGui gui, Action header, Func<bool> rows, string title, string text)
	{
		ImRect view = gui.AddLayoutRect(gui.GetLayoutWidth(), gui.GetLayoutHeight());
		ImRect column = new(view.X, view.Y, view.W * _rowsShare, view.H);
		float left = column.Right + UiScrollColumn.Aside(gui);
		bool result = DrawColumn(gui, column, view, header, rows);

		DrawCards(
			gui,
			new ImRect(left, view.Y, view.Right - left, view.H),
			_described?.Label ?? title,
			_described?.Description ?? text
		);

		return result;
	}

	/// <summary>The rows on the left are others now: they start at the top, and the card describes none of the old ones.</summary>
	public void Forget()
	{
		_described = null;
		_rows.ToTop();
	}

	/// <summary>A card at the top of the room: a name and what it is about, broken into lines.</summary>
	private ImRect DrawCard(ImGui gui, ImRect side, string title, string words, Color32 accent)
	{
		float pad = UiMetrics.Gap(gui);
		float text = gui.Style.Layout.TextSize;
		float wrapped = UiText.WrappedHeight(gui, words, text, side.W - pad * 2f);
		float titleHeight = gui.GetRowHeight() * 1.4f;
		float height = Mathf.Min(side.H, pad * 3f + titleHeight + wrapped);
		ImRect card = new(side.X, side.Top - height, side.W, height);
		UiColumn rows = new(card.WithPadding(pad), 1f);

		Below = new ImRect(side.X, side.Y, side.W, Mathf.Max(0f, card.Y - pad * 2f - side.Y));

		gui.Canvas.Rect(card, Color.Style.Surface.Panel, pad * 0.5f);
		gui.Canvas.Rect(new ImRect(card.X, card.Top - 2f, card.W, 2f), accent);
		UiText.Draw(gui, title.ToUpperInvariant(), Color.Style.Text.Strong, rows.Row(titleHeight), text * 1.2f, 0f);
		rows.Space(pad);
		UiText.Wrapped(gui, words, Color.Style.Text.Default, rows.Row(wrapped), text);

		return card;
	}

	/// <summary>The page's own card, if it has one, and under it, in another color, the pointed row's.</summary>
	private void DrawCards(ImGui gui, ImRect side, string title, string text)
	{
		if (About == null)
		{
			DrawCard(gui, side, title, text, Color.Zeepkist.Medal.Author);
			return;
		}

		DrawCard(gui, side, About.Value.Label, About.Value.Description, Color.Zeepkist.Medal.Author);

		Color32 accent = Color.Style.Action.Skip;
		ImRect card = DrawCard(gui, Below, title, text, accent);

		gui.Canvas.Rect(card, new Color32(accent.r, accent.g, accent.b, _tint), UiMetrics.Gap(gui) * 0.5f);
	}

	/// <summary>The header, and under it the rows. The d-pad does not leave the column; B does.</summary>
	private bool DrawColumn(ImGui gui, ImRect column, ImRect view, Action header, Func<bool> rows)
	{
		UiFields.Pointed = null;
		UiFocus.Fence(column);

		bool result = _rows.Draw(gui, column, view, header, rows);

		_described = UiFields.Pointed ?? _described;

		return result;
	}
}
