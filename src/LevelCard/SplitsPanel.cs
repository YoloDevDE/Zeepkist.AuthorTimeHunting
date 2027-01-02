using System;
using System.Collections.Generic;
using System.Linq;
using AuthorTimeHunting.Entities;
using AuthorTimeHunting.GameUi;
using AuthorTimeHunting.Hud;
using AuthorTimeHunting.QuickEdit;
using AuthorTimeHunting.RunBar;
using AuthorTimeHunting.Service;
using AuthorTimeHunting.States.Ath;
using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.Util;
using Imui.Controls;
using Imui.Core;
using UnityEngine;

namespace AuthorTimeHunting.LevelCard;

/// <summary>
///     The attempt so far, checkpoint by checkpoint, in the rows and columns the two Split settings pick. Under each number is
///     the one it is measured against, from <see cref="Level.ReferenceSplits" />: the game's live reference can be somebody
///     else's.
/// </summary>
public class SplitsPanel : HudBlock
{
	private const string _heading = "Splits";

	/// <summary>How big the column heads and the grey numbers under the others are, against the theme's text.</summary>
	private const float _smallSize = 0.8f;

	/// <summary>How many checkpoints still to come stay under the one being driven at, while there is room.</summary>
	private const int _ahead = 2;

	/// <summary>How tall a checkpoint's row is, in rows: room for a number and the grey one under it.</summary>
	private const float _stackedRows = 1.5f;

	/// <summary>How much of a stacked cell the number takes; the one under it has the rest.</summary>
	private const float _valueShare = 0.58f;

	/// <summary>How much bigger the one checkpoint of the Last mode is.</summary>
	private const float _lastScale = 1.4f;

	private const string _widestTime = "00:00.000";

	private const string _widestDelta = "+00:00.000";

	private const string _widestSpeed = "9999";

	public SplitsPanel()
		: base("ATH Splits", HudTarget.Splits)
	{
	}

	public override HudWindow Window => Plugin.Instance.MyConfig.SplitsWindow;

	public override bool Shows(RunHudView view)
	{
		return view != null && Plugin.Instance.MyConfig.Splits.Value;
	}

	/// <summary>
	///     The column heads, then the checkpoints the row mode picks, the finish under a rule where it shows. Compact leaves the
	///     column heads, the checkpoint driven last and the one driven at.
	/// </summary>
	protected override void DrawRows(ImGui gui, RunHudView view, AthCtx ctx)
	{
		SplitRowMode rows = Plugin.Instance.MyConfig.SplitRows.Value;

		if (rows == SplitRowMode.None)
		{
			DrawHeading(gui, _heading);
			return;
		}

		Folds.Draw(gui, _heading, () => DrawHeading(gui, _heading));

		IReadOnlyList<SplitRow> splits = Rows(ctx);
		List<(string Header, string Widest, Action<ImGui, ImRect, SplitRow> Draw)> columns = Columns(Mode());
		float scale = rows == SplitRowMode.Last ? _lastScale : 1f;
		float[] widths = Widths(gui, columns, scale);

		int current = Mathf.Min(Driven(ctx), splits.Count - 1);
		List<int> shown = Shown(rows, splits.Count - 1, Driven(ctx));

		DrawHeader(gui, columns, widths);

		if (Flipped())
		{
			shown.Reverse();
		}

		foreach (int index in shown)
		{
			bool finish = index == splits.Count - 1 && rows != SplitRowMode.Last;

			if (index == current || index == current - 1)
			{
				DrawCheckpoint(gui, splits[index], columns, widths, scale, finish);
				continue;
			}

			Folds.Draw(gui, $"Checkpoint {index}", () => DrawCheckpoint(gui, splits[index], columns, widths, scale, finish));
		}
	}

	/// <summary>Wide enough for every column the column mode shows.</summary>
	protected override float RowsWidth(ImGui gui)
	{
		List<(string Header, string Widest, Action<ImGui, ImRect, SplitRow> Draw)> columns = Columns(Mode());
		float scale = Plugin.Instance.MyConfig.SplitRows.Value == SplitRowMode.Last ? _lastScale : 1f;

		float rows = Widths(gui, columns, scale).Sum() + Gap(gui) * (columns.Count - 1);

		return Mathf.Max(rows, HeadingWidth(gui, _heading));
	}

