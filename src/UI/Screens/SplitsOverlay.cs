using System;
using System.Collections.Generic;
using AuthorTimeHunting.Entities;
using AuthorTimeHunting.Service;
using AuthorTimeHunting.States.Ath;
using AuthorTimeHunting.States.Ath.StateMachine;
using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.UI.Views;
using AuthorTimeHunting.Util;
using Imui.Controls;
using Imui.Core;
using UnityEngine;
using ZeepSDK.UI;
using Logger = AuthorTimeHunting.Util.Logger;

namespace AuthorTimeHunting.UI.Screens;

/// <summary>
///     The run so far, checkpoint by checkpoint, down the left edge of the screen. Measured
///     against <see cref="Level.BestSplits" />, not the game's live reference, which a setting
///     can point at somebody else's run.
/// </summary>
public class SplitsOverlay : IZeepGUIDrawer
{
	private const string _windowTitle = "Splits";

	private const float _widthFraction = 0.18f;
	private const float _minWidth = 240f;
	private const float _maxWidth = 380f;

	/// <summary>
	///     How much of the screen the list may take before it scrolls. A level with thirty checkpoints is rare and
	///     would otherwise draw a column taller than the game.
	/// </summary>
	private const float _heightCap = 0.7f;

	private const ImWindowFlag _windowFlags = ImWindowFlag.NoCloseButton | ImWindowFlag.NoResizing;

	private static readonly float[] _weights = [0.13f, 0.42f, 0.28f, 0.17f];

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

		try
		{
			Draw(gui, run.Ctx);
		}
		catch (Exception e)
		{
			Logger.LogError($"SplitsOverlay: Draw failed, hiding it: {e.Message}\n{e.StackTrace}");
			Visible = false;
		}
	}

	private void Draw(ImGui gui, AthCtx ctx)
	{
		Level level = ctx.CurrentLevel;

		IReadOnlyList<SplitRow> rows = SplitsTable.Build(GameStateObserver.CheckpointCount,
			GameStateObserver.CurrentSplits, level.BestSplits, GameStateObserver.RunTime, FinishTime(ctx),
			level.PersonalBestTime);

		float width = UiMetrics.Width(gui, _widthFraction, _minWidth, _maxWidth);

		ImRect rect = ImWindowPlacement.PlaceAutoSized(gui, _windowTitle.AsSpan(), width, Height(gui),
			ImWindowAnchor.MiddleLeft);

		bool open = true;

		if (!gui.BeginWindow(_windowTitle, ref open, ref _mouseOverWindow, rect, _windowFlags))
		{
			return;
		}

		try
		{
			DrawList(gui, rows);

			_contentHeight = UiMetrics.ContentHeight(gui);
		}
		finally
		{
			gui.EndWindow();
		}
	}

	/// <summary>Rows first, finish last, with a rule between them - the finish is not a checkpoint.</summary>
	private static void DrawList(ImGui gui, IReadOnlyList<SplitRow> rows)
	{
		DrawTable(gui, rows, 0, rows.Count - 1);
		gui.Separator();
		DrawTable(gui, rows, rows.Count - 1, rows.Count);
	}

	private static void DrawTable(ImGui gui, IReadOnlyList<SplitRow> rows, int first, int last)
	{
		float width = gui.GetLayoutWidth();

		gui.BeginTable(_weights.Length);

		for (int column = 0; column < _weights.Length; column++)
		{
			gui.TableSetColumnWidth(column, width * _weights[column]);
		}

		for (int i = first; i < last; i++)
		{
			DrawRow(gui, rows[i]);
		}

		gui.EndTable();
	}

	private static void DrawRow(ImGui gui, SplitRow split)
	{
		ImTextSettings right = new(gui.Style.Layout.TextSize, 1f);
		bool driven = split.Time != SplitsTable.NoTime;
		Color32 timeColour = driven ? Color.Style.Surface.White : Color.Style.Text.Muted;

		gui.TableNextRow();
		gui.TableNextColumn();
		gui.Text(split.Label.AsSpan(), Color.Style.Text.Muted);
		gui.TableNextColumn();
		gui.Text(split.Time.AsSpan(), timeColour);
		gui.TableNextColumn();
		gui.Text(split.Gap.AsSpan(), in right, PaceColour(split.Pace));
		gui.TableNextColumn();
		gui.Text(split.Speed.AsSpan(), in right, PaceColour(split.SpeedPace));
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
