using AuthorTimeHunting.Trophies;
using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.Util;
using Imui.Controls;
using Imui.Core;
using UnityEngine;

namespace AuthorTimeHunting.History;

/// <summary>
///     Past runs as a list of tiles, one per run, clickable. Shared by the run report and the menu so the columns
///     line up in both.
/// </summary>
public static class HistoryTable
{
	private const float _headerSize = 0.8f;

	/// <summary>How tall a run's tile is, in rows.</summary>
	private const float _rowSize = 1.3f;

	/// <summary>The line of trophies under a run's columns, in rows; a run without any has none.</summary>
	private const float _trophyRows = 1f;

	private static readonly float[] _weights = [0.22f, 0.3f, 0.24f, 0.1f, 0.14f];

	public static void Header(ImGui gui)
	{
		ImRect row = Inner(gui, UiMetrics.Row(gui, 0.9f));
		float size = gui.Style.Layout.TextSize * _headerSize;

		UiText.Draw(gui, "WHEN", Color.Style.Text.Muted, Cell(row, 0), size, 0f);
		UiText.Draw(gui, "MODE", Color.Style.Text.Muted, Cell(row, 1), size, 0f);
		UiText.Draw(gui, "MEDALS", Color.Style.Text.Muted, Cell(row, 2), size, 0f);
		UiText.Draw(gui, "LEVELS", Color.Style.Text.Muted, Cell(row, 3), size, 1f);
		UiText.Draw(gui, "DRIVEN", Color.Style.Text.Muted, Cell(row, 4), size, 1f);
	}

	public static bool Row(ImGui gui, HistoryRow record, MedalArt medals)
	{
		bool hasTrophies = record.Trophies.Count > 0;
		ImRect tile = UiMetrics.Row(gui, hasTrophies ? _rowSize + _trophyRows : _rowSize);

		gui.Canvas.Rect(tile, Color.Style.Surface.Tile, gui.GetRowHeight() * 0.25f);

		bool clicked = UiWidgets.Clickable(gui, tile);
		ImRect inner = Inner(gui, tile);
		float height = gui.GetRowHeight() * _rowSize;
		ImRect row = new(inner.X, inner.Top - height, inner.W, height);
		Color32 when = record.IsCurrent ? Color.Style.Status.Positive : Color.Style.Text.Default;

		UiText.Left(gui, record.When, when, Cell(row, 0));
		UiText.Left(gui, record.Gamemode, Color.Style.Text.Muted, Cell(row, 1));
		DrawMedals(gui, Cell(row, 2), record, medals);
		UiText.Right(gui, record.Levels, Color.Style.Text.Default, Cell(row, 3), gui.Style.Layout.TextSize);
		UiText.Right(gui, record.Driven, Color.Style.Text.Default, Cell(row, 4), gui.Style.Layout.TextSize);
		TrophyStrip.Draw(
			gui,
			new ImRect(
				inner.X,
				inner.Y + gui.GetRowHeight() * _trophyRows * 0.2f,
				inner.W,
				gui.GetRowHeight() * _trophyRows * 0.8f
			),
			record.Trophies
		);

		return clicked;
	}

	private static ImRect Cell(ImRect row, int column)
	{
		return UiWidgets.Cell(row, _weights, column);
	}

	/// <summary>The number beside a picture. A zero is drawn muted, so the runs that earned something stand out.</summary>
	private static void Count(ImGui gui, ImRect rect, float icon, int count, Color32 colour)
	{
		float gap = gui.Style.Layout.InnerSpacing;
		ImRect text = new(rect.X + icon + gap, rect.Y, rect.W - icon - gap, rect.H);

		UiText.Left(gui, UiNumbers.Text(count), count == 0 ? Color.Style.Text.Muted : colour, text);
	}

	/// <summary>The author medals, the gold medals and the penalties, each as its picture and a number.</summary>
	private static void DrawMedals(ImGui gui, ImRect cell, HistoryRow record, MedalArt medals)
	{
		ImRect author = UiWidgets.Column(gui, cell, 0, 3);
		ImRect gold = UiWidgets.Column(gui, cell, 1, 3);
		ImRect skull = UiWidgets.Column(gui, cell, 2, 3);
		float icon = cell.H * 0.8f;

		UiWidgets.Medal(gui, new ImRect(author.X, author.Y, icon, author.H), medals.Author, Color.Zeepkist.Medal.AuthorText);
		Count(gui, author, icon, record.AuthorMedals, Color.Zeepkist.Medal.AuthorText);

		UiWidgets.Medal(gui, new ImRect(gold.X, gold.Y, icon, gold.H), medals.Gold, Color.Zeepkist.Medal.Gold);
		Count(gui, gold, icon, record.GoldMedals, Color.Zeepkist.Medal.Gold);

		UiIcons.Draw(
			gui,
			new ImRect(skull.X, skull.Y + (skull.H - icon) * 0.5f, icon, icon),
			UiIcon.Skull,
			record.Penalties == 0 ? Color.Style.Text.Muted : Color.Style.Skip.Penalty
		);
		Count(gui, skull, icon, record.Penalties, Color.Style.Skip.Penalty);
	}

	/// <summary>The tile with room left and right, so the text does not touch its edges.</summary>
	private static ImRect Inner(ImGui gui, ImRect tile)
	{
		float pad = gui.Style.Layout.Spacing * 1.5f;

		return new ImRect(tile.X + pad, tile.Y, tile.W - pad * 2f, tile.H);
	}
}
