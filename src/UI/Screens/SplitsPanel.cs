using System.Collections.Generic;
using System.Linq;
using AuthorTimeHunting.Entities;
using AuthorTimeHunting.Service;
using AuthorTimeHunting.States.Ath;
using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.UI.Views;
using AuthorTimeHunting.Util;
using Imui.Controls;
using Imui.Core;
using UnityEngine;

namespace AuthorTimeHunting.UI.Screens;

/// <summary>
///     The run so far, checkpoint by checkpoint, folded out under the <see cref="LevelCard" />. Every number of
///     this attempt has the one it is measured against beside it, small and grey: <see cref="Level.ReferenceSplits" />,
///     not the game's live reference, which a setting can point at somebody else's run. Its width is measured from
///     the widest thing each column can hold, so nothing in it ever overlaps.
/// </summary>
public static class SplitsPanel
{
	private const string _noLevelCaption = "Waiting for the first level";

	/// <summary>How big the caption, the column heads and the grey times to beat are, against the theme's text.</summary>
	private const float _smallSize = 0.8f;

	/// <summary>How many checkpoints are on screen at once. A level with more shows the part around the car.</summary>
	private const int _visibleCheckpoints = 10;

	/// <summary>How many checkpoints already driven stay above the one being driven at.</summary>
	private const int _behind = 6;

	/// <summary>How wide the mark beside the checkpoint being driven at is.</summary>
	private const float _liveMark = 3f;

	/// <summary>The columns: checkpoint, time, its reference, the difference, speed, its reference.</summary>
	private const int _label = 0;

	private const int _time = 1;
	private const int _referenceTime = 2;
	private const int _delta = 3;
	private const int _speed = 4;
	private const int _referenceSpeed = 5;

	/// <summary>A grey reference has no head of its own - it reads as part of the column before it.</summary>
	private static readonly string[] _headers = ["CP", "TIME", "", "+/-", "KM/H", ""];

	/// <summary>The widest value each column can hold, in the order of <see cref="_headers" />.</summary>
	private static readonly string[] _widest = ["9999", "00:00.000", "00:00.000", "+00:00.000", "9999", "9999"];

	/// <summary>Wide enough for every column and for the caption, whichever needs more.</summary>
	public static float Width(ImGui gui, AthCtx ctx)
	{
		float[] columns = ColumnWidths(gui);
		float table = columns.Sum() + Enumerable.Range(0, columns.Length).Sum(column => GapBefore(gui, column));

		return Mathf.Max(table, UiText.Width(gui, Caption(ctx.CurrentLevel), gui.Style.Layout.TextSize * _smallSize));
	}

	/// <summary>
	///     What the grey numbers are, then the columns, at most ten checkpoints around the car, and the finish
	///     under a rule.
	/// </summary>
	public static void Draw(ImGui gui, AthCtx ctx)
	{
		IReadOnlyList<SplitRow> rows = Rows(ctx);
		float[] columns = ColumnWidths(gui);
		int checkpoints = rows.Count - 1;
		int first = First(checkpoints);
		int end = Mathf.Min(checkpoints, first + _visibleCheckpoints);

		UiText.Draw(gui, Caption(ctx.CurrentLevel), Color.Style.Text.Muted, UiMetrics.Row(gui, _smallSize),
			gui.Style.Layout.TextSize * _smallSize, 0f);
		DrawHeader(gui, columns);

		for (int i = first; i < end; i++)
		{
			DrawRow(gui, rows[i], columns);
		}

		UiWidgets.Rule(gui);
		DrawRow(gui, rows[rows.Count - 1], columns);
	}

	/// <summary>
	///     The first checkpoint on screen: the one being driven at, with a few driven ones above it. Worked out
	///     fresh every frame, so a respawn starts at the top and a finish shows the last ones.
	/// </summary>
	private static int First(int checkpoints)
	{
		if (checkpoints <= _visibleCheckpoints)
		{
			return 0;
		}

		return Mathf.Clamp(GameStateObserver.CurrentSplits.Count - _behind, 0, checkpoints - _visibleCheckpoints);
	}

	private static void DrawHeader(ImGui gui, float[] columns)
	{
		ImRect row = gui.AddLayoutRect(gui.GetLayoutWidth(), gui.GetRowHeight());
		float size = gui.Style.Layout.TextSize * _smallSize;

		for (int column = 0; column < _headers.Length; column++)
		{
			UiText.Draw(gui, _headers[column], Color.Style.Text.Muted, Cell(gui, row, columns, column), size,
				Align(column));
		}

		gui.Canvas.Rect(new ImRect(row.X, row.Y, row.W, 1f), Color.Style.Surface.Outline);
	}

