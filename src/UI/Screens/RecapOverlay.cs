using System;
using System.Collections.Generic;
using System.Linq;
using AuthorTimeHunting.States;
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
///     The recap that comes up over the race when a run is over, in the look of the level summary, with everything the
///     menu's recap holds: result, time, rules, highlights, records and every level, each card coming in after the one
///     before, scrolling when it runs past the screen. It stays, a respawn too, until Close. Share saves it as a picture,
///     without the levels and the buttons, and copies a Discord text.
/// </summary>
public class RecapOverlay : IZeepGUIDrawer
{
	private const string _windowTitle = "ATH Recap";

	private const ImWindowFlag _windowFlags = ImWindowFlag.NoResizing | ImWindowFlag.NoMoving |
	                                          ImWindowFlag.NoTitleBar | ImWindowFlag.NoCloseButton;

	private const float _lineHeight = 1.8f;

	/// <summary>The line inside a card, tighter than the page's.</summary>
	private const float _cardLine = 1.35f;

	private const float _cardText = 0.9f;

	private const float _topSpace = 1f;

	private const float _titleSize = 1.6f;

	/// <summary>The card lines the RESULT card needs: name, headline, a gap and the counts.</summary>
	private const float _resultLines = 5.4f;

	/// <summary>The card lines the mode and the code take above the rules.</summary>
	private const float _modeLines = 2.3f;

	/// <summary>The card lines a card's title and the gap under it take.</summary>
	private const float _titleLines = 1.2f;

	/// <summary>How much of a line's width its value may take, the rest left for the label.</summary>
	private const float _valueShare = 0.6f;

	private const float _cardRadius = 0.04f;

	/// <summary>How long the medal counts take to count up, once the result card is in.</summary>
	private const float _countSeconds = 1f;

	/// <summary>When the first highlight turns over, and the time between two of them.</summary>
	private const float _awardsAt = 1.4f;

	private const float _awardStep = 0.45f;

	private const float _buttonWidth = 0.22f;

	private const string _kicker = "RUN RECAP";

	/// <summary>The page lines the title and the kicker take.</summary>
	private const float _headerLines = _titleSize + 1.2f;

	private static readonly string _spacedTitle = UiScreen.Spaced("AUTHOR TIME HUNTING");

	private static readonly float[] _levelWeights = [0.06f, 0.34f, 0.2f, 0.18f, 0.08f, 0.14f];

	private static readonly string[] _levelHeader = ["#", "LEVEL", "BY", "RESULT", "TRIES", "TIME"];

	private readonly UiFadeIn _awardsFade = new(0.9f);

	private readonly UiFadeIn _levelsFade = new(1.5f);

	private readonly MedalArt _medals;

	private readonly UiFadeIn _recordsFade = new(1.2f);

	private readonly UiFadeIn _resultFade = new(0f);

	private readonly UiFadeIn _rulesFade = new(0.6f);

	private readonly HudSounds _sounds;

	private readonly UiFadeIn _timeFade = new(0.3f);

	/// <summary>How many highlights have had their cling.</summary>
	private int _announced;

	private bool _mouseOverWindow;

	private RunReportView _report;

	private IHuntRun _run;

	/// <summary>Where the share card was drawn last, in screen pixels from the bottom left.</summary>
	private RectInt _shareCard;

	/// <summary>Whether the share card is drawn instead of the recap, for the frames until its picture is taken.</summary>
	private bool _sharing;

	/// <summary>When the recap was put up, which everything that counts up or turns over starts from.</summary>
	private float _shownAt;

	public RecapOverlay(MedalArt medals, HudSounds sounds)
	{
		_medals = medals;
		_sounds = sounds;
	}

	public bool Visible => _report != null;

	public void OnZeepGUI(ImGui gui)
	{
		UiTheme.Read(gui);

		if (_report == null)
		{
			return;
		}

		try
		{
			Draw(gui);
		}
		catch (Exception e)
		{
			Logger.LogError($"RecapOverlay: Draw failed, closing it: {e.Message}\n{e.StackTrace}");
			Hide();
		}
	}

