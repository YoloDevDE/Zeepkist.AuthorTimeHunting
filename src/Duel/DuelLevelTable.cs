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
///     The levels of a duel on its recap: each level with its picture on the left, what both players did on it on the right.
///     Under them the time of both as two timelines, so it is easy to see who was where.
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

	/// <summary>The level, the player, the opponent.</summary>
	private static readonly float[] _columns = [0.44f, 0.28f, 0.28f];

	/// <summary>A player's best time with its medal, and their attempts.</summary>
	private static readonly float[] _playerColumns = [0.68f, 0.32f];

	/// <summary>The name in front of a timeline, the timeline, the time behind it.</summary>
	private static readonly float[] _barColumns = [0.16f, 0.75f, 0.09f];

	/// <summary>How far the levels are scrolled down, in pixels.</summary>
	private float _scroll;

	public void Draw(ImGui gui, ImRect card, DuelRecapView view, float line)
	{
		ImRect inner = card.WithPadding(line * _padLines);
		float bars = line * (_barLines * 2f + _barGapLines);
		ImRect head = new(inner.X, inner.Top - line * _headLines, inner.W, line * _headLines);
		ImRect levels = new(inner.X, inner.Y + bars, inner.W, head.Y - inner.Y - bars);

		gui.Canvas.Rect(card, Color.Style.Surface.Panel, line * 0.3f);
		DrawHead(gui, head, view);
		DrawLevels(gui, levels, view.Levels, line);
		DrawBar(gui, new ImRect(inner.X, inner.Y + line * _barLines, inner.W, line * _barLines), view.Own.PlayerName,
			Color.Style.Text.Yours, view.OwnTimeline, view.OwnMs, view.Minute);
		DrawBar(gui, new ImRect(inner.X, inner.Y, inner.W, line * _barLines), view.Rival.PlayerName,
			Color.Style.Status.Overtime, view.RivalTimeline, view.RivalMs, view.Minute);
	}

	private static void DrawHead(ImGui gui, ImRect head, DuelRecapView view)
	{
		DrawName(gui, UiWidgets.Cell(head, _columns, 0), "Levels", Color.Style.Text.Muted);
		DrawName(gui, UiWidgets.Cell(head, _columns, 1), view.Own.PlayerName, Color.Style.Text.Yours);
		DrawName(gui, UiWidgets.Cell(head, _columns, 2), view.Rival.PlayerName, Color.Style.Status.Overtime);
	}

	private static void DrawName(ImGui gui, ImRect cell, string name, Color32 color)
	{
		UiText.Draw(gui, name, color, cell, UiText.Fit(gui, name, gui.Style.Layout.TextSize, cell.W * 0.95f), 0f);
	}

	/// <summary>All levels if they fit, else the wheel and the right stick scroll them.</summary>
	private void DrawLevels(ImGui gui, ImRect area, IReadOnlyList<DuelLevelRow> levels, float line)
	{
		if (levels.Count == 0)
		{
			return;
		}

		float height = Mathf.Clamp(area.H / levels.Count, line * _leastLevelLines, line * _levelLines);
		float hidden = Mathf.Max(0f, height * levels.Count - area.H);

		_scroll = Mathf.Clamp(_scroll + UiScroll.Pull(gui), 0f, hidden);
		gui.Canvas.PushClipRect(area);

		try
		{
			for (int i = 0; i < levels.Count; i++)
			{
				DrawLevel(gui, new ImRect(area.X, area.Top + _scroll - height * (i + 1), area.W, height), levels[i], i + 1);
			}
		}
		finally
		{
			gui.Canvas.PopClipRect();
		}
	}

	private void DrawLevel(ImGui gui, ImRect row, DuelLevelRow level, int number)
	{
		float size = Mathf.Min(gui.Style.Layout.TextSize, row.H * _levelText);

		if (number % 2 == 1)
		{
			gui.Canvas.Rect(row, Color.Style.Surface.Track, row.H * 0.15f);
		}

		DrawLevelName(gui, UiWidgets.Cell(row, _columns, 0), level, number, size);
		DrawPlayer(gui, UiWidgets.Cell(row, _columns, 1), level.Own, level.OwnIsFaster, size);
		DrawPlayer(gui, UiWidgets.Cell(row, _columns, 2), level.Rival, level.RivalIsFaster, size);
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

	/// <summary>The highest medal, the best time, green when it is the faster one, and the attempts.</summary>
	private void DrawPlayer(ImGui gui, ImRect cell, LevelRow level, bool faster, float size)
	{
		if (level == null)
		{
			UiText.Draw(gui, _notReached, Color.Style.Text.Muted, cell, size, 0f);
			return;
		}

		float pad = cell.H * 0.15f;
		float icon = cell.H - pad * 2f;
		ImRect time = UiWidgets.Cell(cell, _playerColumns, 0);
		ImRect medal = new(time.X, time.Y + pad, icon, icon);
		ImRect words = new(medal.Right + pad * 2f, time.Y, time.Right - medal.Right - pad * 2f, time.H);

		DrawMedal(gui, medal, level);
		DrawTime(gui, words, level, faster, size);
		DuelBadges.DrawValue(gui, UiWidgets.Cell(cell, _playerColumns, 1), UiIcon.Repeat, level.Attempts,
			Color.Style.Text.Default, size);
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

	private static void DrawTime(ImGui gui, ImRect rect, LevelRow level, bool faster, float size)
	{
		if (level.PersonalBest == null)
		{
			UiText.Draw(gui, level.Status, Color.Style.Text.Muted, rect, size, 0f);
			return;
		}

		UiText.Draw(gui, level.PersonalBest, faster ? Color.Style.Status.Positive : Color.Style.Text.Default, rect, size, 0f);
	}

	private static void DrawBar(ImGui gui, ImRect row, string name, Color32 color, IReadOnlyList<TimelineSegment> timeline,
		double spentMs, float minute)
	{
		ImRect bar = UiWidgets.Cell(row, _barColumns, 1);
		float height = row.H * 0.45f;

		DrawName(gui, UiWidgets.Cell(row, _barColumns, 0), name, color);
		UiWidgets.Timeline(gui, new ImRect(bar.X, bar.Center.y - height * 0.5f, bar.W, height), timeline, minute);
		UiText.Right(gui, TimeFormatter.FormatDuration((int)spentMs), Color.Style.Text.Strong,
			UiWidgets.Cell(row, _barColumns, 2), gui.Style.Layout.TextSize);
	}
}