	private static void DrawRow(ImGui gui, SplitRow split, float[] columns)
	{
		ImRect row = gui.AddLayoutRect(gui.GetLayoutWidth(), gui.GetRowHeight());
		float size = gui.Style.Layout.TextSize;
		float small = size * _smallSize;

		if (split.Live)
		{
			gui.Canvas.Rect(row, Color.Style.Surface.Track);
			gui.Canvas.Rect(new ImRect(row.X - _liveMark * 2f, row.Y, _liveMark, row.H), Color.Style.Text.Yours);
		}

		UiText.Draw(gui, split.Label, Color.Style.Text.Muted, Cell(gui, row, columns, _label), size, Align(_label));
		UiText.Draw(gui, split.Time, Color.Style.Text.Strong, Cell(gui, row, columns, _time), size, Align(_time));
		UiText.Draw(gui, split.ReferenceTime, Color.Style.Text.Muted, Cell(gui, row, columns, _referenceTime), small,
			Align(_referenceTime));
		UiText.Draw(gui, split.Delta, PaceColour(split.Pace), Cell(gui, row, columns, _delta), size, Align(_delta));
		UiText.Draw(gui, split.Speed, PaceColour(split.SpeedPace), Cell(gui, row, columns, _speed), size,
			Align(_speed));
		UiText.Draw(gui, split.ReferenceSpeed, Color.Style.Text.Muted, Cell(gui, row, columns, _referenceSpeed),
			small, Align(_referenceSpeed));
	}

	/// <summary>The checkpoint number reads from the left, every number after it from the right.</summary>
	private static float Align(int column)
	{
		return column == _label ? 0f : 1f;
	}

	private static ImRect Cell(ImGui gui, ImRect row, float[] columns, int column)
	{
		float x = row.X;

		for (int before = 0; before < column; before++)
		{
			x += columns[before] + GapBefore(gui, before + 1);
		}

		return new ImRect(x, row.Y, columns[column], row.H);
	}

	private static float[] ColumnWidths(ImGui gui)
	{
		float[] widths = new float[_headers.Length];

		for (int column = 0; column < widths.Length; column++)
		{
			float size = gui.Style.Layout.TextSize * ValueSize(column);

			widths[column] = Mathf.Max(UiText.Width(gui, _widest[column], size),
				UiText.Width(gui, _headers[column], gui.Style.Layout.TextSize * _smallSize));
		}

		return widths;
	}

	/// <summary>The grey references are small, the attempt's own numbers full size.</summary>
	private static float ValueSize(int column)
	{
		return column is _referenceTime or _referenceSpeed ? _smallSize : 1f;
	}

	/// <summary>Wide between columns, narrow between a number and its grey reference, so the two read as a pair.</summary>
	private static float GapBefore(ImGui gui, int column)
	{
		if (column == _label)
		{
			return 0f;
		}

		if (column is _referenceTime or _referenceSpeed)
		{
			return gui.Style.Layout.Spacing;
		}

		return gui.Style.Layout.Spacing * 3f;
	}

	/// <summary>Before the hunt's first level only the empty finish row, so the frame is already in place.</summary>
	private static IReadOnlyList<SplitRow> Rows(AthCtx ctx)
	{
		Level level = ctx.CurrentLevel;

		if (level == null)
		{
			return SplitsTable.Build(0, SplitSet.Empty, SplitSet.Empty, -1d, -1d, -1d);
		}

		return SplitsTable.Build(GameStateObserver.CheckpointCount, GameStateObserver.CurrentSplits,
			level.ReferenceSplits, GameStateObserver.RunTime, FinishTime(ctx), level.PersonalBestTime);
	}

	private static string Caption(Level level)
	{
		if (level == null)
		{
			return _noLevelCaption;
		}

		if (level.HasFinishedReference)
		{
			return $"Grey: your fastest finish, {TimeFormatter.FormatTime(level.PersonalBestTime)}";
		}

		return level.ReferenceSplits.Count > 0 ? "Grey: your best at each checkpoint" : "Nothing to compare with yet";
	}

	private static Color32 PaceColour(SplitPace pace)
	{
		return pace switch
		{
			SplitPace.Ahead => Color.Style.Status.Positive,
			SplitPace.Behind => Color.Style.Status.Bad,
			_ => Color.Style.Text.Muted
		};
	}

	/// <summary>
	///     The time on the board, and only while the level's clock is stopped between a scored
	///     finish and the next attempt - the same test <see cref="Hud.RaceTimeDisplay" /> makes.
	/// </summary>
	private static double FinishTime(AthCtx ctx)
	{
		return ctx.CurrentLevel.IsTiming ? -1d : ctx.LastRunTime;
	}
}
