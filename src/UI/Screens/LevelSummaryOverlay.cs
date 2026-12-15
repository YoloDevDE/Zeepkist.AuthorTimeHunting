using System;
using AuthorTimeHunting.States.Ath.StateMachine;
using AuthorTimeHunting.UI.Hud;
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
///     The screen that comes up between levels. The level just played and the one up next sit side by side on
///     top, the medal counts under them, the run so far at the bottom - each coming in after the one before.
///     Painted on the canvas, not a window, so it takes no clicks; drawn at <see cref="UiScreen.Order" />.
/// </summary>
public class LevelSummaryOverlay : IZeepGUIDrawer
{
	private const float _lineHeight = 1.8f;

	/// <summary>The line inside a card, tighter so a picture's height holds the name, the verdict and the stats.</summary>
	private const float _cardLine = 1.35f;

	private const float _cardText = 0.9f;

	private const float _nameSize = 1.4f;

	private const float _statusSize = 1.3f;

	private const float _scoreSize = 2.2f;

	private const float _countSize = 1.5f;

	/// <summary>How tall the medal counts' row is, in lines, and how much of the column it is wide.</summary>
	private const float _medalRows = 1.4f;

	private const float _medalsWidth = 0.5f;

	private const float _recentRow = 1.1f;

	/// <summary>The lines a card holds, its title included; the card is as tall as they are.</summary>
	private const float _cardLines = 10f;

	/// <summary>How much of a card its picture takes, and the shape the game stores it in.</summary>
	private const float _thumbnailWidth = 0.4f;

	private const float _thumbnailAspect = 9f / 16f;

	/// <summary>How much of the row the arrow between the two cards takes.</summary>
	private const float _arrowWidth = 0.06f;

	private const float _cardRadius = 0.04f;

	/// <summary>When the medal counts roll over to include this level, and how long that takes.</summary>
	private const float _rollAt = 0.6f;

	private const float _rollSeconds = 0.35f;

	private const string _summaryTitle = "LEVEL SUMMARY";

	private const string _nextTitle = "UP NEXT";

	private const string _prepare = "Prepare yourself!";

	private const string _picking = "Picking the next level...";

	private static readonly Color32 _ath = Color.Zeepkist.Medal.Author;

	private static readonly float[] _weights = [0.07f, 0.38f, 0.31f, 0.1f, 0.14f];

	private readonly MedalArt _medals;

	private readonly UiFadeIn _nextFade = new(0.9f);

	private readonly UiFadeIn _runFade = new(1.3f);

	private readonly UiFadeIn _scoreFade = new(0.3f);

	private readonly UiFadeIn _summaryFade = new(0f);

	private NextLevelView _next;

	private AthController _run;

	private float _shownAt;

	private LevelSummaryView _view;

	public LevelSummaryOverlay(MedalArt medals)
	{
		_medals = medals;
	}

	public bool Visible => _view != null;

	public void OnZeepGUI(ImGui gui)
	{
		UiTheme.Read(gui);

		LevelSummaryView view = _view;

		if (view == null)
		{
			return;
		}

		try
		{
			Draw(gui, view);
		}
		catch (Exception e)
		{
			Logger.LogError($"LevelSummaryOverlay: Draw failed, closing it: {e.Message}\n{e.StackTrace}");
			Hide();
		}
	}

	public void Show(AthController run)
	{
		_run = run;
		_view = LevelSummaryView.From(run.Ctx);
		_next = null;
		_shownAt = Time.unscaledTime;
	}

	public void Hide()
	{
		_view = null;
		_run = null;
		_next = null;
	}

	private void Draw(ImGui gui, LevelSummaryView view)
	{
		gui.Canvas.PushOrder(UiScreen.Order);

		try
		{
			Paint(gui, view);
		}
		finally
		{
			gui.Canvas.PopOrder();
		}
	}

