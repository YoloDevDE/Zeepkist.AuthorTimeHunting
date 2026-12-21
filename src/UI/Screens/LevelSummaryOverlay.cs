using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using AuthorTimeHunting.Gamemodes;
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

	/// <summary>How tall a medal count's digits are, as a share of its row.</summary>
	private const float _countHeight = 0.6f;

	/// <summary>The room above the title, the title's size, and the room between it and the cards, in lines.</summary>
	private const float _topSpace = 1.2f;

	private const float _titleSize = 1.6f;

	private const float _titleGap = 0.5f;

	/// <summary>How tall the medal counts' row is, in lines, and how much of the column it is wide.</summary>
	private const float _medalRows = 1.4f;

	private const float _medalsWidth = 0.5f;

	/// <summary>How tall a level's card in the stack is, in lines, and the gaps under a card and under the top one.</summary>
	private const float _tileRows = 1.5f;

	private const float _tileGap = 0.12f;

	private const float _stackGap = 0.4f;

	/// <summary>The shape of a stack card's picture.</summary>
	private const float _pictureAspect = 16f / 9f;

	/// <summary>
	///     When the level just played is laid on top of the stack, after the rest of the run is in, how long that
	///     takes, and how far above its place it starts, in its own heights.
	/// </summary>
	private const float _dropAt = 1.7f;

	private const float _dropSeconds = 0.35f;

	private const float _dropHeight = 0.8f;

	/// <summary>The lines a card holds, its title included; the card is as tall as they are.</summary>
	private const float _cardLines = 10f;

	/// <summary>
	///     Where across a card its picture starts running into the panel behind the text, and where the panel is
	///     solid. The text starts where it is solid.
	/// </summary>
	private const float _fadeFrom = 0.22f;

	private const float _fadeTo = 0.44f;

	/// <summary>How many strips the fade is drawn in. Imui has no gradient of its own.</summary>
	private const int _fadeSteps = 28;

	/// <summary>How much of the picture the panel behind the text still lets through.</summary>
	private const float _panelOpacity = 0.65f;

	/// <summary>How much of the row the arrow between the two cards takes.</summary>
	private const float _arrowWidth = 0.06f;

	private const float _cardRadius = 0.04f;

	/// <summary>When this level's medal is counted in, and how long that takes.</summary>
	private const float _medalAt = 0.6f;

	private const float _medalSeconds = 0.8f;

	/// <summary>When this level's change to the clock is counted in, once the medal is done, and how long that takes.</summary>
	private const float _changeAt = 1.6f;

	private const float _changeSeconds = 0.8f;

	/// <summary>How tall the clock's digits are as a share of their row, and the change's as a share of the clock's.</summary>
	private const float _clockHeight = 0.75f;

	private const float _changeHeight = 0.55f;

	private const string _summaryTitle = "LEVEL SUMMARY";

	private const string _nextTitle = "UP NEXT";

	private const string _prepare = "Prepare yourself!";

	private const string _picking = "Picking the next level...";

	private const string _runTitle = "THE RUN SO FAR";

	private const string _broken = "BROKEN";

	private const string _refunded = "time refunded";

	/// <summary>
	///     When a broken level's stamp lands, how long it takes, how much bigger it starts, and its size as a
	///     multiple of the theme's text.
	/// </summary>
	private const float _stampAt = 0.35f;

	private const float _stampSeconds = 0.25f;

	private const float _stampGrow = 1.6f;

	private const float _stampSize = 1.1f;

	private static readonly Color32 _ath = Color.Zeepkist.Medal.Author;

	private static readonly string _spacedTitle = UiScreen.Spaced("AUTHOR TIME HUNTING");

	/// <summary>A stack card's text beside its picture: name over author, result, tries, time.</summary>
	private static readonly float[] _weights = [0.5f, 0.24f, 0.1f, 0.16f];

	private readonly UiFadeIn _latestFade = new(_dropAt);

	private readonly MedalArt _medals;

	private readonly UiFadeIn _nextFade = new(0.9f);

	private readonly UiFadeIn _runFade = new(1.3f);

	private readonly UiFadeIn _scoreFade = new(0.3f);

	private readonly HudSounds _sounds;

	private readonly UiFadeIn _summaryFade = new(0f);

	/// <summary>Whether the medal's chime and the clock's ticks have sounded, so each does once per summary.</summary>
	private bool _chimed;

	private NextLevelView _next;

	private AthController _run;

	private float _shownAt;

	private bool _ticked;

	private LevelSummaryView _view;

	public LevelSummaryOverlay(MedalArt medals, HudSounds sounds)
	{
		_medals = medals;
		_sounds = sounds;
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
		_chimed = false;
		_ticked = false;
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

		body.Space(_topSpace);
		UiText.Centre(gui, _spacedTitle, Color.Zeepkist.Medal.AuthorText, body.Row(_titleSize), text * _titleSize);
		body.Space(_titleGap);

		ImRect cards = body.Row(CardHeight(gui, text) / (text * _lineHeight));

		DrawCards(gui, cards, view, text);
		Chime(view);
		Tick(view);
		body.Space(0.3f);
		DrawScore(gui, body, view);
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
		InCard(gui, summary, () =>
		{
			DrawBackdrop(gui, summary, view.Uid);
			DrawSummary(gui, summary, view, text);
		});
		DrawBrokenStamp(gui, summary, view, text);
		_summaryFade.End(gui);

		_nextFade.Begin(gui);
		DrawArrow(gui, between);
		InCard(gui, next, () =>
		{
			DrawBackdrop(gui, next, _next?.LevelUid);
			DrawNext(gui, next, text);
		});
		_nextFade.End(gui);
	}

	/// <summary>Cuts what <paramref name="draw" /> puts on a card to the card's rounded shape, so no corner is sharp.</summary>
	private static void InCard(ImGui gui, ImRect card, Action draw)
	{
		gui.Canvas.PushRectMask(card, card.H * _cardRadius);

		try
		{
			draw();
		}
		finally
		{
			gui.Canvas.PopRectMask();
		}
	}

	private static void DrawSummary(ImGui gui, ImRect card, LevelSummaryView view, float text)
	{
		UiColumn side = Card(gui, card, _summaryTitle, view.StatusColour, text);
		float size = text * _cardText;

		Left(gui, view.Name, Color.Style.Text.LevelName, side.Row(_nameSize), size * _nameSize);
		Left(gui, view.ByAuthor, Color.Style.Text.AuthorName, side.Row(0.9f), size * 0.9f);
		Left(gui, view.StatusUpper, view.StatusColour, side.Row(_statusSize), size * _statusSize);

		Stat(gui, side.Row(1f), view.TargetName, view.TargetTime, Color.Zeepkist.Medal.AuthorText, size);
		Stat(gui, side.Row(1f), "Your Time", view.Best ?? "never finished", Color.Style.Text.Default, size);
		DrawDelta(gui, side.Row(1f), view, size);
		Stat(gui, side.Row(1f), "Attempts / Crashes", view.Attempts + " / " + view.Crashes, Color.Style.Text.Muted,
			size);
		Stat(gui, side.Row(1f), "Time Here", view.TimeHere, Color.Style.Text.Muted, size);
	}

	/// <summary>
	///     A broken level's picture dimmed under a stamp that says so, and that its time came back. The stamp lands
	///     a moment after the card, shrinking into place like one pressed onto paper.
	/// </summary>
	private void DrawBrokenStamp(ImGui gui, ImRect card, LevelSummaryView view, float text)
	{
		if (!view.Broken)
		{
			return;
		}

		gui.Canvas.Rect(new ImRect(card.X, card.Y, card.W * _fadeTo, card.H), Color.Style.Surface.Shade,
			card.H * _cardRadius);

		float press = UiMotion.Ease(Mathf.Clamp01((Time.unscaledTime - _shownAt - _stampAt) / _stampSeconds));

		if (press <= 0f)
		{
			return;
		}

		float size = text * _stampSize * Mathf.Lerp(_stampGrow, 1f, press);
		float height = size * 1.8f;
		float icon = height * 0.6f;
		float width = icon + UiText.Width(gui, _broken, size) + height;
		Vector2 centre = new(card.X + card.W * _fadeTo * 0.45f, card.Center.y + height * 0.4f);
		ImRect pill = new(centre.x - width * 0.5f, centre.y - height * 0.5f, width, height);

		gui.Canvas.Rect(pill, Faded(Color.Style.Action.Broken, press), height * 0.5f);
		UiIcons.Draw(gui, new ImRect(pill.X + height * 0.4f, pill.Y + (height - icon) * 0.5f, icon, icon),
			UiIcon.Warning, Faded(Color.Style.Surface.White, press));
		UiText.Draw(gui, _broken, Faded(Color.Style.Surface.White, press),
			new ImRect(pill.X + height * 0.4f + icon, pill.Y, width - height * 0.4f - icon, height), size, 0.5f);
		UiText.Centre(gui, _refunded, Faded(Color.Style.Text.Strong, press),
			new ImRect(pill.X - width, pill.Y - height, width * 3f, height), text * 0.85f);
	}

	private static Color32 Faded(Color32 colour, float opacity)
	{
		return new Color32(colour.r, colour.g, colour.b, (byte)(colour.a * opacity));
	}

	private void DrawNext(ImGui gui, ImRect card, float text)
	{
		UiColumn side = Card(gui, card, _nextTitle, _ath, text);
		float size = text * _cardText;

		if (_next == null)
		{
			Left(gui, _picking, Color.Style.Text.Muted, side.Row(1f), size);

			return;
		}

		Left(gui, _next.Name, Color.Style.Text.LevelName, side.Row(_nameSize), size * _nameSize);
		Left(gui, "by " + _next.Author, Color.Style.Text.AuthorName, side.Row(0.9f), size * 0.9f);
		side.Space(_statusSize);

		Stat(gui, side.Row(1f), RunSettings.NameOf(_next.Goal), _next.TargetTime, Color.Zeepkist.Medal.AuthorText,
			size);
		Stat(gui, side.Row(1f), RunSettings.NameOf(_next.SkipMedal), _next.SkipTime, Color.Zeepkist.Medal.Gold, size);
		side.Space(1f);
		Left(gui, _prepare, Color.Style.Status.Positive, side.Row(_statusSize), size * _statusSize);
	}

	/// <summary>The level's picture across the whole card, on the panel's color where there is none.</summary>
	private static void DrawBackdrop(ImGui gui, ImRect card, string levelUid)
	{
		float radius = card.H * _cardRadius;

		gui.Canvas.Rect(card, Color.Style.Surface.Panel, radius);
		UiThumbnail.DrawCover(gui, card, LevelThumbnails.Get(levelUid), radius);
	}

	/// <summary>
	///     A panel over the card's picture where the text goes, the picture running into it, an accent line along
	///     its top, and the column on the panel handed back for the card's lines, its title already in it.
	/// </summary>
	private static UiColumn Card(ImGui gui, ImRect card, string title, Color32 accent, float text)
	{
		float padding = Padding(gui);
		float line = text * _cardLine * _cardText;
		float radius = card.H * _cardRadius;

		DrawFade(gui, card, radius);
		gui.Canvas.Rect(new ImRect(card.X, card.Top - padding * 0.4f, card.W, padding * 0.4f), accent);

		float left = card.X + card.W * _fadeTo;
		UiColumn column = new(new ImRect(left, card.Y + padding, card.Right - padding - left, card.H - padding * 2f),
			line);

		UiText.Draw(gui, title, accent, column.Row(1f), text * 0.8f, 0f);
		column.Space(0.2f);

		return column;
	}

	/// <summary>
	///     Clear over the picture on the left, then thicker strip by strip until the panel is at
	///     <see cref="_panelOpacity" /> behind the text. That part keeps the card's rounded corners on the right.
	/// </summary>
	private static void DrawFade(ImGui gui, ImRect card, float radius)
	{
		Color32 panel = Color.Style.Surface.Panel;
		float from = card.X + card.W * _fadeFrom;
		float solid = card.X + card.W * _fadeTo;
		float step = (solid - from) / _fadeSteps;

		for (int i = 0; i < _fadeSteps; i++)
		{
			byte alpha = (byte)(255f * _panelOpacity * UiMotion.Ease((i + 1f) / _fadeSteps));

			gui.Canvas.Rect(new ImRect(from + step * i, card.Y, step, card.H),
				new Color32(panel.r, panel.g, panel.b, alpha));
		}

		Color32 back = new(panel.r, panel.g, panel.b, (byte)(255f * _panelOpacity));

		gui.Canvas.Rect(new ImRect(solid, card.Y, card.Right - solid, card.H), back,
			new ImRectRadius(0f, radius, radius));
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
		if (view.TargetDelta == null)
		{
			return;
		}

		Stat(gui, row, view.TargetDeltaLabel, view.TargetDelta, view.TargetDeltaColour, size);
	}

	/// <summary>
	///     The run so far, big and centered: the medals, and the time left under them, all digital. First this
	///     level's medal is counted in, then its change to the clock.
	/// </summary>
	private void DrawScore(ImGui gui, UiColumn body, LevelSummaryView view)
	{
		_scoreFade.Begin(gui);

		UiScreen.Rule(gui, body.Row(0.6f), _ath);

		ImRect row = body.Row(_medalRows);
		ImRect medals = new(row.X + row.W * (1f - _medalsWidth) * 0.5f, row.Y, row.W * _medalsWidth, row.H);

		DrawMedalCount(gui, UiWidgets.Column(gui, medals, 0, 3), _medals.Of(view.Goal), view.AuthorMedalsBefore,
			view.AuthorMedals, Color.Zeepkist.Medal.AuthorText);
		DrawMedalCount(gui, UiWidgets.Column(gui, medals, 1, 3), _medals.Of(view.SkipMedal), view.GoldMedalsBefore,
			view.GoldMedals, Color.Zeepkist.Medal.Gold);
		DrawPenaltyCount(gui, UiWidgets.Column(gui, medals, 2, 3), view);

		DrawClock(gui, body.Row(_scoreSize), view);

		_scoreFade.End(gui);
	}

	/// <summary>
	///     The time left as the run bar's digital display, in a neutral color. A penalty or a refund first stands
	///     beside it, then slides into it while the clock counts to its new value, lit in the change's color for
	///     just that moment.
	/// </summary>
	private void DrawClock(ImGui gui, ImRect row, LevelSummaryView view)
	{
		float counted = Progress(_changeAt, _changeSeconds);
		float eased = UiMotion.Ease(counted);
		float glow = view.TimeChangeMs == 0d ? 0f : Mathf.Sin(counted * Mathf.PI);
		Color32 colour = view.TimeChangeMs < 0d ? Color.Style.Status.Penalty : Color.Style.Status.Positive;

		string clock = Clock(view.TimeLeftMs - view.TimeChangeMs * (1d - eased));
		float height = row.H * _clockHeight;
		float width = UiSegments.Width(clock, height);
		ImRect face = new(row.X + (row.W - width) * 0.5f, row.Y + (row.H - height) * 0.5f, width, height);

		UiSegments.Draw(gui, face, clock, Color32.Lerp(Color.Style.Text.Default, colour, glow),
			Color.Style.Surface.Track);
		DrawChange(gui, face, ChangeText(view.TimeChangeMs), colour, eased);
	}

	/// <summary>"-5:00" or "+3:00"; null when the level did nothing to the clock.</summary>
	private static string ChangeText(double change)
	{
		if (change == 0d)
		{
			return null;
		}

		return (change < 0d ? "-" : "+") + Clock(Math.Abs(change));
	}

	/// <summary>A change to the right of a count, sliding into it and fading as it is counted in.</summary>
	private static void DrawChange(ImGui gui, ImRect face, string text, Color32 colour, float eased)
	{
		if (text == null || eased >= 1f)
		{
			return;
		}

		float height = face.H * _changeHeight;
		float width = UiSegments.Width(text, height);
		float x = Mathf.Lerp(face.Right + face.H * 0.4f, face.Center.x - width * 0.5f, eased);

		UiSegments.Draw(gui, new ImRect(x, face.Y + (face.H - height) * 0.5f, width, height), text,
			Faded(colour, 1f - eased), Faded(Color.Style.Surface.Track, 1f - eased));
	}

	private static string Clock(double milliseconds)
	{
		return TimeFormatter.FormatDuration((int)Math.Max(0d, milliseconds));
	}

	private void DrawMedalCount(ImGui gui, ImRect rect, Texture2D medal, int before, int count, Color32 colour)
	{
		ImRect icon = Group(gui, rect, before, count)
			.TakeLeft(IconSize(rect), gui.Style.Layout.InnerSpacing, out ImRect number);

		UiWidgets.Medal(gui, icon, medal, Tint(count, colour));
		DrawCount(gui, number, before, count, colour);
	}

	private void DrawPenaltyCount(ImGui gui, ImRect rect, LevelSummaryView view)
	{
		ImRect icon = Group(gui, rect, view.PenaltiesBefore, view.Penalties)
			.TakeLeft(IconSize(rect), gui.Style.Layout.InnerSpacing, out ImRect number);
		Color32 colour = Color.Style.Status.Penalty;

		UiIcons.Draw(gui, icon, UiIcon.Skull, Tint(view.Penalties, colour));
		DrawCount(gui, number, view.PenaltiesBefore, view.Penalties, colour);
	}

	/// <summary>
	///     A count as digital digits, counted in the way the clock is: a "+1" beside it slides into it, and the
	///     digits light up white for just that moment.
	/// </summary>
	private void DrawCount(ImGui gui, ImRect rect, int before, int count, Color32 colour)
	{
		float counted = Progress(_medalAt, _medalSeconds);
		float eased = UiMotion.Ease(counted);
		float glow = count == before ? 0f : Mathf.Sin(counted * Mathf.PI);
		string digits = Digits(Mathf.RoundToInt(Mathf.Lerp(before, count, eased)));
		string change = count == before ? null : "+" + Digits(count - before);

		float height = rect.H * _countHeight;
		ImRect face = new(rect.X, rect.Y + (rect.H - height) * 0.5f, UiSegments.Width(digits, height), height);

		UiSegments.Draw(gui, face, digits, Color32.Lerp(Tint(count, colour), Color.Style.Surface.White, glow),
			Color.Style.Surface.Track);
		DrawChange(gui, face, change, colour, eased);
	}

	/// <summary>The chime, once, as this level's medal is counted in. A penalty is no medal and does not ring.</summary>
	private void Chime(LevelSummaryView view)
	{
		bool medal = view.AuthorMedals != view.AuthorMedalsBefore || view.GoldMedals != view.GoldMedalsBefore;

		if (_chimed || !medal || Progress(_medalAt, _medalSeconds) <= 0f)
		{
			return;
		}

		_chimed = true;
		_sounds.Chime();
	}

	/// <summary>The ticks, once, as this level's change is counted into the clock.</summary>
	private void Tick(LevelSummaryView view)
	{
		if (_ticked || view.TimeChangeMs == 0d || Progress(_changeAt, _changeSeconds) <= 0f)
		{
			return;
		}

		_ticked = true;
		_sounds.Tick();
	}

	/// <summary>How far a step that starts <paramref name="at" /> seconds into the summary is, from 0 to 1.</summary>
	private float Progress(float at, float seconds)
	{
		return Mathf.Clamp01((Time.unscaledTime - _shownAt - at) / seconds);
	}

	private static string Digits(int count)
	{
		return count.ToString(CultureInfo.InvariantCulture);
	}

	/// <summary>
	///     The icon and its number as one group in the middle of its third, so the three counts sit under the
	///     middle of the screen instead of each hanging off the left of its third.
	/// </summary>
	private static ImRect Group(ImGui gui, ImRect rect, int before, int count)
	{
		float number = UiSegments.Width(Digits(Mathf.Max(before, count)), rect.H * _countHeight);
		float width = Mathf.Min(rect.W, IconSize(rect) + gui.Style.Layout.InnerSpacing + number + 2f);

		return new ImRect(rect.X + (rect.W - width) * 0.5f, rect.Y, width, rect.H);
	}

	private static float IconSize(ImRect rect)
	{
		return Mathf.Min(rect.H, rect.W * 0.5f);
	}

	private static Color32 Tint(int count, Color32 colour)
	{
		return count == 0 ? Color.Style.Text.Muted : colour;
	}

	/// <summary>The run so far, last of all: a stack of its levels, the one just played laid on top.</summary>
	private void DrawRun(ImGui gui, UiColumn body, LevelSummaryView view, float text)
	{
		_runFade.Begin(gui);

		UiText.Draw(gui, _runTitle, Color.Style.Text.Muted, body.Row(0.8f), text * 0.8f, 0f);
		DrawStack(gui, body, view.Recent, text);

		_runFade.End(gui);
	}

	/// <summary>
	///     The level just played on top, set apart, then as many of the ones before it as the column still has room
	///     for. A card drawn past the bottom of the screen is not clipped by anything - there is no window here.
	/// </summary>
	private void DrawStack(ImGui gui, UiColumn column, IReadOnlyList<LevelRow> recent, float text)
	{
		if (recent.Count == 0)
		{
			return;
		}

		float tile = text * _lineHeight * (_tileRows + _tileGap);

		DrawLatest(gui, column.Row(_tileRows), recent[0], text);
		column.Space(_stackGap);

		foreach (LevelRow level in recent.Skip(1))
		{
			if (column.Rest().H < tile)
			{
				continue;
			}

			DrawTile(gui, column.Row(_tileRows), level, text);
			column.Space(_tileGap);
		}
	}

	/// <summary>The level just played, dropping onto the stack from a little above its place once the rest is in.</summary>
	private void DrawLatest(ImGui gui, ImRect row, LevelRow level, float text)
	{
		float drop = UiMotion.Ease(Mathf.Clamp01((Time.unscaledTime - _shownAt - _dropAt) / _dropSeconds));
		ImRect dropped = new(row.X, row.Y + row.H * _dropHeight * (1f - drop), row.W, row.H);

		_latestFade.Begin(gui);
		DrawTile(gui, dropped, level, text);
		_latestFade.End(gui);
	}

	/// <summary>One level of the run as a small card: its picture, its name over its author, and how it went.</summary>
	private static void DrawTile(ImGui gui, ImRect tile, LevelRow level, float text)
	{
		float radius = tile.H * 0.12f;
		float gap = gui.Style.Layout.Spacing * 1.5f;
		float size = text * 0.9f;

		gui.Canvas.Rect(tile, Color.Style.Surface.Panel, radius);

		ImRect picture = new(tile.X, tile.Y, tile.H * _pictureAspect, tile.H);
		ImRect info = new(picture.Right + gap, tile.Y, tile.Right - picture.Right - gap * 2f, tile.H);
		ImRect names = UiWidgets.Cell(info, _weights, 0);
		float half = names.H * 0.5f;

		UiThumbnail.Draw(gui, picture, level.Uid, radius);
		Cell(gui, new ImRect(names.X, names.Y + half, names.W, half), level.Name, Color.Style.Text.LevelName, size, 0f);
		Cell(gui, new ImRect(names.X, names.Y, names.W, half), "by " + level.Author, Color.Style.Text.AuthorName,
			size * 0.85f, 0f);
		Cell(gui, UiWidgets.Cell(info, _weights, 1), level.Status, level.StatusColour, size, 0f);
		Cell(gui, UiWidgets.Cell(info, _weights, 2), level.Attempts, Color.Style.Text.Muted, size, 1f);
		Cell(gui, UiWidgets.Cell(info, _weights, 3), level.Duration, Color.Style.Text.Muted, size, 1f);
	}

	private static void Cell(ImGui gui, ImRect rect, string value, Color32 colour, float size, float alignX)
	{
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