	/// <summary>Without <paramref name="animate" />, everything is already counted up and turned over, without a sound.</summary>
	public void Show(IHuntRun run, RunReportView report, bool animate)
	{
		_run = run;
		_report = report;
		_shownAt = animate ? Time.unscaledTime : float.NegativeInfinity;
		_announced = animate ? 0 : report.Awards.Count;
	}

	public void Hide()
	{
		_report = null;
		_run = null;
		_sharing = false;
	}

	/// <summary>A window over the whole screen, its own back see-through, so the buttons can be clicked.</summary>
	private void Draw(ImGui gui)
	{
		ImRect screen = UiScreen.Full(gui);
		bool open = true;

		ImStyleWindow style = UiWindow.Translucent(gui, 0f);
		bool began = gui.BeginWindow(_windowTitle, ref open, ref _mouseOverWindow, screen, _windowFlags);

		gui.Style.Window = style;

		if (!began)
		{
			return;
		}

		try
		{
			Paint(gui, screen, _report);
		}
		finally
		{
			gui.EndWindow();
		}
	}

	/// <summary>The title on top and the buttons at the bottom stay put; the cards between them scroll.</summary>
	private void Paint(ImGui gui, ImRect screen, RunReportView report)
	{
		float text = gui.Style.Layout.TextSize;
		float line = text * _lineHeight;

		gui.Canvas.Rect(screen, Color.Style.Surface.Shade);

		if (_sharing)
		{
			PaintShare(gui, screen, report, text);
			return;
		}

		UiColumn body = new(UiScreen.Column(screen), line);

		body.Space(_topSpace);
		DrawHeader(gui, body, text);

		ImRect rest = body.Rest();
		ImRect buttons = new(rest.X, rest.Y, rest.W, line * 1.1f);
		ImRect cards = new(rest.X, buttons.Top + line * 0.5f, rest.W, rest.Top - buttons.Top - line * 0.5f);

		DrawScrollable(gui, cards, report, text);
		DrawButtons(gui, buttons);
	}

	/// <summary>The share card in the middle of the screen: the title, then the result to the records, no levels.</summary>
	private void PaintShare(ImGui gui, ImRect screen, RunReportView report, float text)
	{
		float gap = gui.Style.Layout.Spacing * 4f;
		float upper = CardHeight(gui, UpperLines(report), text);
		float middle = CardHeight(gui, MiddleLines(report), text);
		float height = text * _lineHeight * _headerLines + upper + gap + middle + gap * 2f;
		ImRect column = UiScreen.Column(screen);

		ImRect card = new(column.X - gap, screen.Center.y - height * 0.5f, column.W + gap * 2f, height);

		gui.Canvas.Rect(card, Color.Style.Surface.Backdrop);
		_shareCard = Pixels(gui, card);

		UiColumn body = new(card.WithPadding(gap), text * _lineHeight);

		DrawHeader(gui, body, text);

		ImRect rest = body.Rest();

		DrawUpper(gui, new ImRect(rest.X, rest.Top - upper, rest.W, upper), report, text);
		DrawMiddle(gui, new ImRect(rest.X, rest.Y, rest.W, middle), report, text);
	}

	private static void DrawHeader(ImGui gui, UiColumn body, float text)
	{
		UiText.Centre(gui, _spacedTitle, Color.Zeepkist.Medal.AuthorText, body.Row(_titleSize), text * _titleSize);
		UiText.Centre(gui, _kicker, Color.Style.Text.Muted, body.Row(0.9f), text * 0.9f);
		body.Space(0.3f);
	}

	private void DrawScrollable(ImGui gui, ImRect area, RunReportView report, float text)
	{
		gui.Layout.Push(ImAxis.Vertical, area);
		gui.BeginScrollable();

		try
		{
			DrawCards(gui, area.W, report, text);
			UiScroll.Wheel(gui, area);
		}
		finally
		{
			gui.EndScrollable();
			gui.Layout.Pop();
		}
	}