	/// <summary>The checkpoint number reads from the left, every number after it from the right.</summary>
	private static float Align(int column)
	{
		return column == 0 ? 0f : 1f;
	}

	/// <summary>The column's cell in the row, counted from the left, or from the right while mirrored.</summary>
	private static ImRect Cell(ImGui gui, ImRect row, float[] widths, int column)
	{
		float along = widths.Take(column).Sum() + Gap(gui) * column;

		if (Mirrored())
		{
			return new ImRect(row.Right - along - widths[column], row.Y, widths[column], row.H);
		}

		return new ImRect(row.X + along, row.Y, widths[column], row.H);
	}

	/// <summary>The checkpoint's number, then the columns the mode shows, each with its head and its widest value.</summary>
	private static List<(string Header, string Widest, Action<ImGui, ImRect, SplitRow> Draw)> Columns(SplitColumnMode mode)
	{
		(string, string, Action<ImGui, ImRect, SplitRow>) label = ("CP", _widestSpeed, DrawLabel);
		(string, string, Action<ImGui, ImRect, SplitRow>) time = ("TIME", _widestTime, DrawTime);
		(string, string, Action<ImGui, ImRect, SplitRow>) delta = ("+/-", _widestDelta, DrawDelta);
		(string, string, Action<ImGui, ImRect, SplitRow>) speed = ("KM/H", _widestSpeed, DrawSpeed);

		return mode switch
		{
			SplitColumnMode.Time => [label, time, delta],
			SplitColumnMode.Delta => [label, delta],
			SplitColumnMode.Speed => [label, speed, ("+/-", "+999", DrawSpeedDelta)],
			SplitColumnMode.Compact => [label, ("TIME", _widestDelta, DrawTimeOverDelta), ("KM/H", "+999", DrawSpeedOverDelta)],
			_ => [label, time, delta, speed],
		};
	}

	private static void DrawCells(
		ImGui gui,
		ImRect row,
		SplitRow split,
		List<(string Header, string Widest, Action<ImGui, ImRect, SplitRow> Draw)> columns,
		float[] widths
	)
	{
		for (int column = 0; column < columns.Count; column++)
		{
			columns[column].Draw(gui, Cell(gui, row, widths, column), split);
		}
	}

	/// <summary>A checkpoint's row, the finish with its rule.</summary>
	private static void DrawCheckpoint(
		ImGui gui,
		SplitRow split,
		List<(string Header, string Widest, Action<ImGui, ImRect, SplitRow> Draw)> columns,
		float[] widths,
		float scale,
		bool finish
	)
	{
		DrawRule(gui, finish && !Flipped());
		DrawRow(gui, split, columns, widths, scale);
		DrawRule(gui, finish && Flipped());
	}

	private static void DrawDelta(ImGui gui, ImRect cell, SplitRow split)
	{
		UiText.Draw(gui, split.Delta, PaceColour(split.Pace), cell, gui.Style.Layout.TextSize, 1f);
	}

	private static void DrawHeader(
		ImGui gui,
		List<(string Header, string Widest, Action<ImGui, ImRect, SplitRow> Draw)> columns,
		float[] widths
	)
	{
		ImRect row = gui.AddLayoutRect(gui.GetLayoutWidth(), gui.GetRowHeight());
		float size = gui.Style.Layout.TextSize * _smallSize;

		for (int column = 0; column < columns.Count; column++)
		{
			UiText.Draw(gui, columns[column].Header, Color.Style.Text.Muted, Cell(gui, row, widths, column), size, Align(column));
		}

		gui.Canvas.Rect(new ImRect(row.X, row.Y, row.W, 1f), Color.Style.Surface.Outline);
	}

	private static void DrawLabel(ImGui gui, ImRect cell, SplitRow split)
	{
		UiText.Draw(gui, split.Label, Color.Style.Text.Muted, cell, gui.Style.Layout.TextSize, 0f);
	}

