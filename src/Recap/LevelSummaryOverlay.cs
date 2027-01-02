using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using AuthorTimeHunting.Entities;
using AuthorTimeHunting.Gamemodes;
using AuthorTimeHunting.History;
using AuthorTimeHunting.Menu;
using AuthorTimeHunting.RunBar;
using AuthorTimeHunting.Service;
using AuthorTimeHunting.Sound;
using AuthorTimeHunting.Start;
using AuthorTimeHunting.States;
using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.Util;
using Imui.Controls;
using Imui.Core;
using UnityEngine;
using ZeepSDK.UI;
using Logger = AuthorTimeHunting.Util.Logger;

namespace AuthorTimeHunting.Recap;

/// <summary>
///     The screen that comes up between levels. The level just played and the one up next sit side by side on
///     top, the medal counts under them, the run so far at the bottom - all fading in together, then the medal and
///     then the clock counted in. Painted on the canvas, not a window, so it takes no clicks. In multiplayer the
///     <see cref="LobbySummary" /> is in its place.
/// </summary>
public class LevelSummaryOverlay : IZeepGUIDrawer
{
	private const float _lineHeight = 1.8f;

	/// <summary>The line inside a card, tighter so a picture's height holds the name, the verdict and the stats.</summary>
	private const float _cardLine = 1.35f;

	private const float _cardText = 0.9f;

	private const float _nameSize = 1.4f;

	private const float _statusSize = 1.3f;

	/// <summary>How big a card's labels and its values are, against its text: small and gray, big and in color.</summary>
	private const float _labelSize = 0.85f;

	private const float _valueSize = 1.2f;

	/// <summary>How tall a row with a value is, in card lines, so the bigger value has room.</summary>
	private const float _valueRows = 1.2f;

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

	/// <summary>The shape of a level's picture, on the two cards and in the stack.</summary>
	private const float _pictureAspect = 16f / 9f;

	/// <summary>
	///     How long the level just played takes to drop onto the stack while the screen fades in, and how far above
	///     its place it starts, in its own heights.
	/// </summary>
	private const float _dropSeconds = 0.35f;

	private const float _dropHeight = 0.8f;

	/// <summary>The lines of text under a card's picture, its title included.</summary>
	private const float _cardLines = 9f;

	/// <summary>The two cards, smaller than the column, in its middle, and their text against the theme's.</summary>
	private const float _cardScale = 0.68f;

	private const float _cardTextScale = 0.8f;

	/// <summary>How much of the row the arrow between the two cards takes.</summary>
	private const float _arrowWidth = 0.06f;

	private const float _cardRadius = 0.04f;

	/// <summary>
	///     How long the screen takes to fade in, the pause after it before the first animation, and the pause
	///     between one animation and the next, so each can be seen on its own.
	/// </summary>
	private const float _fadedAt = 0.6f;

	private const float _firstPause = 0.5f;

	private const float _pause = 0.4f;

	/// <summary>When this level's medal is counted in, once the stamp is down, and how long that takes.</summary>
	private const float _medalAt = _stampAt + _stampSeconds + _pause;

	private const float _medalSeconds = 0.8f;

	/// <summary>When this level's change to the clock is counted in, once the medal is done, and how long that takes.</summary>
	private const float _changeAt = _medalAt + _medalSeconds + _pause;

	private const float _changeSeconds = 0.8f;

	/// <summary>How tall the clock's digits are as a share of their row, and the change's as a share of the clock's.</summary>
	private const float _clockHeight = 0.75f;

	private const float _changeHeight = 0.55f;

	/// <summary>How wide and how tall the tiles beside the clock are, as shares of its row.</summary>
	private const float _timeTileWidth = 0.2f;

	private const float _timeTileHeight = 0.8f;

	private const string _summaryTitle = "LEVEL SUMMARY";

	private const string _nextTitle = "UP NEXT";

	private const string _prepare = "Prepare yourself!";

	private const string _picking = "Picking the next level...";

	private const string _recap = "Recap";

	private const string _huntIsOver = "Your hunt is over";

	/// <summary>How much of the picture's height the recap's symbol takes.</summary>
	private const float _recapIcon = 0.5f;

	private const string _runTitle = "THE HUNT SO FAR";

	private const string _refunded = "time refunded";

	/// <summary>How big the lines under and over the stamp are.</summary>
	private const float _stampNote = 0.85f;

	/// <summary>
	///     When the stamp with how the level ended lands, the first animation once the screen is in, how long it
	///     takes, how much bigger it starts, and its size as a multiple of the theme's text.
	/// </summary>
	private const float _stampAt = _fadedAt + _firstPause;

	private const float _stampSeconds = 0.25f;

	private const float _stampGrow = 1.6f;

	private const float _stampSize = 1.1f;

