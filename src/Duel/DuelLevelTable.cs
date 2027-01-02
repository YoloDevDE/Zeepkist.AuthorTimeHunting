using System.Collections.Generic;
using AuthorTimeHunting.History;
using AuthorTimeHunting.RunBar;
using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.Util;
using Imui.Controls;
using Imui.Core;
using UnityEngine;

namespace AuthorTimeHunting.Duel;

/// <summary>
///     The levels of a duel on its recap: each level with its picture on the left, then both players mirrored,
///     with the gap between their times in the middle. Under them the time of both as two timelines, so it is easy to see who was
///     where.
/// </summary>
public class DuelLevelTable(MedalArt medals)
{
	/// <summary>Everything in lines, <c>line</c> being the recap's. A level's row shrinks to the smaller one with many levels.</summary>
	private const float _padLines = 0.4f;

	private const float _headLines = 0.9f;

	private const float _levelLines = 1.2f;

	private const float _leastLevelLines = 0.62f;

	private const float _barLines = 0.75f;

	private const float _barGapLines = 0.4f;

	/// <summary>How much of a level's row its text fills.</summary>
	private const float _levelText = 0.55f;

	private const float _pictureAspect = 16f / 9f;

	private const string _notReached = "Not reached";

	/// <summary>A time that stands for the width of every other one.</summary>
	private const string _widestTime = "00:00.000";

	/// <summary>The level, the player, the gap, the opponent.</summary>
	private static readonly float[] _columns = [0.42f, 0.22f, 0.14f, 0.22f];

	/// <summary>The name in front of a timeline, the timeline, the time behind it.</summary>
	private static readonly float[] _barColumns = [0.16f, 0.75f, 0.09f];

	private readonly UiRowList _rows = new();

	public void Draw(ImGui gui, ImRect card, DuelRecapView view, float line)
	{
		ImRect inner = card.WithPadding(line * _padLines);
		float bars = line * (_barLines * 2f + _barGapLines);
		ImRect head = new(inner.X, inner.Top - line * _headLines, inner.W, line * _headLines);
		ImRect levels = new(inner.X, inner.Y + bars, inner.W, head.Y - inner.Y - bars);

		gui.Canvas.Rect(card, Color.Style.Surface.Panel, line * 0.3f);
		DrawHead(gui, head, view);
		DrawLevels(gui, levels, view, line);
		DrawBar(
			gui,
			new ImRect(inner.X, inner.Y + line * _barLines, inner.W, line * _barLines),
			view.Own.PlayerName,
			view.OwnColor,
			view.OwnTimeline,
			view.OwnMs,
			view.Minute
		);
		DrawBar(
			gui,
			new ImRect(inner.X, inner.Y, inner.W, line * _barLines),
			view.Rival.PlayerName,
			view.RivalColor,
			view.RivalTimeline,
			view.RivalMs,
			view.Minute
		);
	}

	private static void DrawBar(
		ImGui gui,
		ImRect row,
		string name,
		Color32 color,
		IReadOnlyList<TimelineSegment> timeline,
		double spentMs,
		float minute
	)
	{
		ImRect bar = UiWidgets.Cell(row, _barColumns, 1);
		float height = row.H * 0.45f;

		DrawName(gui, UiWidgets.Cell(row, _barColumns, 0), name, color, 0f);
		UiWidgets.Timeline(gui, new ImRect(bar.X, bar.Center.y - height * 0.5f, bar.W, height), timeline, minute);
		UiText.Right(
			gui,
			TimeFormatter.FormatDuration((int)spentMs),
			Color.Style.Text.Strong,
			UiWidgets.Cell(row, _barColumns, 2),
			gui.Style.Layout.TextSize
		);
	}

	/// <summary>The gap between both times in the color of the faster player, with an arrow on their side.</summary>
	private static void DrawGap(ImGui gui, ImRect cell, DuelRecapView view, DuelLevelRow level, float size)
	{
		if (level.Gap == null || level.OwnIsFaster == level.RivalIsFaster)
		{
			UiText.Draw(gui, level.Gap ?? "-", Color.Style.Text.Muted, cell, size, 0.5f);
			return;
		}

		Color32 color = level.OwnIsFaster ? view.OwnColor : view.RivalColor;
		float side = level.OwnIsFaster ? -1f : 1f;
		float arrow = size * 0.25f;
		Vector2 tip = cell.Center + Vector2.right * side * (UiText.Width(gui, level.Gap, size) * 0.5f + size);
		Vector2 back = Vector2.left * side * arrow;

		UiText.Draw(gui, level.Gap, color, cell, size, 0.5f);
		gui.Canvas.Line([tip + back + Vector2.up * arrow, tip, tip + back + Vector2.down * arrow], color, false, size * 0.12f);
	}

	private static void DrawHead(ImGui gui, ImRect head, DuelRecapView view)
	{
		DrawName(gui, UiWidgets.Cell(head, _columns, 0), "Levels", Color.Style.Text.Muted, 0f);
		DrawName(gui, UiWidgets.Cell(head, _columns, 1), view.Own.PlayerName, view.OwnColor, 1f);
		DrawName(gui, UiWidgets.Cell(head, _columns, 2), "Gap", Color.Style.Text.Muted, 0.5f);
		DrawName(gui, UiWidgets.Cell(head, _columns, 3), view.Rival.PlayerName, view.RivalColor, 0f);
	}