	/// <summary>A row, as tall as a number with the grey one under it, the one being driven at lit.</summary>
	private static void DrawRow(
		ImGui gui,
		SplitRow split,
		List<(string Header, string Widest, Action<ImGui, ImRect, SplitRow> Draw)> columns,
		float[] widths,
		float scale
	)
	{
		float text = gui.Style.Layout.TextSize;
		ImRect row = gui.AddLayoutRect(gui.GetLayoutWidth(), gui.GetRowHeight() * RowRows() * scale);

		if (split.Live)
		{
			gui.Canvas.Rect(row, Color.Style.Surface.Track);
			gui.Canvas.Rect(new ImRect(Mirrored() ? row.Right + 3f : row.X - 6f, row.Y, 3f, row.H), Color.Style.Text.Yours);
		}

		gui.Style.Layout.TextSize = text * scale;

		try
		{
			DrawCells(gui, row, split, columns, widths);
		}
		finally
		{
			gui.Style.Layout.TextSize = text;
		}
	}

	/// <summary>The rule that sets the finish apart from the checkpoints, above it or, flipped, under it.</summary>
	private static void DrawRule(ImGui gui, bool finish)
	{
		if (!finish)
		{
			return;
		}

		UiWidgets.Rule(gui);
	}

	private static void DrawSpeed(ImGui gui, ImRect cell, SplitRow split)
	{
		DrawStacked(gui, cell, split.Speed, PaceColour(split.SpeedPace), split.ReferenceSpeed, Color.Style.Text.Muted);
	}

	private static void DrawSpeedDelta(ImGui gui, ImRect cell, SplitRow split)
	{
		UiText.Draw(gui, split.SpeedDelta, PaceColour(split.SpeedPace), cell, gui.Style.Layout.TextSize, 1f);
	}

	private static void DrawSpeedOverDelta(ImGui gui, ImRect cell, SplitRow split)
	{
		DrawStacked(gui, cell, split.Speed, PaceColour(split.SpeedPace), split.SpeedDelta, PaceColour(split.SpeedPace));
	}

	/// <summary>A number with a smaller one under it, both from the right. One line tall, only the number shows.</summary>
	private static void DrawStacked(ImGui gui, ImRect cell, string value, Color32 colour, string under, Color32 underColour)
	{
		float size = gui.Style.Layout.TextSize;
		float top = cell.H * _valueShare;

		UiText.Draw(gui, value, colour, new ImRect(cell.X, cell.Top - top, cell.W, top), size, 1f);
		UiText.Draw(gui, under, underColour, new ImRect(cell.X, cell.Y, cell.W, cell.H - top), size * _smallSize, 1f);
	}

	private static void DrawTime(ImGui gui, ImRect cell, SplitRow split)
	{
		DrawStacked(gui, cell, split.Time, Color.Style.Text.Strong, split.ReferenceTime, Color.Style.Text.Muted);
	}

	private static void DrawTimeOverDelta(ImGui gui, ImRect cell, SplitRow split)
	{
		DrawStacked(gui, cell, split.Time, Color.Style.Text.Strong, split.Delta, PaceColour(split.Pace));
	}

	/// <summary>How many rows this attempt has driven: its checkpoints, and the finish as one more once it is through.</summary>
	private static int Driven(AthCtx ctx)
	{
		int checkpoints = GameStateObserver.CurrentSplits.Count;

		return ctx.CurrentLevel != null && FinishTime(ctx) >= 0d ? checkpoints + 1 : checkpoints;
	}

	/// <summary>
	///     The time on the board, and only while the level's clock is stopped between a scored
	///     finish and the next attempt - the same test <see cref="RaceTimeDisplay" /> makes.
	/// </summary>
	private static double FinishTime(AthCtx ctx)
	{
		return ctx.CurrentLevel == null || ctx.CurrentLevel.IsTiming ? -1d : ctx.LastRunTime;
	}

	/// <summary>
	///     The first checkpoint on screen in the All mode: the one being driven at, with a few driven ones above it.
	///     Worked out fresh every frame, so a respawn starts at the top and a finish shows the last ones.
	/// </summary>
	private static int First(int checkpoints)
	{
		int visible = Visible();

		if (checkpoints <= visible)
		{
			return 0;
		}

		int behind = Mathf.Max(0, visible - 1 - _ahead);

		return Mathf.Clamp(GameStateObserver.CurrentSplits.Count - behind, 0, checkpoints - visible);
	}