	/// <summary>How far a medal skip's stamp is darkened from its medal's color, so white text reads on it.</summary>
	private const float _stampDarken = 0.4f;

	/// <summary>The headings over a stack card's columns, in the order of <see cref="_weights" />.</summary>
	private static readonly string[] _columnHeaders = ["Level", "Status", "Highest Medal", "Attempts", "Time spent"];

	private static readonly Color32 _ath = Color.Zeepkist.Medal.Author;

	private static readonly string _spacedTitle = UiScreen.Spaced("AUTHOR TIME HUNTING");

	/// <summary>A stack card's text beside its picture: name over author, result, medal, tries, time.</summary>
	private static readonly float[] _weights = [0.38f, 0.2f, 0.22f, 0.07f, 0.13f];

	private readonly UiFadeIn _fade = new(0f);

	private readonly LobbySummary _lobby;

	private readonly MedalArt _medals;

	private readonly HudSounds _sounds;

	/// <summary>Whether the medal's chime and the clock's ticks have sounded, so each does once per summary.</summary>
	private bool _chimed;

	private NextLevelView _next;

	private IHuntRun _run;

	/// <summary>How far the stack of levels is scrolled down, in pixels.</summary>
	private float _scroll;

	private float _shownAt;

	/// <summary>Whether the stamp's thud has sounded, once per summary.</summary>
	private bool _stamped;

	private bool _ticked;

	private LevelSummaryView _view;

	public LevelSummaryOverlay(MedalArt medals, HudSounds sounds)
	{
		_medals = medals;
		_sounds = sounds;
		_lobby = new LobbySummary(medals, sounds);
	}

	public bool Visible => _view != null;

	/// <summary>How tall a card is: its picture, then its lines.</summary>
	public static float CardHeight(ImGui gui, float text, float width)
	{
		return width / _pictureAspect + _cardLines * text * _cardLine * _cardText + Padding(gui) * 2f;
	}

	/// <summary>
	///     The card of the level just played: its picture, how it went, and the stamp with how it ended, pressed
	///     <paramref name="press" /> of the way down. Also for a level looked back on, its stamp already down.
	/// </summary>
	public void DrawCard(ImGui gui, ImRect card, LevelSummaryView view, float text, float press)
	{
		InCard(
			gui,
			card,
			() =>
			{
				DrawBackdrop(gui, card, view.Uid);
				DrawSummary(gui, card, view, text);
			}
		);
		DrawStamp(gui, card, view, text, press);
	}

	public void Hide()
	{
		_view = null;
		_run = null;
		_next = null;
	}

