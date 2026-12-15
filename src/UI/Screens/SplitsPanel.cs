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
///     The run so far, checkpoint by checkpoint, folded out under the <see cref="LevelCard" />. Measured
///     against <see cref="Level.ReferenceSplits" />, not the game's live reference, which a setting
///     can point at somebody else's run. Its width is measured from the widest thing each column can hold, so
///     nothing in it ever overlaps.
/// </summary>
public static class SplitsPanel
{
	private const string _noLevelCaption = "Waiting for the first level";

	/// <summary>How big the caption and the column heads are, as a multiple of the theme's text.</summary>
	private const float _headerSize = 0.8f;

	/// <summary>How wide the mark beside the checkpoint being driven at is.</summary>
	private const float _liveMark = 3f;

	private static readonly string[] _headers = ["CP", "TIME", "GAP", "KM/H"];

	/// <summary>The widest value each column can hold, in the order of <see cref="_headers" />.</summary>
	private static readonly string[] _widest = ["99", "00:00.000", "+00:00.000", "9999"];

	/// <summary>Wide enough for every column and for the caption, whichever needs more.</summary>
	public static float Width(ImGui gui, AthCtx ctx)
	{
		float[] columns = ColumnWidths(gui);
		float table = columns.Sum() + ColumnGap(gui) * (columns.Length - 1);

		return Mathf.Max(table, UiText.Width(gui, Caption(ctx.CurrentLevel), gui.Style.Layout.TextSize));
	}

	/// <summary>What the gaps are measured against, then the columns, the checkpoints and the finish under a rule.</summary>
	public static void Draw(ImGui gui, AthCtx ctx)
	{
		IReadOnlyList<SplitRow> rows = Rows(ctx);
		float[] columns = ColumnWidths(gui);

		UiText.Draw(gui, Caption(ctx.CurrentLevel), Color.Style.Text.Muted, UiMetrics.Row(gui, _headerSize),
			gui.Style.Layout.TextSize * _headerSize, 0f);
		DrawHeader(gui, columns);

		for (int i = 0; i < rows.Count - 1; i++)
		{
			DrawRow(gui, rows[i], columns);
		}

		UiWidgets.Rule(gui);
		DrawRow(gui, rows[rows.Count - 1], columns);
	}

	private static void DrawHeader(ImGui gui, float[] columns)
	{
		ImRect row = gui.AddLayoutRect(gui.GetLayoutWidth(), gui.GetRowHeight());
		float size = gui.Style.Layout.TextSize * _headerSize;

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

		if (split.Live)
		{
			gui.Canvas.Rect(row, Color.Style.Surface.Track);
			gui.Canvas.Rect(new ImRect(row.X - _liveMark * 2f, row.Y, _liveMark, row.H), Color.Style.Text.Yours);
		}

		UiText.Draw(gui, split.Label, Color.Style.Text.Muted, Cell(gui, row, columns, 0), size, Align(0));
		UiText.Draw(gui, split.Time, split.Driven ? Color.Style.Text.Strong : Color.Style.Text.Muted,
			Cell(gui, row, columns, 1), size, Align(1));
		UiText.Draw(gui, split.Gap, PaceColour(split.Pace), Cell(gui, row, columns, 2), size, Align(2));
		UiText.Draw(gui, split.Speed, PaceColour(split.SpeedPace), Cell(gui, row, columns, 3), size, Align(3));
	}

	/// <summary>The checkpoint number reads from the left, every number after it from the right.</summary>
	private static float Align(int column)
	{
		return column == 0 ? 0f : 1f;
	}

	private static ImRect Cell(ImGui gui, ImRect row, float[] columns, int column)
	{
		float x = row.X + columns.Take(column).Sum() + ColumnGap(gui) * column;

		return new ImRect(x, row.Y, columns[column], row.H);
	}

	private static float[] ColumnWidths(ImGui gui)
	{
		float size = gui.Style.Layout.TextSize;
		float[] widths = new float[_headers.Length];

		for (int column = 0; column < widths.Length; column++)
		{
			widths[column] = Mathf.Max(UiText.Width(gui, _widest[column], size),
				UiText.Width(gui, _headers[column], size * _headerSize));
		}

		return widths;
	}

	private static float ColumnGap(ImGui gui)
	{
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
			return "vs. your best finished run";
		}

		return level.ReferenceSplits.Count > 0 ? "vs. your best splits" : "No reference yet";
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
