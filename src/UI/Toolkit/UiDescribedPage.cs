using System;
using AuthorTimeHunting.Util;
using Imui.Controls;
using Imui.Core;
using UnityEngine;

namespace AuthorTimeHunting.UI.Toolkit;

/// <summary>
///     A page of rows in a column on the left that scrolls, and a card on the right that says what the row under the
///     pointer or the focus does, the way the game's mod settings do.
/// </summary>
public class UiDescribedPage
{
	/// <summary>How much of the page the rows take; the card has the rest.</summary>
	private const float _rowsShare = 0.58f;

	/// <summary>How tall the column was last frame, so the page scrolls as far as it reaches.</summary>
	private float _contentHeight;

	/// <summary>The row described on the right: the one last under the pointer or the focus.</summary>
	private (string Label, string Description)? _described;

	/// <summary>The room left under the card, from the last draw.</summary>
	public ImRect Below { get; private set; }

	/// <summary>
	///     Draws the rows, then the card. Until a row was pointed at, the card shows <paramref name="title" /> and
	///     <paramref name="text" />.
	/// </summary>
	/// <returns>What the rows returned.</returns>
	public bool Draw(ImGui gui, Func<bool> rows, string title, string text)
	{
		ImRect view = gui.Layout.GetBoundsRect();
		float gap = UiMetrics.Gap(gui) * 2f;
		float width = view.W * _rowsShare;
		ImRect area = gui.AddLayoutRect(gui.GetLayoutWidth(), Mathf.Max(gui.GetLayoutHeight(), _contentHeight));
		bool result = DrawColumn(gui, new ImRect(area.X, area.Y, width, area.H), rows);

		DrawCard(gui, new ImRect(view.X + width + gap, view.Y, view.W - width - gap, view.H),
			_described?.Label ?? title, _described?.Description ?? text);

		return result;
	}

	/// <summary>
	///     The rows in their own column, which scrolls with the page while the card stays. The d-pad does not leave
	///     it; B does.
	/// </summary>
	private bool DrawColumn(ImGui gui, ImRect column, Func<bool> rows)
	{
		UiFields.Pointed = null;
		UiFocus.Fence(column);
		gui.Layout.Push(ImAxis.Vertical, column);

		try
		{
			bool result = rows();

			_contentHeight = gui.Layout.GetContentRect().H;

			return result;
		}
		finally
		{
			gui.Layout.Pop();
			_described = UiFields.Pointed ?? _described;
		}
	}

	/// <summary>A card at the top of the right side: the row's name and what it does, broken into lines.</summary>
	private void DrawCard(ImGui gui, ImRect side, string title, string words)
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
		gui.Canvas.Rect(new ImRect(card.X, card.Top - 2f, card.W, 2f), Color.Zeepkist.Medal.Author);
		UiText.Draw(gui, title.ToUpperInvariant(), Color.Style.Text.Strong, rows.Row(titleHeight), text * 1.2f, 0f);
		rows.Space(pad);
		UiText.Wrapped(gui, words, Color.Style.Text.Default, rows.Row(wrapped), text);
	}
}
