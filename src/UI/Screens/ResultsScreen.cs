using System;
using System.Collections.Generic;
using AuthorTimeHunting.UI.Hud;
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
///     The end-of-run report: a large results screen with tabs, in the shape a party game
///     puts up when the round is over.
///     Opens no scrollable of its own: Imui's would cover the header, and every tab already scrolls.
/// </summary>
public class ResultsScreen : IZeepGUIDrawer
{
	private const string _windowTitle = "Run Report";

	private const float _widthFraction = 0.62f;
	private const float _heightFraction = 0.7f;
	private const float _minWidth = 560f;
	private const float _minHeight = 420f;

	private const float _headlineSize = 1.9f;
	private const float _medalRowSize = 2.2f;

	private const float _thumbnailMaxWidth = 360f;

	private const ImWindowFlag _windowFlags = ImWindowFlag.NoResizing;

	private static readonly float[] _levelWeights = [0.06f, 0.44f, 0.2f, 0.12f, 0.18f];

	private static readonly string[] _levelHeader = ["#", "LEVEL", "RESULT", "TRIES", "TIME"];

	private static readonly float[] _historyWeights = [0.26f, 0.24f, 0.24f, 0.11f, 0.15f];

	private static readonly string[] _historyHeader = ["WHEN", "MODE", "AT / GOLD / PEN", "LEVELS", "DRIVEN"];

	private readonly MedalArt _medals;

	private LevelRow _level;

	private bool _mouseOverWindow;
	private RunReportView _report;

	private RunReportView _run;

	public ResultsScreen(MedalArt medals)
	{
		_medals = medals;
	}

	public bool Visible => _report != null;

	public void OnZeepGUI(ImGui gui)
	{
		RunReportView report = _report;

		if (report == null)
		{
			return;
		}

		try
		{
			Draw(gui, report);
		}
		catch (Exception e)
		{
			Logger.LogError($"ResultsScreen: Draw failed, closing it: {e.Message}\n{e.StackTrace}");
			Close();
		}
	}

	public void Show(RunReportView report)
	{
		_report = report;
		_level = null;
		_run = null;
	}

	public void Close()
	{
		_report = null;
	}

	private void Draw(ImGui gui, RunReportView report)
	{
		ImRect screen = gui.Canvas.SafeScreenRect;
		float width = Mathf.Min(Mathf.Max(screen.W * _widthFraction, _minWidth), screen.W);
		float height = Mathf.Min(Mathf.Max(screen.H * _heightFraction, _minHeight), screen.H);

		ImRect rect = new(screen.Left + (screen.W - width) * 0.5f,
			screen.Bottom + (screen.H - height) * 0.5f,
			width,
			height);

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
			DrawHeadline(gui, report);
			DrawTabs(gui, report);
		}
		finally
		{
			gui.EndWindow();
		}