	public void OnZeepGUI(ImGui gui)
	{
		UiTheme.Read(gui);

		LevelSummaryView view = _view;

		if (view == null || GameStateObserver.IsGamePaused || ModSettingsWindow.IsOpen(gui))
		{
			return;
		}

		if (UiEscape.Pressed(gui))
		{
			Hide();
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

	/// <summary>Another level is up next than the one shown: it is asked for again.</summary>
	public void RefreshNext()
	{
		_next = null;
	}

	public void Show(IHuntRun run)
	{
		_run = run;
		_view = run.Summary();
		_next = null;
		_shownAt = Time.unscaledTime;
		_scroll = 0f;
		_lobby.Restart();
		_fade.Restart();
		_chimed = false;
		_stamped = false;
		_ticked = false;
	}

	/// <summary>
	///     An accent line under the picture, and under that the column for the card's lines, its title already in
	///     it.
	/// </summary>
	private static UiColumn Card(ImGui gui, ImRect card, string title, Color32 accent, float text)
	{
		float padding = Padding(gui);
		float line = text * _cardLine * _cardText;
		ImRect picture = Picture(card);

		gui.Canvas.Rect(new ImRect(card.X, picture.Y - padding * 0.4f, card.W, padding * 0.4f), accent);

		UiColumn column = new(
			new ImRect(card.X + padding, card.Y + padding, card.W - padding * 2f, picture.Y - card.Y - padding * 2f),
			line
		);

		UiText.Draw(gui, title, accent, column.Row(1f), text * 0.8f, 0f);
		column.Space(0.2f);

		return column;
	}

	/// <summary>How wide each of the two cards is in a row of <paramref name="width" />, the arrow between them.</summary>
	private static float CardWidth(float width)
	{
		return width * (1f - _arrowWidth) * 0.5f;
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

	/// <summary>"-5:00" or "+3:00"; null when the level did nothing to the clock.</summary>
	private static string ChangeText(double change)
	{
		if (change == 0d)
		{
			return null;
		}

		return (change < 0d ? "-" : "+") + Clock(Math.Abs(change));
	}

	private static string Clock(double milliseconds)
	{
		return TimeFormatter.FormatDuration((int)Math.Max(0d, milliseconds));
	}

	/// <summary>"+1" or "-1"; null when the count stayed.</summary>
	private static string CountChange(int change)
	{
		if (change == 0)
		{
			return null;
		}

		return (change < 0 ? "-" : "+") + Digits(Math.Abs(change));
	}

	private static string Digits(int count)
	{
		return count.ToString(CultureInfo.InvariantCulture);
	}

	private static void DrawArrow(ImGui gui, ImRect rect)
	{
		float size = Mathf.Min(rect.W, rect.H) * 0.6f;
		ImRect icon = new(rect.X + (rect.W - size) * 0.5f, rect.Y + (rect.H - size) * 0.5f, size, size);

		UiIcons.Draw(gui, icon, UiIcon.Play, _ath);
	}

	/// <summary>The card's solid panel, and the level's whole picture across its top. Just the panel without one.</summary>
	private static void DrawBackdrop(ImGui gui, ImRect card, string levelUid)
	{
		gui.Canvas.Rect(card, Color.Style.Surface.Panel, card.H * _cardRadius);
		UiThumbnail.DrawCover(gui, Picture(card), LevelThumbnails.Get(levelUid), 0f);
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

		UiSegments.Draw(
			gui,
			new ImRect(x, face.Y + (face.H - height) * 0.5f, width, height),
			text,
			Faded(colour, 1f - eased),
			Faded(Color.Style.Surface.Segment, 1f - eased)
		);
	}

	/// <summary>A heading over each column of the stack cards, where the cards put that column.</summary>
	private static void DrawColumnHeaders(ImGui gui, ImRect row, float text)
	{
		float picture = text * _lineHeight * _tileRows * _pictureAspect;
		float gap = gui.Style.Layout.Spacing * 1.5f;
		ImRect info = new(row.X + picture + gap, row.Y, row.W - picture - gap * 2f, row.H);

		for (int i = 0; i < _columnHeaders.Length; i++)
		{
			Cell(
				gui,
				UiWidgets.Cell(info, _weights, i),
				_columnHeaders[i],
				Color.Style.Text.Muted,
				text * 0.75f,
				i >= 3 ? 1f : 0f
			);
		}
	}

	private static void DrawDelta(ImGui gui, ImRect row, LevelSummaryView view, float size)
	{
		if (view.TargetDelta == null)
		{
			return;
		}

		Stat(gui, row, view.TargetDeltaLabel, view.TargetDelta, view.TargetDeltaColour, size);
	}

	/// <summary>The hunt's rule code, small under its name when the player saved it under one.</summary>
	private static void DrawGamemode(ImGui gui, UiColumn body, LevelSummaryView view, float text)
	{
		if (string.IsNullOrEmpty(view.RuleCode))
		{
			return;
		}

		if (view.SavedName == null)
		{
			UiText.Centre(gui, view.RuleCode, Color.Style.Text.Default, body.Row(0.8f), text);
			return;
		}

		UiText.Centre(gui, view.SavedName, Color.Style.Text.Default, body.Row(0.8f), text);
		UiText.Centre(gui, view.RuleCode, Color.Style.Text.Muted, body.Row(0.7f), text * 0.8f);
	}

	private static void DrawScrollHint(ImGui gui, ImRect screen, bool scrolls)
	{
		if (!scrolls)
		{
			return;
		}

		ButtonHints.DrawScroll(gui, screen);
	}

	private static void DrawSummary(ImGui gui, ImRect card, LevelSummaryView view, float text)
	{
		UiColumn side = Card(gui, card, _summaryTitle, view.StatusColour, text);
		float size = text * _cardText;

		Left(gui, view.Name, Color.Style.Text.LevelName, side.Row(_nameSize), size * _nameSize);
		Left(gui, view.ByAuthor, Color.Style.Text.AuthorName, side.Row(0.9f), size * 0.9f);
		side.Space(0.5f);

		Stat(gui, side.Row(_valueRows), view.TargetName, view.TargetTime, MedalColours.Of(view.Goal), size);
		Stat(gui, side.Row(_valueRows), "Your Time", view.Best ?? "never finished", Color.Style.Text.Yours, size);
		DrawDelta(gui, side.Row(_valueRows), view, size);
		side.Space(0.3f);
		Left(gui, Effort(view), Color.Style.Text.Muted, side.Row(1f), size * _labelSize);
	}

	/// <summary>The attempts, the crashes and the time spent in one line: "2 of 3 attempts - 2 crashes - 3m 57s".</summary>
	private static string Effort(LevelSummaryView view)
	{
		string attempts = view.Attempts + (view.Attempts is "1" or "1 of 1" ? " attempt" : " attempts");
		string crashes = view.Crashes == "1" ? "1 crash" : $"{view.Crashes} crashes";

		return $"{attempts}  -  {crashes}  -  {view.TimeHere}";
	}

	private static Color32 Faded(Color32 colour, float opacity)
	{
		return new Color32(colour.r, colour.g, colour.b, (byte)(colour.a * opacity));
	}

	/// <summary>
	///     The icon and its number as one group in the middle of its column, so the counts sit under the
	///     middle of the screen instead of each hanging off the left of its third.
	/// </summary>
	private static ImRect Group(ImGui gui, ImRect rect, int before, int count, string ending)
	{
		float number = UiSegments.Width(Digits(Mathf.Max(before, count)) + ending, rect.H * _countHeight);
		float width = Mathf.Min(rect.W, IconSize(rect) + gui.Style.Layout.InnerSpacing + number + 2f);

		return new ImRect(rect.X + (rect.W - width) * 0.5f, rect.Y, width, rect.H);
	}

	private static float IconSize(ImRect rect)
	{
		return Mathf.Min(rect.H, rect.W * 0.5f);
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

	private static void Left(ImGui gui, string value, Color32 colour, ImRect row, float size)
	{
		if (string.IsNullOrEmpty(value))
		{
			return;
		}

		gui.Canvas.Text(value.AsSpan(), colour, row, UiText.Fit(gui, value, size, row.W), 0f);
	}

	private static float Padding(ImGui gui)
	{
		return gui.Style.Layout.Spacing * 2f;
	}

	/// <summary>Where the picture sits on a card: across its top, as wide as the card and in its own shape.</summary>
	private static ImRect Picture(ImRect card)
	{
		float height = card.W / _pictureAspect;

		return new ImRect(card.X, card.Top - height, card.W, height);
	}

	private static Color32 StampColour(LevelSummaryView view)
	{
		return view.Status switch
		{
			LevelStatus.Target => MedalColours.Filled(view.Goal),
			LevelStatus.Second => Color32.Lerp(MedalColours.Of(view.SkipMedal), Color.black, _stampDarken),
			LevelStatus.Free => Color32.Lerp(Color.Style.Skip.Free, Color.black, _stampDarken),
			LevelStatus.Failed => Color32.Lerp(Color.Style.Skip.Penalty, Color.black, _stampDarken),
			_ => Color.Style.Action.Broken,
		};
	}

	private static UiIcon StampIcon(LevelStatus status)
	{
		return status switch
		{
			LevelStatus.Free => UiIcon.Skip,
			LevelStatus.Failed => UiIcon.Skull,
			_ => UiIcon.Warning,
		};
	}

	/// <summary>A small gray label on the left, its value bigger on the right.</summary>
	private static void Stat(ImGui gui, ImRect row, string label, string value, Color32 colour, float size)
	{
		gui.Canvas.Text(label.AsSpan(), Color.Style.Text.Muted, row, size * _labelSize, 0f);
		gui.Canvas.Text(value.AsSpan(), colour, row, size * _valueSize, 1f);
	}

	private static Color32 Tint(int count, Color32 colour)
	{
		return count == 0 ? Color.Style.Text.Muted : colour;
	}

	private static string Total(double milliseconds)
	{
		TimeSpan time = TimeSpan.FromMilliseconds(milliseconds);

		return time.ToString(time.TotalHours >= 1d ? @"h\:mm\:ss" : @"mm\:ss", CultureInfo.InvariantCulture);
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

	private void Draw(ImGui gui, LevelSummaryView view)
	{
		gui.Canvas.PushOrder(UiScreen.Order);
		_fade.Begin(gui);

		try
		{
			Paint(gui, view);
		}
		finally
		{
			_fade.End(gui);
			gui.Canvas.PopOrder();
		}
	}

	/// <summary>The level just played, an arrow, and the level up next.</summary>
	private void DrawCards(ImGui gui, ImRect row, LevelSummaryView view, float text)
	{
		float arrow = row.W * _arrowWidth;
		float card = CardWidth(row.W);

		ImRect summary = new(row.X, row.Y, card, row.H);
		ImRect between = new(row.X + card, row.Y, arrow, row.H);
		ImRect next = new(row.X + card + arrow, row.Y, card, row.H);

		DrawCard(gui, summary, view, text, UiMotion.Ease(Progress(_stampAt, _stampSeconds)));

		DrawArrow(gui, between);
		InCard(
			gui,
			next,
			() =>
			{
				DrawBackdrop(gui, next, _next?.LevelUid);
				DrawNext(gui, next, text);
				DrawRecapIcon(gui, next);
			}
		);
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
		Color32 colour = view.TimeChangeMs < 0d ? Color.Style.Skip.Penalty : Color.Style.Status.Positive;

		string clock = Clock(view.TimeLeftMs - view.TimeChangeMs * (1d - eased));
		float height = row.H * _clockHeight;
		float width = UiSegments.Width(clock, height);
		ImRect face = new(row.X + (row.W - width) * 0.5f, row.Y + (row.H - height) * 0.5f, width, height);

		UiSegments.Draw(gui, face, clock, Color32.Lerp(Color.Style.Text.Default, colour, glow), Color.Style.Surface.Segment);
		DrawChange(gui, face, ChangeText(view.TimeChangeMs), colour, eased);
	}

	/// <summary>
	///     A count as digital digits, counted in the way the clock is: a "+1" or "-1" beside it slides into it, and the
	///     digits light up white for just that moment. <paramref name="ending" /> stands behind the count: "/3".
	/// </summary>
	private void DrawCount(ImGui gui, ImRect rect, int before, int count, string ending, Color32 colour)
	{
		float counted = Progress(_medalAt, _medalSeconds);
		float eased = UiMotion.Ease(counted);
		float glow = count == before ? 0f : Mathf.Sin(counted * Mathf.PI);
		string digits = Digits(Mathf.RoundToInt(Mathf.Lerp(before, count, eased))) + ending;
		string change = CountChange(count - before);

		float height = rect.H * _countHeight;
		ImRect face = new(rect.X, rect.Y + (rect.H - height) * 0.5f, UiSegments.Width(digits, height), height);

		UiSegments.Draw(
			gui,
			face,
			digits,
			Color32.Lerp(Tint(count, colour), Color.Style.Surface.White, glow),
			Color.Style.Surface.Segment
		);
		DrawChange(gui, face, change, colour, eased);
	}

	/// <summary>The free skips left of all the hunt started with, behind a hairline: a stock, not something achieved.</summary>
	private void DrawFreeSkips(ImGui gui, ImRect rect, LevelSummaryView view)
	{
		int left = view.FreeSkips.Value;
		string all = $"/{Digits(view.AllFreeSkips)}";
		Color32 colour = Color.Style.Skip.Free;
		ImRect icon = Group(gui, rect, view.FreeSkipsBefore, left, all)
			.TakeLeft(IconSize(rect), gui.Style.Layout.InnerSpacing, out ImRect number);

		RunBarBand.Divider(gui, new ImRect(rect.X, rect.Y + rect.H * 0.15f, 1f, rect.H * 0.7f));
		UiWidgets.Medal(gui, icon, _medals.FreeSkips(left), Tint(left, colour));
		DrawCount(gui, number, view.FreeSkipsBefore, left, all, colour);
	}

	/// <summary>The level just played, dropping onto the stack from a little above its place as the screen fades in.</summary>
	private void DrawLatest(ImGui gui, ImRect row, LevelRow level, float text)
	{
		float drop = UiMotion.Ease(Progress(0f, _dropSeconds));
		ImRect dropped = new(row.X, row.Y + row.H * _dropHeight * (1f - drop), row.W, row.H);

		DrawTile(gui, dropped, level, text);
	}

	/// <summary>The medal the level earned, its picture before its name in its color. None without one.</summary>
	private void DrawMedal(ImGui gui, ImRect rect, LevelRow level, float size)
	{
		if (level.Medal == null)
		{
			Cell(gui, rect, "None", Color.Style.Text.Muted, size, 0f);
			return;
		}

		HuntMedal earned = level.Medal.Value;
		float side = Mathf.Min(rect.H * 0.5f, rect.W);
		ImRect icon = new(rect.X, rect.Y + (rect.H - side) * 0.5f, side, side);
		float gap = side * 0.3f;
		ImRect name = new(icon.Right + gap, rect.Y, rect.W - side - gap, rect.H);

		UiWidgets.Medal(gui, icon, _medals.Of(earned), MedalColours.Of(earned));
		Cell(gui, name, RunSettings.NameOf(earned), MedalColours.Of(earned), size, 0f);
	}

	private void DrawMedalCount(ImGui gui, ImRect rect, Texture2D medal, int before, int count, Color32 colour)
	{
		ImRect icon = Group(gui, rect, before, count, "")
			.TakeLeft(IconSize(rect), gui.Style.Layout.InnerSpacing, out ImRect number);

		UiWidgets.Medal(gui, icon, medal, Tint(count, colour));
		DrawCount(gui, number, before, count, "", colour);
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

		if (_next.IsRecap)
		{
			Left(gui, _recap, Color.Style.Text.Strong, side.Row(_nameSize), size * _nameSize);
			Left(gui, _huntIsOver, Color.Style.Text.Muted, side.Row(0.9f), size * 0.9f);
			return;
		}

		Left(gui, _next.Name, Color.Style.Text.LevelName, side.Row(_nameSize), size * _nameSize);
		Left(gui, "by " + _next.Author, Color.Style.Text.AuthorName, side.Row(0.9f), size * 0.9f);
		side.Space(0.5f);

		Stat(gui, side.Row(_valueRows), RunSettings.NameOf(_next.Goal), _next.TargetTime, MedalColours.Of(_next.Goal), size);
		DrawNextSkip(gui, side, size);
		side.Space(1f);
		Left(gui, _prepare, Color.Style.Status.Positive, side.Row(_statusSize), size * _statusSize);
	}

	/// <summary>The next level's free skip medal, if the hunt has one.</summary>
	private void DrawNextSkip(ImGui gui, UiColumn side, float size)
	{
		if (!_next.HasSkipMedal)
		{
			return;
		}

		Stat(
			gui,
			side.Row(_valueRows),
			RunSettings.NameOf(_next.SkipMedal),
			_next.SkipTime,
			MedalColours.Of(_next.SkipMedal),
			size
		);
	}

	/// <summary>The levels before the one just played, skipping those scrolled out of <paramref name="area" />.</summary>
	private void DrawOlder(ImGui gui, UiColumn list, ImRect area, IReadOnlyList<LevelRow> levels, float text)
	{
		foreach (LevelRow level in levels.Skip(1))
		{
			ImRect row = list.Row(_tileRows);

			list.Space(_tileGap);

			if (row.Y > area.Top || row.Top < area.Y)
			{
				continue;
			}

			DrawTile(gui, row, level, text);
		}
	}

	private void DrawPenaltyCount(ImGui gui, ImRect rect, LevelSummaryView view)
	{
		ImRect icon = Group(gui, rect, view.PenaltiesBefore, view.Penalties, "")
			.TakeLeft(IconSize(rect), gui.Style.Layout.InnerSpacing, out ImRect number);
		Color32 colour = Color.Style.Skip.Penalty;

		UiIcons.Draw(gui, icon, UiIcon.Skull, Tint(view.Penalties, colour));
		DrawCount(gui, number, view.PenaltiesBefore, view.Penalties, "", colour);
	}

	/// <summary>The recap has no picture, so a trophy stands in its place.</summary>
	private void DrawRecapIcon(ImGui gui, ImRect card)
	{
		if (_next?.IsRecap != true)
		{
			return;
		}

		ImRect picture = Picture(card);
		float size = picture.H * _recapIcon;

		UiIcons.Draw(
			gui,
			new ImRect(picture.Center.x - size * 0.5f, picture.Center.y - size * 0.5f, size, size),
			UiIcon.Trophy,
			Color.Zeepkist.Medal.Gold
		);
	}

	/// <summary>The run so far: a stack of all its levels, the one just played laid on top.</summary>
	private void DrawRun(ImGui gui, UiColumn body, LevelSummaryView view, float text)
	{
		UiText.Draw(gui, _runTitle, Color.Style.Text.Muted, body.Row(0.8f), text * 0.8f, 0f);
		DrawColumnHeaders(gui, body.Row(0.8f), text);
		DrawStack(gui, body, view.Levels, text);
	}

	/// <summary>
	///     The run so far, big and centered: the medals, and the time left under them, all digital. First this
	///     level's medal is counted in, then its change to the clock.
	/// </summary>
	private void DrawScore(ImGui gui, UiColumn body, LevelSummaryView view)
	{
		UiScreen.Rule(gui, body.Row(0.6f), _ath);

		ImRect row = body.Row(_medalRows);
		ImRect medals = new(row.X + row.W * (1f - _medalsWidth) * 0.5f, row.Y, row.W * _medalsWidth, row.H);
		int columns = 2 + (view.HasSkipMedal ? 1 : 0) + (view.FreeSkips != null ? 1 : 0);

		DrawMedalCount(
			gui,
			UiWidgets.Column(gui, medals, 0, columns),
			_medals.Of(view.Goal),
			view.AuthorMedalsBefore,
			view.AuthorMedals,
			MedalColours.Of(view.Goal)
		);
		DrawPenaltyCount(gui, UiWidgets.Column(gui, medals, view.HasSkipMedal ? 2 : 1, columns), view);

		DrawTime(gui, body.Row(_scoreSize), view);

		if (view.FreeSkips != null)
		{
			DrawFreeSkips(gui, UiWidgets.Column(gui, medals, columns - 1, columns), view);
		}

		if (!view.HasSkipMedal)
		{
			return;
		}

		DrawMedalCount(
			gui,
			UiWidgets.Column(gui, medals, 1, columns),
			_medals.Of(view.SkipMedal),
			view.GoldMedalsBefore,
			view.GoldMedals,
			MedalColours.Of(view.SkipMedal)
		);
	}

	/// <summary>
	///     The level just played on top, set apart, then every one before it, in the rest of the column above the
	///     button hints. The wheel and the right stick scroll the list, and a hint says so while it holds more than it
	///     shows; what leaves the column is cut off.
	/// </summary>
	private void DrawStack(ImGui gui, UiColumn column, IReadOnlyList<LevelRow> levels, float text)
	{
		if (levels.Count == 0)
		{
			return;
		}

		ImRect screen = UiScreen.Full(gui);
		ImRect rest = column.Rest();
		float floor = Mathf.Max(rest.Y, screen.Y + ButtonHints.Height(gui));
		ImRect area = new(rest.X, floor, rest.W, Mathf.Max(0f, rest.Top - floor));
		float height = text * _lineHeight * (_tileRows + _stackGap + (levels.Count - 1) * (_tileRows + _tileGap));

		_scroll = Mathf.Clamp(_scroll + UiScroll.Pull(gui), 0f, Mathf.Max(0f, height - area.H));
		DrawScrollHint(gui, screen, height > area.H);

		UiColumn list = new(new ImRect(area.X, area.Top + _scroll - height, area.W, height), text * _lineHeight);

		gui.Canvas.PushClipRect(area);

		try
		{
			DrawLatest(gui, list.Row(_tileRows), levels[0], text);
			list.Space(_stackGap);
			DrawOlder(gui, list, area, levels, text);
		}
		finally
		{
			gui.Canvas.PopClipRect();
		}
	}

	/// <summary>
	///     A stamp on the lower part of the level's picture with how it ended. It lands once the screen has faded in,
	///     shrinking into place like one pressed onto paper. A broken level's picture is dimmed under it, its time came
	///     back, and over the stamp stands why it was written off.
	/// </summary>
	private void DrawStamp(ImGui gui, ImRect card, LevelSummaryView view, float text, float press)
	{
		if (view.Verdict == null)
		{
			return;
		}

		if (view.Status == LevelStatus.Broken)
		{
			gui.Canvas.Rect(Picture(card), Color.Style.Surface.Shade, card.H * _cardRadius);
		}

		if (press <= 0f)
		{
			return;
		}

		float size = text * _stampSize * Mathf.Lerp(_stampGrow, 1f, press);
		float height = size * 1.8f;
		float icon = height * 0.6f;
		float width = icon + UiText.Width(gui, view.Verdict, size) + height;
		ImRect picture = Picture(card);
		Vector2 centre = new(picture.Center.x, picture.Y + picture.H * 0.25f);
		ImRect pill = new(centre.x - width * 0.5f, centre.y - height * 0.5f, width, height);

		gui.Canvas.Rect(pill, Faded(StampColour(view), press), height * 0.5f);
		DrawStampIcon(gui, new ImRect(pill.X + height * 0.4f, pill.Y + (height - icon) * 0.5f, icon, icon), view, press);
		UiText.Draw(
			gui,
			view.Verdict,
			Faded(Color.Style.Surface.White, press),
			new ImRect(pill.X + height * 0.4f + icon, pill.Y, width - height * 0.4f - icon, height),
			size,
			0.5f
		);

		if (view.Status != LevelStatus.Broken)
		{
			return;
		}

		UiText.Centre(
			gui,
			_refunded,
			Faded(Color.Style.Text.Strong, press),
			new ImRect(pill.X - width, pill.Y - height, width * 3f, height),
			text * _stampNote
		);

		if (view.BrokenReason == null)
		{
			return;
		}

		ImRect above = new(picture.X, pill.Top, picture.W, height);

		UiText.Centre(
			gui,
			view.BrokenReason,
			Faded(Color.Style.Text.Strong, press),
			above,
			UiText.Fit(gui, view.BrokenReason, text * _stampNote, above.W * 0.95f)
		);
	}

	/// <summary>The medal a level was won or skipped with, else a symbol for how it ended.</summary>
	private void DrawStampIcon(ImGui gui, ImRect rect, LevelSummaryView view, float press)
	{
		switch (view.Status)
		{
			case LevelStatus.Target:
				UiWidgets.Medal(gui, rect, _medals.Of(view.Goal), Faded(Color.Style.Surface.White, press));
				return;
			case LevelStatus.Second:
				UiWidgets.Medal(gui, rect, _medals.Of(view.SkipMedal), Faded(Color.Style.Surface.White, press));
				return;
		}

		UiIcons.Draw(gui, rect, StampIcon(view.Status), Faded(Color.Style.Surface.White, press));
	}

	/// <summary>
	///     One level of the run as a small card: its picture, its name and author, how it went, the medal it
	///     earned, the attempts and the time.
	/// </summary>
	private void DrawTile(ImGui gui, ImRect tile, LevelRow level, float text)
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
		Cell(
			gui,
			new ImRect(names.X, names.Y, names.W, half),
			"by " + level.Author,
			Color.Style.Text.AuthorName,
			size * 0.85f,
			0f
		);
		Cell(gui, UiWidgets.Cell(info, _weights, 1), level.Status, level.StatusColour, size, 0f);
		DrawMedal(gui, UiWidgets.Cell(info, _weights, 2), level, size);
		Cell(gui, UiWidgets.Cell(info, _weights, 3), level.Attempts, Color.Style.Text.Default, size, 1f);
		Cell(gui, UiWidgets.Cell(info, _weights, 4), level.Duration, Color.Style.Text.Muted, size, 1f);
	}

	/// <summary>The clock with this level's change, between what penalty skips cost the hunt and what time gains gave it.</summary>
	private void DrawTime(ImGui gui, ImRect row, LevelSummaryView view)
	{
		DrawClock(gui, row, view);
		DrawTimeLost(gui, row, view);
		DrawTimeGained(gui, row, view);
	}

	/// <summary>What time gains put back on the clock so far, right of it. Only in a hunt with a time gain.</summary>
	private void DrawTimeGained(ImGui gui, ImRect row, LevelSummaryView view)
	{
		if (view.TimeGainedMs == null)
		{
			return;
		}

		float width = row.W * _timeTileWidth;
		ImRect tile = new(row.Right - width, row.Center.y - row.H * _timeTileHeight * 0.5f, width, row.H * _timeTileHeight);
		Color32 colour = Color.Style.Status.Positive;

		DrawTimeTile(
			gui,
			tile,
			"Time gained",
			"+",
			view.TimeGainedMs.Value,
			view.GainedHereMs,
			colour,
			square => UiIcons.Draw(gui, square, UiIcon.Hourglass, colour)
		);
	}

	/// <summary>What penalty skips cost the hunt so far, left of the clock. Only where a skip can cost time.</summary>
	private void DrawTimeLost(ImGui gui, ImRect row, LevelSummaryView view)
	{
		if (view.TimeLostMs == null)
		{
			return;
		}

		ImRect tile = new(row.X, row.Center.y - row.H * _timeTileHeight * 0.5f, row.W * _timeTileWidth, row.H * _timeTileHeight);
		Color32 colour = Color.Style.Status.Bad;

		DrawTimeTile(
			gui,
			tile,
			"Time lost",
			"-",
			view.TimeLostMs.Value,
			view.LostHereMs,
			colour,
			square => UiWidgets.Medal(gui, square, _medals.Skull, colour)
		);
	}

	/// <summary>A total that counts this level's share in along with the clock, hopping while it does.</summary>
	private void DrawTimeTile(
		ImGui gui,
		ImRect tile,
		string label,
		string sign,
		double total,
		double here,
		Color32 colour,
		Action<ImRect> symbol
	)
	{
		float counted = Progress(_changeAt, _changeSeconds);
		double shown = total - here * (1d - UiMotion.Ease(counted));
		float hop = here == 0d ? 0f : Mathf.Sin(counted * Mathf.PI);

		UiTile.Draw(gui, tile, label, sign + Total(shown), colour, symbol, hop);
	}

	private void Paint(ImGui gui, LevelSummaryView view)
	{
		ImRect screen = UiScreen.Full(gui);
		float text = gui.Style.Layout.TextSize;

		_next ??= _run.Next();

		gui.Canvas.Rect(screen, Color.Style.Surface.Shade);

		if (view.Lobby != null)
		{
			_lobby.Draw(
				gui,
				view,
				_next,
				Time.unscaledTime - _shownAt,
				(picture, size) => DrawStamp(gui, picture, view, size, UiMotion.Ease(Progress(_stampAt, _stampSeconds))),
				row => DrawTime(gui, row, view)
			);
			Stamp(view);
			Tick(view);
			return;
		}

		UiColumn body = new(UiScreen.Column(screen), text * _lineHeight);

		body.Space(_topSpace);
		UiText.Centre(gui, _spacedTitle, Color.Zeepkist.Medal.AuthorText, body.Row(_titleSize), text * _titleSize);
		body.Space(_titleGap);

		float cardText = text * _cardTextScale;
		float width = body.Width * _cardScale;
		ImRect row = body.Row(CardHeight(gui, cardText, CardWidth(width)) / (text * _lineHeight));
		ImRect cards = new(row.Center.x - width * 0.5f, row.Y, width, row.H);

		DrawCards(gui, cards, view, cardText);
		Stamp(view);
		Chime(view);
		Tick(view);
		body.Space(0.3f);
		DrawGamemode(gui, body, view, text);
		DrawScore(gui, body, view);
		body.Space(0.3f);
		DrawRun(gui, body, view, text);
	}

	/// <summary>How far a step that starts <paramref name="at" /> seconds into the summary is, from 0 to 1.</summary>
	private float Progress(float at, float seconds)
	{
		return Mathf.Clamp01((Time.unscaledTime - _shownAt - at) / seconds);
	}

	/// <summary>The thud, once, as the stamp lands.</summary>
	private void Stamp(LevelSummaryView view)
	{
		if (_stamped || view.Verdict == null || Progress(_stampAt, _stampSeconds) < 1f)
		{
			return;
		}

		_stamped = true;
		_sounds.Stamp();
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
}