	/// <summary>Three rows of cards, each as tall as its fullest card.</summary>
	private void DrawCards(ImGui gui, float width, RunReportView report, float text)
	{
		float gap = gui.Style.Layout.Spacing * 4f;
		float upper = CardHeight(gui, UpperLines(report), text);
		float middle = CardHeight(gui, MiddleLines(report), text);
		float lower = CardHeight(gui, report.Levels.Count + 1f, text);
		ImRect content = gui.AddLayoutRect(width, upper + middle + lower + gap * 2f);

		DrawUpper(gui, new ImRect(content.X, content.Top - upper, width, upper), report, text);
		DrawMiddle(gui, new ImRect(content.X, content.Top - upper - gap - middle, width, middle), report, text);
		DrawLower(gui, new ImRect(content.X, content.Y, width, lower), report, text);
	}

	/// <summary>The result, the time and the rules side by side, coming in left to right.</summary>
	private void DrawUpper(ImGui gui, ImRect row, RunReportView report, float text)
	{
		_resultFade.Begin(gui);
		DrawResult(gui, UiWidgets.Column(gui, row, 0, 3), report, text);
		_resultFade.End(gui);

		_timeFade.Begin(gui);
		DrawRows(gui, Card(gui, UiWidgets.Column(gui, row, 1, 3), "TIME & EFFORT", Color.Style.Text.Section, text),
			TimeRows(report), text);
		_timeFade.End(gui);

		_rulesFade.Begin(gui);
		DrawRules(gui, UiWidgets.Column(gui, row, 2, 3), report, text);
		_rulesFade.End(gui);
	}

	/// <summary>The highlights and the records side by side.</summary>
	private void DrawMiddle(ImGui gui, ImRect row, RunReportView report, float text)
	{
		_awardsFade.Begin(gui);
		DrawAwards(gui, Card(gui, UiWidgets.Column(gui, row, 0, 2), "HIGHLIGHTS", Color.Style.Text.Section, text),
			report, text);
		_awardsFade.End(gui);

		_recordsFade.Begin(gui);
		DrawRows(gui, Card(gui, UiWidgets.Column(gui, row, 1, 2), "RECORDS", Color.Style.Text.Section, text),
			RecordRows(report), text);
		_recordsFade.End(gui);
	}

	/// <summary>Every level of the run over the whole width, the way the menu's Levels tab lists them.</summary>
	private void DrawLower(ImGui gui, ImRect row, RunReportView report, float text)
	{
		_levelsFade.Begin(gui);
		DrawLevels(gui, Card(gui, row, "LEVELS", Color.Style.Text.Section, text), report, text);
		_levelsFade.End(gui);
	}

	/// <summary>Who drove, what it came to, and the three counts counting up.</summary>
	private void DrawResult(ImGui gui, ImRect rect, RunReportView report, float text)
	{
		UiColumn card = Card(gui, rect, "RESULT", Color.Zeepkist.Medal.AuthorText, text);
		float size = text * _cardText;

		Left(gui, report.PlayerName, Color.Style.Text.Strong, card.Row(1.4f), size * 1.4f);
		Left(gui, report.Headline, Color.Zeepkist.Medal.AuthorText, card.Row(1.2f), size * 1.2f);
		card.Space(0.6f);

		ImRect counts = card.Row(2.2f);

		UiWidgets.MedalCount(gui, UiWidgets.Column(gui, counts, 0, 3), _medals.Of(report.Goal),
			Counted(report.AuthorMedals), Color.Zeepkist.Medal.AuthorText);
		UiWidgets.MedalCount(gui, UiWidgets.Column(gui, counts, 1, 3), _medals.Of(report.SkipMedal),
			Counted(report.GoldMedals), Color.Zeepkist.Medal.Gold);
		UiWidgets.IconCount(gui, UiWidgets.Column(gui, counts, 2, 3), UiIcon.Skull, Counted(report.Penalties),
			Color.Style.Status.Penalty);
	}

	/// <summary>The mode in its color and its code, then the rules row by row.</summary>
	private static void DrawRules(ImGui gui, ImRect rect, RunReportView report, float text)
	{
		Color32 mode = report.IsPreset ? Color.Zeepkist.Medal.AuthorText : Color.Style.Text.Muted;
		UiColumn card = Card(gui, rect, "RULES", mode, text);
		float size = text * _cardText;

		Left(gui, report.Mode, mode, card.Row(1.2f), size * 1.2f);
		Left(gui, report.RuleCode, Color.Style.Text.Strong, card.Row(1f), size);
		card.Space(0.3f);
		DrawRows(gui, card, report.Rules, text);
	}