	private void Paint(ImGui gui, LevelSummaryView view)
	{
		ImRect screen = UiScreen.Full(gui);
		float text = gui.Style.Layout.TextSize;

		_next ??= NextLevelView.From(_run);

		gui.Canvas.Rect(screen, Color.Style.Surface.Shade);

		UiColumn body = new(UiScreen.Column(screen), text * _lineHeight);
		ImRect cards = body.Row(CardHeight(gui, text) / (text * _lineHeight));

		DrawCards(gui, cards, view, text);
		body.Space(0.3f);
		DrawScore(gui, body, view, text);
		body.Space(0.3f);
		DrawRun(gui, body, view, text);
	}

	/// <summary>The level just played, an arrow, and the level up next, the second one coming in after the first.</summary>
	private void DrawCards(ImGui gui, ImRect row, LevelSummaryView view, float text)
	{
		float arrow = row.W * _arrowWidth;
		float card = (row.W - arrow) * 0.5f;

		ImRect summary = new(row.X, row.Y, card, row.H);
		ImRect between = new(row.X + card, row.Y, arrow, row.H);
		ImRect next = new(row.X + card + arrow, row.Y, card, row.H);

		_summaryFade.Begin(gui);
		DrawSummary(gui, summary, view, text);
		_summaryFade.End(gui);

		_nextFade.Begin(gui);
		DrawArrow(gui, between);
		DrawNext(gui, next, text);
		_nextFade.End(gui);
	}

	private static void DrawSummary(ImGui gui, ImRect card, LevelSummaryView view, float text)
	{
		UiColumn side = Card(gui, card, _summaryTitle, view.StatusColour, view.Uid, text);
		float size = text * _cardText;

		Left(gui, view.Name, Color.Style.Text.LevelName, side.Row(_nameSize), size * _nameSize);
		Left(gui, view.ByAuthor, Color.Style.Text.AuthorName, side.Row(0.9f), size * 0.9f);
		Left(gui, view.StatusUpper, view.StatusColour, side.Row(_statusSize), size * _statusSize);

		Stat(gui, side.Row(1f), "Author Time", view.AuthorTime, Color.Zeepkist.Medal.AuthorText, size);
		Stat(gui, side.Row(1f), "Your Time", view.Best ?? "never finished", Color.Style.Text.Default, size);
		DrawDelta(gui, side.Row(1f), view, size);
		Stat(gui, side.Row(1f), "Attempts / Crashes", view.Attempts + " / " + view.Crashes, Color.Style.Text.Muted,
			size);
		Stat(gui, side.Row(1f), "Time Here", view.TimeHere, Color.Style.Text.Muted, size);
	}

	private void DrawNext(ImGui gui, ImRect card, float text)
	{
		UiColumn side = Card(gui, card, _nextTitle, _ath, _next?.LevelUid, text);
		float size = text * _cardText;

		if (_next == null)
		{
			Left(gui, _picking, Color.Style.Text.Muted, side.Row(1f), size);

			return;
		}

		Left(gui, _next.Name, Color.Style.Text.LevelName, side.Row(_nameSize), size * _nameSize);
		Left(gui, "by " + _next.Author, Color.Style.Text.AuthorName, side.Row(0.9f), size * 0.9f);
		side.Space(_statusSize);

		Stat(gui, side.Row(1f), "Author Time", _next.AuthorTime, Color.Zeepkist.Medal.AuthorText, size);
		Stat(gui, side.Row(1f), "Gold Time", _next.GoldTime, Color.Zeepkist.Medal.Gold, size);
		side.Space(1f);
		Left(gui, _prepare, Color.Style.Status.Positive, side.Row(_statusSize), size * _statusSize);
	}