	/// <summary>Whether the rows go from the bottom up, the finish at the top.</summary>
	private static bool Flipped()
	{
		PluginConfig config = Plugin.Instance.MyConfig;

		return config.SplitsWindow.Flipped(config.SplitsMirrorVertical);
	}

	private static float Gap(ImGui gui)
	{
		return gui.Style.Layout.InnerSpacing * 2f * Stretch();
	}

	private static bool Mirrored()
	{
		PluginConfig config = Plugin.Instance.MyConfig;

		return config.SplitsWindow.Mirrored(config.SplitsMirrorHorizontal);
	}

	private static SplitColumnMode Mode()
	{
		return Plugin.Instance.MyConfig.SplitColumns.Value;
	}

	private static Color32 PaceColour(SplitPace pace)
	{
		return pace switch
		{
			SplitPace.Ahead => Color.Style.Split.Good,
			SplitPace.Behind => Color.Style.Split.Bad,
			_ => Color.Style.Text.Muted,
		};
	}

	/// <summary>The indexes from <paramref name="from" /> to <paramref name="to" />, kept to the rows there are.</summary>
	private static List<int> Range(int from, int to, int last)
	{
		int start = Mathf.Max(0, from);
		int end = Mathf.Min(last, to);

		return end < start ? [] : Enumerable.Range(start, end - start + 1).ToList();
	}

	/// <summary>Only Delta has no number with another under it, so only its rows are one line tall.</summary>
	private static float RowRows()
	{
		return Mode() == SplitColumnMode.Delta ? 1f : _stackedRows;
	}

	/// <summary>Before the hunt's first level only the empty finish row, so the frame is already in place.</summary>
	private static IReadOnlyList<SplitRow> Rows(AthCtx ctx)
	{
		Level level = ctx.CurrentLevel;

		if (level == null)
		{
			return SplitsTable.Build(0, SplitSet.Empty, SplitSet.Empty, -1d, -1d, -1d);
		}

		return SplitsTable.Build(
			GameStateObserver.CheckpointCount,
			GameStateObserver.CurrentSplits,
			level.ReferenceSplits,
			GameStateObserver.RunTime,
			FinishTime(ctx),
			level.PersonalBestTime
		);
	}

	/// <summary>
	///     The rows to show, as indexes into the checkpoints with the finish last. All shows Max Checkpoints Shown around the car and
	///     the finish; Adjacent the one driven last, the one driven at and the next; Driven the driven ones, the last
	///     as many as Max Checkpoints Shown, and the finish once it is driven; Last only the one driven last, or the finish once
	///     through.
	/// </summary>
	private static List<int> Shown(SplitRowMode mode, int checkpoints, int driven)
	{
		int first = First(checkpoints);
		int current = Mathf.Min(driven, checkpoints);

		return mode switch
		{
			SplitRowMode.Adjacent => Range(current - 1, current + 1, checkpoints),
			SplitRowMode.Driven => Range(Mathf.Max(0, driven - Visible()), driven - 1, checkpoints),
			SplitRowMode.Last => Range(Mathf.Max(0, driven - 1), Mathf.Max(0, driven - 1), checkpoints),
			_ => [.. Range(first, Mathf.Min(checkpoints, first + Visible()) - 1, checkpoints - 1), checkpoints],
		};
	}

	/// <summary>How far the Width setting stretches the columns.</summary>
	private static float Stretch()
	{
		return UiScale.Factor(Plugin.Instance.MyConfig.SplitsWindow.Width.Value);
	}

	/// <summary>How many checkpoints are on screen at once, as Max Checkpoints Shown says.</summary>
	private static int Visible()
	{
		return Plugin.Instance.MyConfig.SplitsMaxCheckpoints.Value;
	}

	/// <summary>Each column as wide as its widest value or its head, at the given size.</summary>
	private static float[] Widths(
		ImGui gui,
		List<(string Header, string Widest, Action<ImGui, ImRect, SplitRow> Draw)> columns,
		float scale
	)
	{
		float text = gui.Style.Layout.TextSize;

		return columns.Select(column => Mathf.Max(
					UiText.Width(gui, column.Widest, text * scale),
					UiText.Width(gui, column.Header, text * _smallSize)
				) * Stretch()
			)
			.ToArray();
	}
}