	/// <summary>The highlights turning over one by one, a cling for each the moment it does.</summary>
	private void DrawAwards(ImGui gui, UiColumn card, RunReportView report, float text)
	{
		float size = text * _cardText;
		int shown = Mathf.Clamp(Mathf.FloorToInt((Time.unscaledTime - _shownAt - _awardsAt) / _awardStep) + 1, 0,
			report.Awards.Count);

		foreach (RunAward award in report.Awards.Take(shown))
		{
			Stat(gui, card.Row(1f), award.Title, award.Value, award.Colour, size);
			Left(gui, award.Caption, Color.Style.Text.Muted, card.Row(1f), size * 0.85f);
			DrawDetail(gui, card, award.Detail, size);
		}

		Announce(shown);
	}

	private static void DrawDetail(ImGui gui, UiColumn card, string detail, float size)
	{
		if (string.IsNullOrEmpty(detail))
		{
			return;
		}

		Left(gui, detail, Color.Style.Text.LevelName, card.Row(1f), size * 0.85f);
	}

	/// <summary>The run's levels in the order they were driven, under a header line.</summary>
	private static void DrawLevels(ImGui gui, UiColumn card, RunReportView report, float text)
	{
		float size = text * _cardText;
		ImRect header = card.Row(1f);

		for (int column = 0; column < _levelHeader.Length; column++)
		{
			UiText.Draw(gui, _levelHeader[column], Color.Style.Text.Muted, UiWidgets.Cell(header, _levelWeights, column),
				size * 0.85f, LevelAlign(column));
		}

		foreach (LevelRow level in report.Levels)
		{
			DrawLevel(gui, card.Row(1f), level, size);
		}
	}

	private static void DrawLevel(ImGui gui, ImRect row, LevelRow level, float size)
	{
		UiText.Draw(gui, UiNumbers.Text(level.Index), Color.Style.Text.Muted, UiWidgets.Cell(row, _levelWeights, 0), size,
			0f);
		Left(gui, level.Name, Color.Style.Text.LevelName, UiWidgets.Cell(row, _levelWeights, 1), size);
		Left(gui, level.Author, Color.Style.Text.Muted, UiWidgets.Cell(row, _levelWeights, 2), size);
		Left(gui, level.Status, level.StatusColour, UiWidgets.Cell(row, _levelWeights, 3), size);
		UiText.Draw(gui, level.Attempts, Color.Style.Text.Default, UiWidgets.Cell(row, _levelWeights, 4), size, 1f);
		UiText.Draw(gui, level.Duration, Color.Style.Text.Default, UiWidgets.Cell(row, _levelWeights, 5), size, 1f);
	}

	private static float LevelAlign(int column)
	{
		return column >= 4 ? 1f : 0f;
	}

	private static void DrawRows(ImGui gui, UiColumn card, IEnumerable<ReportRow> rows, float text)
	{
		float size = text * _cardText;

		foreach (ReportRow row in rows)
		{
			Stat(gui, card.Row(1f), row.Label, row.Value, row.ValueColour, size);
		}
	}

	/// <summary>Full Report, Share and Close, side by side in the middle. Share is not ready yet, so it is greyed out.</summary>
	private void DrawButtons(ImGui gui, ImRect row)
	{
		float width = row.W * _buttonWidth;
		float gap = gui.Style.Layout.Spacing * 2f;
		ImRect share = new(row.Center.x - width * 0.5f, row.Y, width, row.H);
		ImRect report = new(share.X - gap - width, row.Y, width, row.H);
		ImRect close = new(share.X + width + gap, row.Y, width, row.H);

		if (UiWidgets.IconButton(gui, report, UiIcon.Info, "Full Report", Color.Style.Action.Resume))
		{
			_run?.ShowReport();
			return;
		}

		if (UiWidgets.IconButton(gui, share, UiIcon.People, "Share (coming soon)", Color.Style.Action.Skip, false))
		{
			Share();
			return;
		}

		if (!UiWidgets.IconButton(gui, close, UiIcon.Exit, "Close", Color.Style.Action.Restart))
		{
			return;
		}

		Hide();
	}