	/// <summary>
	///     A panel with its title over a picture of the level on the left, an accent line along its top, and the
	///     column beside the picture handed back for the card's lines.
	/// </summary>
	private static UiColumn Card(ImGui gui, ImRect card, string title, Color32 accent, string levelUid, float text)
	{
		float padding = Padding(gui);
		float line = text * _cardLine * _cardText;

		gui.Canvas.Rect(card, Color.Style.Surface.Panel, card.H * _cardRadius);
		gui.Canvas.Rect(new ImRect(card.X, card.Top - padding * 0.4f, card.W, padding * 0.4f), accent);

		ImRect inside = new(card.X + padding, card.Y + padding, card.W - padding * 2f, card.H - padding * 2f);
		UiColumn column = new(inside, line);

		UiText.Draw(gui, title, accent, column.Row(1f), text * 0.8f, 0f);
		column.Space(0.2f);

		ImRect rest = column.Rest();
		float width = rest.W * _thumbnailWidth;
		float height = width * _thumbnailAspect;
		float gap = padding;

		DrawThumbnail(gui, new ImRect(rest.X, rest.Top - height, width, height), levelUid, text);

		return new UiColumn(new ImRect(rest.X + width + gap, rest.Y, rest.W - width - gap, rest.H), line);
	}

	private static float CardHeight(ImGui gui, float text)
	{
		return _cardLines * text * _cardLine * _cardText + Padding(gui) * 2f;
	}

	private static float Padding(ImGui gui)
	{
		return gui.Style.Layout.Spacing * 2f;
	}

	private static void DrawArrow(ImGui gui, ImRect rect)
	{
		float size = Mathf.Min(rect.W, rect.H) * 0.6f;
		ImRect icon = new(rect.X + (rect.W - size) * 0.5f, rect.Y + (rect.H - size) * 0.5f, size, size);

		UiIcons.Draw(gui, icon, UiIcon.Play, _ath);
	}

	private static void DrawDelta(ImGui gui, ImRect row, LevelSummaryView view, float size)
	{
		if (view.AuthorDelta == null)
		{
			return;
		}

		Stat(gui, row, view.AuthorDeltaLabel, view.AuthorDelta, view.AuthorDeltaColour, size);
	}

	private static void DrawThumbnail(ImGui gui, ImRect box, string levelUid, float text)
	{
		Texture2D thumbnail = LevelThumbnails.Get(levelUid);

		if (thumbnail == null)
		{
			gui.Canvas.Rect(box, Color.Style.Surface.Track, box.H * 0.05f);
			gui.Canvas.Text("no thumbnail".AsSpan(), Color.Style.Text.Muted, box, text * 0.8f);

			return;
		}

		gui.Image(thumbnail, box);
	}

	/// <summary>
	///     The run so far, big and centered: the medals, and the time left under them. The counts roll over to
	///     include this level the way the attempt number does at the start.
	/// </summary>
	private void DrawScore(ImGui gui, UiColumn body, LevelSummaryView view, float text)
	{
		_scoreFade.Begin(gui);

		UiScreen.Rule(gui, body.Row(0.6f), _ath);

		ImRect row = body.Row(_medalRows);
		ImRect medals = new(row.X + row.W * (1f - _medalsWidth) * 0.5f, row.Y, row.W * _medalsWidth, row.H);
		float roll = Mathf.Clamp01((Time.unscaledTime - _shownAt - _rollAt) / _rollSeconds);

		DrawMedalCount(gui, UiWidgets.Column(gui, medals, 0, 3), _medals.Author, view.AuthorMedalsBefore,
			view.AuthorMedals, Color.Zeepkist.Medal.AuthorText, roll);
		DrawMedalCount(gui, UiWidgets.Column(gui, medals, 1, 3), _medals.Gold, view.GoldMedalsBefore,
			view.GoldMedals, Color.Zeepkist.Medal.Gold, roll);
		DrawPenaltyCount(gui, UiWidgets.Column(gui, medals, 2, 3), view, roll);

		gui.Canvas.Text(view.TimeLeft.AsSpan(), Color.Style.Status.Positive, body.Row(_scoreSize), text * _scoreSize);

		_scoreFade.End(gui);
	}

	private static void DrawMedalCount(ImGui gui, ImRect rect, Texture2D medal, int before, int count,
		Color32 colour, float roll)
	{
		ImRect icon = rect.TakeLeft(IconSize(rect), gui.Style.Layout.InnerSpacing, out ImRect number);

		UiWidgets.Medal(gui, icon, medal, Tint(count, colour));
		UiRoll.Draw(gui, number, before, count, roll, Tint(count, colour), gui.Style.Layout.TextSize * _countSize);
	}