		if (!open)
		{
			Close();
		}
	}

	private void DrawHeadline(ImGui gui, RunReportView report)
	{
		float text = gui.Style.Layout.TextSize;
		float third = (gui.GetLayoutWidth() - gui.Style.Layout.Spacing * 2f) / 3f;
		float medalRow = gui.GetRowHeight() * _medalRowSize;

		Centered(gui, report.Kicker, UiText.Muted(gui), text * 0.9f);
		Centered(gui, report.PlayerName, UiText.Default(gui), text * _headlineSize);
		Centered(gui, report.Headline, Color.Zeepkist.Medal.AuthorText, text * 1.2f);

		gui.BeginHorizontal();
		DrawMedalCount(gui, third, medalRow, _medals.Author, report.AuthorMedals, Color.Zeepkist.Medal.AuthorText);
		DrawMedalCount(gui, third, medalRow, _medals.Gold, report.GoldMedals, Color.Zeepkist.Medal.Gold);
		UiWidgets.IconCount(gui, gui.AddLayoutRect(third, medalRow), UiIcon.Skull, report.Penalties,
			Color.Style.Status.Penalty);
		gui.EndHorizontal();

		gui.AddSpacing();
	}

	private static void Centered(ImGui gui, string text, Color32 colour, float size)
	{
		ImTextSettings settings = new(size, 0.5f, 0f, true);
		gui.Text(text.AsSpan(), in settings, colour);
	}

	/// <summary>The medal, then how many of it, in one third of the row. A zero is drawn muted.</summary>
	private static void DrawMedalCount(ImGui gui, float width, float height, Texture2D medal, int count,
		Color32 colour)
	{
		Color32 tint = count == 0 ? Color.Style.Text.Muted : colour;
		ImTextSettings settings = new(gui.Style.Layout.TextSize * 1.5f, 0f, 0.5f);

		gui.BeginHorizontal(width, height);
		DrawMedal(gui, medal, height);
		gui.Text(UiNumbers.Text(count).AsSpan(), in settings, tint);
		gui.EndHorizontal();
	}

	/// <summary>The game's own medal art, or nothing where the mod has not got a copy of it yet.</summary>
	private static void DrawMedal(ImGui gui, Texture2D medal, float size)
	{
		if (medal == null)
		{
			return;
		}

		gui.Image(medal, new ImSize(size, size), true);
	}

	private void DrawTabs(ImGui gui, RunReportView report)
	{
		ImRect pane = gui.AddLayoutRect(gui.GetLayoutWidth(), gui.GetLayoutHeight());

		gui.BeginTabsPane(pane);

		try
		{
			DrawTabPages(gui, report);
		}
		finally
		{
			gui.EndTabsPane();
		}
	}

	private void DrawTabPages(ImGui gui, RunReportView report)
	{
		if (gui.BeginTab("Summary".AsSpan()))
		{
			DrawRows(gui, report.Summary);
			gui.EndTab();
		}

		if (gui.BeginTab("Levels".AsSpan()))
		{
			DrawLevels(gui, report);
			gui.EndTab();
		}

		if (gui.BeginTab("Records".AsSpan()))
		{
			DrawRows(gui, report.Records);
			gui.EndTab();
		}

		if (gui.BeginTab("History".AsSpan()))
		{
			DrawHistory(gui, report);
			gui.EndTab();
		}
	}

	private static void DrawRows(ImGui gui, IReadOnlyList<ReportRow> rows)
	{
		UiWidgets.BeginLines(gui);

		foreach (ReportRow row in rows)
		{
			UiWidgets.Line(gui, row.Label, row.Value, row.ValueColour);
		}

		gui.EndTable();
	}

	private void DrawLevels(ImGui gui, RunReportView report)
	{
		if (_level != null)
		{
			DrawLevelDetail(gui, _level);
			return;
		}

		IReadOnlyList<LevelRow> levels = report.Levels;

		if (levels.Count == 0)
		{
			gui.Text("No levels were played.".AsSpan(), UiText.Muted(gui));
			return;
		}

		DrawLevelTable(gui, levels);
	}

	private void DrawLevelDetail(ImGui gui, LevelRow level)
	{
		float text = gui.Style.Layout.TextSize;

		if (gui.Button("Back to the list".AsSpan()))
		{
			_level = null;
		}

		DrawThumbnail(gui, level);

		Centered(gui, level.Name, Color.Style.Text.LevelName, text * 1.4f);
		Centered(gui, level.ByAuthor, Color.Style.Text.AuthorName, text * 0.9f);
		Centered(gui, level.StatusUpper, level.StatusColour, text * 1.5f);
		gui.AddSpacing();

		UiWidgets.BeginLines(gui);
		UiWidgets.Line(gui, "Author Time", level.AuthorTime, Color.Zeepkist.Medal.AuthorText);
		UiWidgets.Line(gui, "Gold Time", level.GoldTime, Color.Zeepkist.Medal.Gold);
		UiWidgets.Line(gui, "Your Best", level.BestWithDelta ?? "never finished",
			level.BestWithDelta == null ? UiText.Muted(gui) : level.StatusColour);
		gui.EndTable();

		gui.Separator("EFFORT".AsSpan());
		UiWidgets.BeginLines(gui);
		UiWidgets.Line(gui, "Attempts", level.Attempts, UiText.Default(gui));
		UiWidgets.Line(gui, "Crashes", level.Crashes, UiText.Default(gui));
		UiWidgets.Line(gui, "Wheels Lost", level.WheelsLost, UiText.Default(gui));
		UiWidgets.Line(gui, "Time Spent", level.Duration, UiText.Default(gui));
		gui.EndTable();
	}

	private static void DrawThumbnail(ImGui gui, LevelRow level)
	{
		float width = Mathf.Min(gui.GetLayoutWidth(), _thumbnailMaxWidth);
		ImRect row = gui.AddLayoutRectWithSpacing(gui.GetLayoutWidth(), width * 9f / 16f);
		ImRect box = new(row.X + (row.W - width) * 0.5f, row.Y, width, row.H);

		Texture2D thumbnail = LevelThumbnails.Get(level.Uid);

		if (thumbnail == null)
		{
			gui.Text("no thumbnail".AsSpan(), UiText.Muted(gui), box);
			return;
		}

		gui.Image(thumbnail, box);
	}

	private void DrawHistory(ImGui gui, RunReportView report)
	{
		if (_run != null)
		{
			DrawRunDetail(gui, _run);
			return;
		}

		IReadOnlyList<HistoryRow> history = report.History;

		if (history.Count == 0)
		{
			gui.Text("No runs recorded yet. This one is the first.".AsSpan(), UiText.Muted(gui));
			return;
		}

		BeginColumns(gui, _historyWeights);
		Header(gui, _historyHeader);

		foreach (HistoryRow record in history)
		{
			if (!DrawHistoryRow(gui, record))
			{
				continue;
			}

			_run = RunReportView.FromRecord(record.Record);
			_level = null;
		}

		gui.EndTable();
	}

	/// <summary>One past run; its date is the button that opens it.</summary>
	private static bool DrawHistoryRow(ImGui gui, HistoryRow record)
	{
		ImTextSettings right = new(gui.Style.Layout.TextSize, 1f);

		gui.TableNextRow();
		gui.TableNextColumn();
		bool clicked = gui.Button(record.When.AsSpan());
		gui.TableNextColumn();
		gui.Text(record.Gamemode.AsSpan(), Color.Style.Text.Default);
		gui.TableNextColumn();
		gui.Text(record.Medals.AsSpan(), Color.Zeepkist.Medal.AuthorText);
		gui.TableNextColumn();
		gui.Text(record.Levels.AsSpan(), in right, Color.Style.Text.Default);
		gui.TableNextColumn();
		gui.Text(record.Driven.AsSpan(), in right, Color.Style.Text.Default);

		return clicked;
	}

	private void DrawRunDetail(ImGui gui, RunReportView run)
	{
		if (_level != null)
		{
			DrawLevelDetail(gui, _level);
			return;
		}

		if (gui.Button("Back to the history".AsSpan()))
		{
			_run = null;
			return;
		}

		DrawHeadline(gui, run);
		DrawRows(gui, run.Summary);

		gui.Separator("LEVELS".AsSpan());

		if (run.Levels.Count == 0)
		{
			gui.Text("This run was recorded before levels were kept.".AsSpan(), UiText.Muted(gui));

			return;
		}

		DrawLevelTable(gui, run.Levels);
	}

	private void DrawLevelTable(ImGui gui, IReadOnlyList<LevelRow> levels)
	{
		BeginColumns(gui, _levelWeights);
		Header(gui, _levelHeader);

		foreach (LevelRow level in levels)
		{
			if (!DrawLevelRow(gui, level))
			{
				continue;
			}

			_level = level;
		}

		gui.EndTable();
	}

	private static void BeginColumns(ImGui gui, float[] weights)
	{
		float width = gui.GetLayoutWidth();

		gui.BeginTable(weights.Length);

		for (int column = 0; column < weights.Length; column++)
		{
			gui.TableSetColumnWidth(column, width * weights[column]);
		}
	}

	private static void Header(ImGui gui, string[] titles)
	{
		gui.TableNextRow();

		foreach (string title in titles)
		{
			gui.TableNextColumn();
			gui.Text(title.AsSpan(), UiText.Muted(gui));
		}
	}

	/// <summary>One level of the run; its name is the button that opens it.</summary>
	private static bool DrawLevelRow(ImGui gui, LevelRow level)
	{
		ImTextSettings right = new(gui.Style.Layout.TextSize, 1f);

		gui.TableNextRow();
		gui.TableNextColumn();
		gui.Text(UiNumbers.Text(level.Index).AsSpan(), UiText.Muted(gui));
		gui.TableNextColumn();
		bool clicked = gui.Button(level.Title.AsSpan());
		gui.TableNextColumn();
		gui.Text(level.Status.AsSpan(), level.StatusColour);
		gui.TableNextColumn();
		gui.Text(level.Attempts.AsSpan(), in right, UiText.Default(gui));
		gui.TableNextColumn();
		gui.Text(level.Duration.AsSpan(), in right, UiText.Default(gui));

		return clicked;
	}
}