	/// <summary>The picture, the number and the name.</summary>
	private static void DrawLevelName(ImGui gui, ImRect cell, DuelLevelRow level, int number, float size)
	{
		float pad = cell.H * 0.08f;
		float height = cell.H - pad * 2f;
		ImRect picture = new(cell.X + pad, cell.Y + pad, height * _pictureAspect, height);
		ImRect count = new(picture.Right + cell.H * 0.3f, cell.Y, size * 1.5f, cell.H);
		ImRect name = new(count.Right, cell.Y, cell.Right - count.Right - cell.H * 0.3f, cell.H);

		UiThumbnail.Draw(gui, picture, level.Uid, height * 0.12f);
		UiText.Draw(gui, $"{number}.", Color.Style.Text.Section, count, size, 0f);
		UiText.Draw(gui, level.Name, Color.Style.Text.LevelName, name, UiText.Fit(gui, level.Name, size, name.W), 0f);
	}

	private static void DrawName(ImGui gui, ImRect cell, string name, Color32 color, float align)
	{
		UiText.Draw(gui, name, color, cell, UiText.Fit(gui, name, gui.Style.Layout.TextSize, cell.W * 0.95f), align);
	}

	private static void DrawTime(ImGui gui, ImRect rect, LevelRow level, bool faster, float size, float align)
	{
		if (level.PersonalBest == null)
		{
			UiText.Draw(gui, level.Status, Color.Style.Text.Muted, rect, size, align);
			return;
		}

		UiText.Draw(gui, level.PersonalBest, faster ? Color.Style.Status.Positive : Color.Style.Text.Default, rect, size, align);
	}

	private void DrawLevel(ImGui gui, ImRect row, DuelRecapView view, int index)
	{
		DuelLevelRow level = view.Levels[index];
		float size = Mathf.Min(gui.Style.Layout.TextSize, row.H * _levelText);

		if (index % 2 == 0)
		{
			gui.Canvas.Rect(row, Color.Style.Surface.Track, row.H * 0.15f);
		}

		DrawLevelName(gui, UiWidgets.Cell(row, _columns, 0), level, index + 1, size);
		DrawPlayer(gui, UiWidgets.Cell(row, _columns, 1), level.Own, level.OwnIsFaster, size, false);
		DrawGap(gui, UiWidgets.Cell(row, _columns, 2), view, level, size);
		DrawPlayer(gui, UiWidgets.Cell(row, _columns, 3), level.Rival, level.RivalIsFaster, size, true);
	}

	/// <summary>All levels if they fit, else the wheel and the right stick scroll them.</summary>
	private void DrawLevels(ImGui gui, ImRect area, DuelRecapView view, float line)
	{
		_rows.Draw(
			gui,
			area,
			view.Levels.Count,
			line * _leastLevelLines,
			line * _levelLines,
			(row, index) => DrawLevel(gui, row, view, index)
		);
	}

	/// <summary>The medal, or a dot in the color of how the level went.</summary>
	private void DrawMedal(ImGui gui, ImRect rect, LevelRow level)
	{
		if (level.Medal == null)
		{
			gui.Canvas.Circle(rect.Center, rect.W * 0.25f, level.StatusColour);
			return;
		}

		UiWidgets.Medal(gui, rect, medals.Of(level.Medal.Value), level.StatusColour);
	}

	/// <summary>
	///     From the middle outwards: the best time, green when it is the faster one, its medal, and at the edge the
	///     attempts. The opponent is on the right, so both are mirrored.
	/// </summary>
	private void DrawPlayer(ImGui gui, ImRect cell, LevelRow level, bool faster, float size, bool right)
	{
		float alignIn = right ? 0f : 1f;

		if (level == null)
		{
			UiText.Draw(gui, _notReached, Color.Style.Text.Muted, cell, size, alignIn);
			return;
		}

		float pad = cell.H * 0.15f;
		float icon = cell.H - pad * 2f;
		float time = UiText.Width(gui, _widestTime, size) * 1.1f;
		float count = size * 2f;
		float edge = cell.W - pad - icon;

		DrawTime(gui, UiWidgets.Piece(cell, 0f, time, !right), level, faster, size, alignIn);
		DrawMedal(gui, UiWidgets.Piece(cell, time + pad * 2f, icon, !right).WithPadding(0f, 0f, pad, pad), level);
		UiIcons.Draw(
			gui,
			UiWidgets.Piece(cell, edge, icon, !right).WithPadding(0f, 0f, pad, pad),
			UiIcon.Repeat,
			Color.Style.Text.Default
		);
		UiText.Draw(
			gui,
			level.Attempts,
			Color.Style.Text.Default,
			UiWidgets.Piece(cell, edge - pad * 2f - count, count, !right),
			size,
			1f - alignIn
		);
	}
}