	/// <summary>Copies the Discord text, then draws the share card until its picture is saved.</summary>
	private void Share()
	{
		GUIUtility.systemCopyBuffer = ShareText.Of(_report);
		FrogNotification.Success("Discord text copied, saving the picture");

		_sharing = true;
		_shownAt = float.NegativeInfinity;
		_announced = _report.Awards.Count;
		Plugin.Instance.StartCoroutine(ShareCapture.Save(() => _shareCard, () => _sharing = false));
	}

	private static RectInt Pixels(ImGui gui, ImRect rect)
	{
		float scale = gui.Canvas.ScreenScale;

		return new RectInt(Mathf.RoundToInt(rect.X * scale), Mathf.RoundToInt(rect.Y * scale),
			Mathf.RoundToInt(rect.W * scale), Mathf.RoundToInt(rect.H * scale));
	}

	/// <summary>The chord for each highlight that turned over since the last frame.</summary>
	private void Announce(int shown)
	{
		if (shown <= _announced)
		{
			return;
		}

		_sounds.Award(_announced);
		_announced = shown;
	}

	/// <summary>The TIME and EFFORT rows of the report, one after the other.</summary>
	private static IEnumerable<ReportRow> TimeRows(RunReportView report)
	{
		return report.Sections.Where(section => section.Title is "TIME" or "EFFORT").SelectMany(section => section.Rows);
	}

	private static IEnumerable<ReportRow> RecordRows(RunReportView report)
	{
		return report.Sections.Where(section => section.Title == "RECORDS").SelectMany(section => section.Rows);
	}

	/// <summary>The card lines of the fullest card in the upper row, the result, the time or the rules.</summary>
	private static float UpperLines(RunReportView report)
	{
		return Mathf.Max(_resultLines, TimeRows(report).Count(), _modeLines + report.Rules.Count);
	}

	/// <summary>The card lines of the highlights or the records, whichever has more; one at least.</summary>
	private static float MiddleLines(RunReportView report)
	{
		int awards = report.Awards.Sum(award => string.IsNullOrEmpty(award.Detail) ? 2 : 3);

		return Mathf.Max(1f, awards, RecordRows(report).Count());
	}

	/// <summary>How tall a card of <paramref name="lines" /> card lines is, its title and padding included.</summary>
	private static float CardHeight(ImGui gui, float lines, float text)
	{
		return (lines + _titleLines) * text * _cardLine * _cardText + gui.Style.Layout.Spacing * 4f;
	}

	/// <summary>A card: the panel, an accent line along its top, its title, and the column for its lines.</summary>
	private static UiColumn Card(ImGui gui, ImRect rect, string title, Color32 accent, float text)
	{
		float padding = gui.Style.Layout.Spacing * 2f;
		float radius = rect.H * _cardRadius;

		gui.Canvas.Rect(rect, Color.Style.Surface.Panel, radius);
		gui.Canvas.Rect(new ImRect(rect.X, rect.Top - padding * 0.4f, rect.W, padding * 0.4f), accent);

		UiColumn column = new(rect.WithPadding(padding), text * _cardLine * _cardText);

		UiText.Draw(gui, title, accent, column.Row(1f), text * 0.8f, 0f);
		column.Space(0.2f);

		return column;
	}

	/// <summary>The count as far as it has counted up since the result card came in.</summary>
	private int Counted(int count)
	{
		float progress = Mathf.Clamp01((Time.unscaledTime - _shownAt) / _countSeconds);

		return Mathf.RoundToInt(count * UiMotion.Ease(progress));
	}

	private static void Stat(ImGui gui, ImRect row, string label, string value, Color32 colour, float size)
	{
		gui.Canvas.Text(label.AsSpan(), Color.Style.Text.Muted, row, size, 0f);
		string shown = value ?? "";

		gui.Canvas.Text(shown.AsSpan(), colour, row, UiText.Fit(gui, shown, size, row.W * _valueShare), 1f);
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