	private static void DrawPenaltyCount(ImGui gui, ImRect rect, LevelSummaryView view, float roll)
	{
		ImRect icon = rect.TakeLeft(IconSize(rect), gui.Style.Layout.InnerSpacing, out ImRect number);
		Color32 colour = Color.Style.Status.Penalty;

		UiIcons.Draw(gui, icon, UiIcon.Skull, Tint(view.Penalties, colour));
		UiRoll.Draw(gui, number, view.PenaltiesBefore, view.Penalties, roll, Tint(view.Penalties, colour),
			gui.Style.Layout.TextSize * _countSize);
	}

	private static float IconSize(ImRect rect)
	{
		return Mathf.Min(rect.H, rect.W * 0.5f);
	}

	private static Color32 Tint(int count, Color32 colour)
	{
		return count == 0 ? Color.Style.Text.Muted : colour;
	}

	/// <summary>The run so far, last of all: as many of its levels as the screen still has room for.</summary>
	private void DrawRun(ImGui gui, UiColumn body, LevelSummaryView view, float text)
	{
		_runFade.Begin(gui);

		DrawRecentHeader(gui, body.Row(1f), text);
		DrawRecent(gui, body, view, text);

		_runFade.End(gui);
	}

	/// <summary>
	///     As much of the run as the column still has room for. A row drawn past the bottom of the
	///     screen is not clipped by anything - there is no window here to clip it.
	/// </summary>
	private static void DrawRecent(ImGui gui, UiColumn column, LevelSummaryView view, float text)
	{
		float line = text * _lineHeight * _recentRow;

		foreach (LevelRow level in view.Recent)
		{
			if (column.Rest().H < line)
			{
				continue;
			}

			DrawRecentRow(gui, column.Row(_recentRow), level, text);
		}
	}

	private static void DrawRecentHeader(ImGui gui, ImRect row, float text)
	{
		float size = text * 0.8f;

		Cell(gui, row, 0, "#", Color.Style.Text.Muted, size, 0f);
		Cell(gui, row, 1, "LEVEL", Color.Style.Text.Muted, size, 0f);
		Cell(gui, row, 2, "RESULT", Color.Style.Text.Muted, size, 0f);
		Cell(gui, row, 3, "TRIES", Color.Style.Text.Muted, size, 1f);
		Cell(gui, row, 4, "TIME", Color.Style.Text.Muted, size, 1f);
	}

	private static void DrawRecentRow(ImGui gui, ImRect row, LevelRow level, float text)
	{
		float size = text * 0.9f;

		Cell(gui, row, 0, UiNumbers.Text(level.Index), Color.Style.Text.Muted, size, 0f);
		Cell(gui, row, 1, level.Name, Color.Style.Text.LevelName, size, 0f);
		Cell(gui, row, 2, level.Status, level.StatusColour, size, 0f);
		Cell(gui, row, 3, level.Attempts, Color.Style.Text.Muted, size, 1f);
		Cell(gui, row, 4, level.Duration, Color.Style.Text.Muted, size, 1f);
	}

	private static void Cell(ImGui gui, ImRect row, int column, string value, Color32 colour, float size, float alignX)
	{
		ImRect rect = UiWidgets.Cell(row, _weights, column);

		gui.Canvas.PushClipRect(rect);

		try
		{
			gui.Canvas.Text(value.AsSpan(), colour, rect, UiText.Fit(gui, value, size, rect.W), alignX);
		}
		finally
		{
			gui.Canvas.PopClipRect();
		}
	}

	private static void Stat(ImGui gui, ImRect row, string label, string value, Color32 colour, float size)
	{
		gui.Canvas.Text(label.AsSpan(), Color.Style.Text.Muted, row, size, 0f);
		gui.Canvas.Text(value.AsSpan(), colour, row, size, 1f);
	}

	private static void Left(ImGui gui, string value, Color32 colour, ImRect row, float size)
	{
		if (string.IsNullOrEmpty(value))
		{
			return;
		}

		gui.Canvas.Text(value.AsSpan(), colour, row, UiText.Fit(gui, value, size, row.W), 0f);
	}
}
