using System;
using System.Collections.Generic;
using System.Linq;
using AuthorTimeHunting.Entities;
using AuthorTimeHunting.Service;
using AuthorTimeHunting.States.Ath;
using AuthorTimeHunting.States.Ath.StateMachine;
using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.UI.Views;
using AuthorTimeHunting.Util;
using Imui.Controls;
using Imui.Core;
using Imui.Style;
using UnityEngine;
using ZeepSDK.UI;
using Logger = AuthorTimeHunting.Util.Logger;

namespace AuthorTimeHunting.UI.Screens;

/// <summary>
///     The run so far, checkpoint by checkpoint, down the left edge of the screen. Measured
///     against <see cref="Level.ReferenceSplits" />, not the game's live reference, which a setting
///     can point at somebody else's run. Its width is measured from the widest thing each column can hold, so
///     nothing in it ever overlaps.
/// </summary>
public class SplitsOverlay : IZeepGUIDrawer
{
	private const string _windowTitle = "Splits";

	/// <summary>
	///     How much of the screen the list may take before it scrolls. A level with thirty checkpoints is rare and
	///     would otherwise draw a column taller than the game.
	/// </summary>
	private const float _heightCap = 0.7f;

	private const float _headerSize = 0.8f;

	private const ImWindowFlag _windowFlags = ImWindowFlag.NoCloseButton | ImWindowFlag.NoResizing;

	private static readonly string[] _headers = ["CP", "TIME", "GAP", "KM/H"];

	/// <summary>The widest value each column can hold, in the order of <see cref="_headers" />.</summary>
	private static readonly string[] _widest = ["99", "00:00.000", "+00:00.000", "9999"];

	/// <summary>Comes in last, after the Run Bar and the Level Card.</summary>
	private readonly UiFadeIn _fade = new(0.6f);

	private float _contentHeight;

	private bool _mouseOverWindow;

	public AthController ActiveRun { get; set; }

	public bool Visible { get; set; } = true;

	public void OnZeepGUI(ImGui gui)
	{
		AthController run = ActiveRun;

		if (!Visible || run?.Ctx.CurrentLevel == null || !Plugin.Instance.MyConfig.Splits.Value)
		{
			return;
		}

		_fade.Begin(gui);

		try
		{
			Draw(gui, run.Ctx);
		}
		catch (Exception e)
		{
			Logger.LogError($"SplitsOverlay: Draw failed, hiding it: {e.Message}\n{e.StackTrace}");
			Visible = false;
		}
		finally
		{
			_fade.End(gui);
		}
	}

	private void Draw(ImGui gui, AthCtx ctx)
	{
		Level level = ctx.CurrentLevel;

		IReadOnlyList<SplitRow> rows = SplitsTable.Build(GameStateObserver.CheckpointCount,
			GameStateObserver.CurrentSplits, level.ReferenceSplits, GameStateObserver.RunTime, FinishTime(ctx),
			level.PersonalBestTime);

		string caption = Caption(level);
		float[] columns = ColumnWidths(gui);

		ImRect rect = ImWindowPlacement.PlaceAutoSized(gui, _windowTitle.AsSpan(), Width(gui, columns, caption),
			Height(gui), ImWindowAnchor.MiddleLeft);

		bool open = true;

		ImStyleWindow style = UiWindow.Translucent(gui);
		bool began = gui.BeginWindow(_windowTitle, ref open, ref _mouseOverWindow, rect, _windowFlags);

		gui.Style.Window = style;

		if (!began)
		{
			return;
		}

		try
		{
			DrawList(gui, rows, columns, caption);

			_contentHeight = UiMetrics.ContentHeight(gui);
		}
		finally
		{
			gui.EndWindow();
		}
	}

	/// <summary>What the gaps are measured against, then the columns, the checkpoints and the finish under a rule.</summary>
	private static void DrawList(ImGui gui, IReadOnlyList<SplitRow> rows, float[] columns, string caption)
	{
		UiText.Left(gui, caption, Color.Style.Text.Muted, UiMetrics.Row(gui, 1f));
		DrawHeader(gui, columns);

		for (int i = 0; i < rows.Count - 1; i++)
		{
			DrawRow(gui, rows[i], columns);
		}

		gui.Separator();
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
	}

	private static void DrawRow(ImGui gui, SplitRow split, float[] columns)
	{
		ImRect row = gui.AddLayoutRect(gui.GetLayoutWidth(), gui.GetRowHeight());
		float size = gui.Style.Layout.TextSize;

		if (split.Live)
		{
			gui.Canvas.Rect(row, Color.Style.Surface.Track);
		}

		UiText.Draw(gui, split.Label, Color.Style.Text.Muted, Cell(gui, row, columns, 0), size, Align(0));
		UiText.Draw(gui, split.Time, split.Driven ? Color.Style.Surface.White : Color.Style.Text.Muted,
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

	/// <summary>Wide enough for every column and for the caption, whichever needs more.</summary>
	private static float Width(ImGui gui, float[] columns, string caption)
	{
		float table = columns.Sum() + ColumnGap(gui) * (columns.Length - 1);
		float content = Mathf.Max(table, UiText.Width(gui, caption, gui.Style.Layout.TextSize));

		return content + gui.Style.Window.ContentPadding.Horizontal + UiMetrics.Slack(gui) * 2f;
	}

	private static string Caption(Level level)
	{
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

	private float Height(ImGui gui)
	{
		float cap = gui.Canvas.SafeScreenRect.H * _heightCap;

		return Mathf.Min(UiMetrics.WindowHeight(gui, _contentHeight, 12f), cap);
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
