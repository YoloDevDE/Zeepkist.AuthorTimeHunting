using System;
using System.Collections.Generic;
using System.Linq;
using AuthorTimeHunting.Commands;
using AuthorTimeHunting.States;
using AuthorTimeHunting.UI.Hud;
using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.UI.Views;
using AuthorTimeHunting.Util;
using Imui.Controls;
using Imui.Core;
using Imui.Style;
using UnityEngine;
using ZeepkistClient;
using ZeepSDK.UI;
using Logger = AuthorTimeHunting.Util.Logger;

namespace AuthorTimeHunting.UI.Screens;

/// <summary>
///     The recap that comes up over the race when a run is over. The way a party game ends, the trophies come first,
///     one at a time in the middle of the screen, the fun prizes after them; then the overview with everything on one
///     page. Every card can be pressed: a trophy opens the levels it was earned on, the levels card all of them, and a
///     level its detail. B steps back, the controller drives all of it. It stays, a respawn too, until Close.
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

	/// <summary>How long the medal counts take to count up, once the overview is in.</summary>
	private const float _countSeconds = 1f;

	private const float _buttonWidth = 0.18f;

	/// <summary>How many buttons stand side by side under the overview.</summary>
	private const int _overviewButtons = 5;

	/// <summary>The most trophy cards side by side on the overview.</summary>
	private const int _overviewColumns = 5;

	/// <summary>How tall the levels card is, in rows.</summary>
	private const float _levelsRows = 2.6f;

	private const string _kicker = "RUN RECAP";

	/// <summary>The page lines the title and the kicker take.</summary>
	private const float _headerLines = _titleSize + 1.2f;

	private static readonly string _spacedTitle = UiScreen.Spaced("AUTHOR TIME HUNTING");

	private readonly UiFadeIn _levelsFade = new(0.9f);

	private readonly MedalArt _medals;

	private readonly UiFadeIn _recordsFade = new(0.45f);

	private readonly UiFadeIn _resultFade = new(0f);

	/// <summary>The levels and their details, the way the ATH Menu's recap draws them.</summary>
	private readonly ResultsScreen _results;

	/// <summary>The trophies tier by tier, before the overview.</summary>
	private readonly TrophyReveal _reveal;

	private readonly UiFadeIn _rulesFade = new(0.3f);

	private readonly HudSounds _sounds;

	private readonly UiFadeIn _timeFade = new(0.15f);

	private readonly UiFadeIn _trophiesFade = new(0.6f);

	/// <summary>The trophy whose levels are open: its card takes the focus back on the overview.</summary>
	private RunAward _award;

	/// <summary>The stage just changed: its first widget takes the focus.</summary>
	private bool _focusPage;

	private bool _mouseOverWindow;

	/// <summary>The levels card was where the levels were opened from, so it takes the focus back.</summary>
	private bool _refocusLevels;

	private RunReportView _report;

	private IHuntRun _run;

	/// <summary>Where the overview was drawn last, in screen pixels from the bottom left.</summary>
	private RectInt _shareCard;

	/// <summary>Whether the overview is drawn alone, without buttons, for the frames until its picture is taken.</summary>
	private bool _sharing;

	/// <summary>When the overview came in, which the counts count up from.</summary>
	private float _shownAt;

	private RecapStage _stage;

	public RecapOverlay(MedalArt medals, HudSounds sounds)
	{
		_medals = medals;
		_sounds = sounds;
		_results = new ResultsScreen(medals, sounds);
		_reveal = new TrophyReveal(sounds);
	}

	public bool Visible => _report != null;

	public void OnZeepGUI(ImGui gui)
	{
		UiTheme.Read(gui);

		if (_report == null || Plugin.Instance.Services.Menu.Visible)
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

	/// <summary>
	///     With <paramref name="animate" /> the trophies come one by one first; without, the overview is there at once,
	///     everything counted up, without a sound.
	/// </summary>
	public void Show(IHuntRun run, RunReportView report, bool animate)
	{
		_run = run;
		_report = report;
		_results.Show(report, false);
		_stage = animate && report.Awards.Count > 0 ? RecapStage.Trophies : RecapStage.Overview;
		_shownAt = animate ? Time.unscaledTime : float.NegativeInfinity;
		_reveal.Start(report.Awards);
		_award = null;
		_refocusLevels = false;
		_focusPage = true;
		UiFocus.Reset();
	}

	public void Hide()
	{
		_sounds.StopMythic();
		_report = null;
		_run = null;
		_sharing = false;
		_results.Close();
	}

	/// <summary>
	///     A window over the whole screen, its own back see-through. The page between the header and the buttons
	///     scrolls when it has to, without a bar.
	/// </summary>
	private void Draw(ImGui gui)
	{
		float bar = gui.Style.Scroll.Size;

		gui.Style.Scroll.Size = 0f;

		try
		{
			DrawWindow(gui, UiScreen.Full(gui));
		}
		finally
		{
			gui.Style.Scroll.Size = bar;
		}
	}

	private void DrawWindow(ImGui gui, ImRect screen)
	{
		ImRect page = Page(gui, screen);
		bool open = true;

		ImStyleWindow style = UiWindow.Translucent(gui, 0f);

		gui.Style.Window.ContentPadding.Left = page.X - screen.X;
		gui.Style.Window.ContentPadding.Right = screen.Right - page.Right;
		gui.Style.Window.ContentPadding.Top = screen.Top - page.Top;
		gui.Style.Window.ContentPadding.Bottom = page.Y - screen.Y;

		bool began = gui.BeginWindow(_windowTitle, ref open, ref _mouseOverWindow, screen, _windowFlags);

		gui.Style.Window = style;

		if (!began)
		{
			return;
		}

		UiFocus.Begin(gui);

		try
		{
			Paint(gui, screen, page);
		}
		finally
		{
			UiFocus.End(gui);
			gui.EndWindow();
		}
	}

	/// <summary>The header on top and the buttons at the bottom stay put; the page between them is the stage.</summary>
	private void Paint(ImGui gui, ImRect screen, ImRect page)
	{
		if (Cancel())
		{
			return;
		}

		gui.Canvas.Rect(screen, Color.Style.Surface.Shade);
		DrawHeader(gui, screen);
		DrawPageClipped(gui, page);

		if (_sharing)
		{
			_shareCard = Pixels(gui, page);
			return;
		}

		DrawButtons(gui, Buttons(gui, screen, page));
		ButtonHints.Draw(gui, screen, CancelWord(), "Close");
		UiScroll.Wheel(gui, page);
		UiScroll.Stick(gui);
	}

	/// <summary>What B does on this stage, for the button hints: nothing on the overview, where Escape closes.</summary>
	private string CancelWord()
	{
		return _stage switch
		{
			RecapStage.Trophies => "Skip",
			RecapStage.Levels => "Back",
			_ => null
		};
	}

	private void DrawAwardRow(ImGui gui, string heading, List<RunAward> awards)
	{
		if (awards.Count == 0)
		{
			return;
		}

		UiWidgets.Heading(gui, UiMetrics.Row(gui, 0.9f), heading);
		AwardsPanel.Draw(gui, awards, float.PositiveInfinity, _overviewColumns, _award, OpenAward);
	}

	/// <summary>
	///     Escape closes the recap. B skips the trophies, steps back out of the levels, and on the overview closes
	///     it. True when the recap was closed.
	/// </summary>
	private bool Cancel()
	{
		if (Input.GetKeyDown(KeyCode.Escape))
		{
			Hide();
			return true;
		}

		if (!UiFocus.Cancelled)
		{
			return false;
		}

		switch (_stage)
		{
			case RecapStage.Trophies:
				SkipTrophies();
				return false;
			case RecapStage.Levels:
				_results.StepBack();
				return false;
			default:
				Hide();
				return true;
		}
	}

	/// <summary>The space between the header and the buttons, as wide as a menu in columns.</summary>
	private static ImRect Page(ImGui gui, ImRect screen)
	{
		float line = gui.Style.Layout.TextSize * _lineHeight;
		float margin = UiMetrics.Margin(gui);
		float width = UiScreen.Wide(screen);
		float top = screen.Top - line * (_topSpace + _headerLines);
		float bottom = screen.Y + ButtonHints.Height(gui) + UiMetrics.ButtonHeight(gui) + margin * 2f;

		return new ImRect(screen.X + (screen.W - width) * 0.5f, bottom, width, top - bottom);
	}

	/// <summary>The row of buttons over the button hints, across the page.</summary>
	private static ImRect Buttons(ImGui gui, ImRect screen, ImRect page)
	{
		float margin = UiMetrics.Margin(gui);

		return new ImRect(page.X, screen.Y + ButtonHints.Height(gui) + margin, page.W, UiMetrics.ButtonHeight(gui));
	}

	private void DrawHeader(ImGui gui, ImRect screen)
	{
		float text = gui.Style.Layout.TextSize;
		UiColumn header = new(screen, text * _lineHeight);
		string kicker = _stage == RecapStage.Trophies ? "TROPHIES" : _kicker;

		header.Space(_topSpace);
		UiText.Centre(gui, _spacedTitle, Color.Zeepkist.Medal.AuthorText, header.Row(_titleSize), text * _titleSize);
		UiText.Centre(gui, kicker, Color.Style.Text.Muted, header.Row(0.9f), text * 0.9f);
	}

	private void DrawPageClipped(ImGui gui, ImRect page)
	{
		gui.Canvas.PushClipRect(page);

		try
		{
			FocusPage();
			DrawStage(gui, page);
		}
		finally
		{
			gui.Canvas.PopClipRect();
		}
	}

	private void FocusPage()
	{
		if (!_focusPage)
		{
			return;
		}

		_focusPage = false;
		UiFocus.FocusNext();
	}

	private void DrawStage(ImGui gui, ImRect page)
	{
		switch (_stage)
		{
			case RecapStage.Trophies:
				DrawReveal(gui, page);
				return;
			case RecapStage.Levels:
				DrawLevels(gui);
				return;
			default:
				DrawOverview(gui);
				return;
		}
	}

	/// <summary>The trophies tier by tier, then the overview.</summary>
	private void DrawReveal(ImGui gui, ImRect page)
	{
		_reveal.Draw(gui, page);

		if (!_reveal.Done)
		{
			return;
		}

		ShowOverview();
	}

	/// <summary>The trophies are through: the overview comes in, its counts counting up from here.</summary>
	private void ShowOverview()
	{
		_stage = RecapStage.Overview;
		_shownAt = Time.unscaledTime;
		_focusPage = true;
	}

	/// <summary>
	///     Everything on one page: the result, the time, the rules and the records side by side, the trophies under
	///     them, then the levels. Every card that leads somewhere can be pressed.
	/// </summary>
	private void DrawOverview(ImGui gui)
	{
		float text = gui.Style.Layout.TextSize;
		ImRect upper = gui.AddLayoutRectWithSpacing(gui.GetLayoutWidth(), CardHeight(gui, UpperLines(_report), text));

		DrawUpper(gui, upper, text);
		DrawTrophies(gui);
		DrawLevelsCard(gui, text);
	}

	/// <summary>The result, the time, the rules and the records, coming in left to right.</summary>
	private void DrawUpper(ImGui gui, ImRect row, float text)
	{
		_resultFade.Begin(gui);
		DrawResult(gui, UiWidgets.CardColumn(gui, row, 0, 4), text);
		_resultFade.End(gui);

		_timeFade.Begin(gui);
		DrawRows(gui, Card(gui, UiWidgets.CardColumn(gui, row, 1, 4), "TIME & EFFORT", Color.Style.Text.Section, text),
			TimeRows(_report), text);
		_timeFade.End(gui);

		_rulesFade.Begin(gui);
		DrawRules(gui, UiWidgets.CardColumn(gui, row, 2, 4), text);
		_rulesFade.End(gui);

		_recordsFade.Begin(gui);
		DrawRows(gui, Card(gui, UiWidgets.CardColumn(gui, row, 3, 4), "RECORDS", Color.Style.Text.Section, text),
			RecordRows(_report), text);
		_recordsFade.End(gui);
	}

	/// <summary>Who drove, what it came to, and the three counts counting up.</summary>
	private void DrawResult(ImGui gui, ImRect rect, float text)
	{
		UiColumn card = Card(gui, rect, "RESULT", Color.Zeepkist.Medal.AuthorText, text);
		float size = text * _cardText;

		Left(gui, _report.PlayerName, Color.Style.Text.Strong, card.Row(1.4f), size * 1.4f);
		Left(gui, _report.Headline, Color.Zeepkist.Medal.AuthorText, card.Row(1.2f), size * 1.2f);
		card.Space(0.6f);

		ImRect counts = card.Row(2.2f);

		UiWidgets.MedalCount(gui, UiWidgets.Column(gui, counts, 0, 3), _medals.Of(_report.Goal),
			Counted(_report.AuthorMedals), Color.Zeepkist.Medal.AuthorText);
		UiWidgets.MedalCount(gui, UiWidgets.Column(gui, counts, 1, 3), _medals.Of(_report.SkipMedal),
			Counted(_report.GoldMedals), Color.Zeepkist.Medal.Gold);
		UiWidgets.IconCount(gui, UiWidgets.Column(gui, counts, 2, 3), UiIcon.Skull, Counted(_report.Penalties),
			Color.Style.Status.Penalty);
	}

	/// <summary>The mode in its color and its code, then the rules row by row.</summary>
	private void DrawRules(ImGui gui, ImRect rect, float text)
	{
		Color32 mode = _report.IsPreset ? Color.Zeepkist.Medal.AuthorText : Color.Style.Text.Muted;
		UiColumn card = Card(gui, rect, "RULES", mode, text);
		float size = text * _cardText;

		Left(gui, _report.Mode, mode, card.Row(1.2f), size * 1.2f);
		DrawCode(gui, card.Row(1f), size);
		card.Space(0.3f);
		DrawRows(gui, card, _report.Rules, text);
	}

	/// <summary>
	///     The rule code with Copy beside it, so the hunt can be played again or shared. A run from before codes
	///     says it has none.
	/// </summary>
	private void DrawCode(ImGui gui, ImRect row, float size)
	{
		if (string.IsNullOrEmpty(_report.RuleCode))
		{
			Left(gui, "No rule code - this run is older than codes", Color.Style.Text.Muted, row, size);
			return;
		}

		ImRect code = row.TakeLeft(row.W * 0.72f, gui.Style.Layout.InnerSpacing, out ImRect copy);

		Left(gui, _report.RuleCode, Color.Style.Text.Strong, code, size);

		if (!UiWidgets.IconButton(gui, copy, UiIcon.Playlist, "Copy", Color.Style.Action.Skip))
		{
			return;
		}

		GUIUtility.systemCopyBuffer = _report.RuleCode;
		FrogNotification.Success($"Rule code {_report.RuleCode} copied");
	}

	/// <summary>
	///     Every trophy as a card, the trophies before the fun prizes, and the run's stats in a row of their own. A
	///     card opens the levels it was earned on.
	/// </summary>
	private void DrawTrophies(ImGui gui)
	{
		if (_report.Awards.Count == 0)
		{
			return;
		}

		_trophiesFade.Begin(gui);

		try
		{
			DrawAwardRow(gui, "TROPHIES", _report.Awards.Where(award => award.Kind.Tier != TrophyTier.Stats).ToList());
			DrawAwardRow(gui, "STATS", _report.Awards.Where(award => award.Kind.Tier == TrophyTier.Stats).ToList());
		}
		finally
		{
			_trophiesFade.End(gui);
		}

		if (_stage == RecapStage.Levels)
		{
			return;
		}

		_award = null;
	}

	/// <summary>
	///     The levels as one card across the page: how many, and a block in each one's color. Pressed, it lists
	///     them all.
	/// </summary>
	private void DrawLevelsCard(ImGui gui, float text)
	{
		ImRect tile = UiMetrics.Row(gui, _levelsRows);
		float pad = gui.Style.Layout.Spacing * 2f;

		_levelsFade.Begin(gui);

		try
		{
			gui.Canvas.Rect(tile, Color.Style.Surface.Panel, tile.H * 0.15f);

			bool pressed = UiWidgets.Clickable(gui, tile);

			RefocusLevels();
			PaintLevelsCard(gui, tile.WithPadding(pad), text);

			if (pressed)
			{
				OpenAllLevels();
			}
		}
		finally
		{
			_levelsFade.End(gui);
		}
	}

	private void RefocusLevels()
	{
		if (!_refocusLevels)
		{
			return;
		}

		_refocusLevels = false;
		UiFocus.FocusLast();
	}

	/// <summary>The title and the count on the left, a block for every level on the right.</summary>
	private void PaintLevelsCard(ImGui gui, ImRect inner, float text)
	{
		IReadOnlyList<LevelRow> levels = _report.Levels;
		ImRect words = new(inner.X, inner.Y, inner.W * 0.3f, inner.H);
		ImRect strip = new(words.Right, inner.Y + inner.H * 0.25f, inner.W - words.W, inner.H * 0.5f);
		string count = levels.Count == 1 ? "1 level" : $"{UiNumbers.Text(levels.Count)} levels";

		UiText.Draw(gui, "LEVELS", Color.Style.Text.Section, new ImRect(words.X, words.Center.y, words.W,
			words.H * 0.5f), text * 0.8f, 0f);
		UiText.Draw(gui, $"{count}  -  press to list them", Color.Style.Text.Muted,
			new ImRect(words.X, words.Y, words.W, words.H * 0.5f), text * 0.9f, 0f);

		if (levels.Count == 0)
		{
			return;
		}

		float gap = gui.Style.Layout.Spacing * 0.5f;
		float width = Mathf.Min(strip.H * 1.6f, (strip.W - gap * (levels.Count - 1)) / levels.Count);
		float left = strip.Right - levels.Count * (width + gap) + gap;

		for (int i = 0; i < levels.Count; i++)
		{
			gui.Canvas.Rect(new ImRect(left + i * (width + gap), strip.Y, width, strip.H), levels[i].StatusColour,
				strip.H * 0.2f);
		}
	}

	private void OpenAward(RunAward award)
	{
		_award = award;
		_results.OpenAward(award);
		OpenLevelsStage();
	}

	private void OpenAllLevels()
	{
		_award = null;
		_results.OpenLevels(_report.Levels);
		OpenLevelsStage();
	}

	private void OpenLevelsStage()
	{
		_stage = RecapStage.Levels;
		_focusPage = true;
	}

	/// <summary>
	///     The levels opened, or a level's detail, until B or Back leads out of them to the overview again. Play
	///     Level closes the report, and the recap with it.
	/// </summary>
	private void DrawLevels(ImGui gui)
	{
		if (!_results.Visible)
		{
			Hide();
			return;
		}

		if (_results.Drilled)
		{
			_results.DrawPicked(gui);
		}

		if (_results.Drilled)
		{
			return;
		}

		_stage = RecapStage.Overview;
		_refocusLevels = _award == null;
	}

	/// <summary>
	///     While the trophies come: Next tier and Skip, to the overview. After: Back to Menu, Restart Run, Share, Close
	///     and Exit ATH side by side in the middle. Share is not ready yet, so it is greyed out.
	/// </summary>
	private void DrawButtons(ImGui gui, ImRect row)
	{
		float width = row.W * _buttonWidth;
		float gap = gui.Style.Layout.Spacing * 2f;

		if (_stage == RecapStage.Trophies)
		{
			DrawTrophyButtons(gui, row, width, gap);
			return;
		}

		if (UiWidgets.IconButton(gui, Slot(row, width, gap, 0), UiIcon.Back, "Back to Menu",
			    Color.Style.Action.Resume))
		{
			Hide();
			Plugin.Instance.Services.Menu.Visible = true;
			return;
		}

		if (UiWidgets.IconButton(gui, Slot(row, width, gap, 1), UiIcon.Restart, "Restart Run",
			    Color.Style.Action.Restart))
		{
			Hide();
			AthRequests.Restart();
			return;
		}

		if (UiWidgets.IconButton(gui, Slot(row, width, gap, 2), UiIcon.People, "Share (coming soon)",
			    Color.Style.Action.Skip, false))
		{
			Share();
			return;
		}

		if (UiWidgets.IconButton(gui, Slot(row, width, gap, 3), UiIcon.Exit, "Close", Color.Style.Action.Restart))
		{
			Hide();
			return;
		}

		if (!UiWidgets.IconButton(gui, Slot(row, width, gap, 4), UiIcon.Stop, "Exit ATH", Color.Style.Action.Stop))
		{
			return;
		}

		ExitAth();
	}

	/// <summary>The button at <paramref name="index" /> of the overview's row, the whole row centered.</summary>
	private static ImRect Slot(ImRect row, float width, float gap, int index)
	{
		float left = row.Center.x - (_overviewButtons * width + (_overviewButtons - 1) * gap) * 0.5f;

		return new ImRect(left + index * (width + gap), row.Y, width, row.H);
	}

	/// <summary>Ends the hunt and leaves the online lobby for the main menu, the way the game's own Quit does.</summary>
	private void ExitAth()
	{
		Hide();
		AthRequests.Stop();
		ZeepkistNetwork.Disconnect("Exit ATH");
	}

	/// <summary>Next tier first, so the focus lands there while no card has come yet, then Skip.</summary>
	private void DrawTrophyButtons(ImGui gui, ImRect row, float width, float gap)
	{
		ImRect next = new(row.Center.x - gap * 0.5f - width, row.Y, width, row.H);
		ImRect skip = new(row.Center.x + gap * 0.5f, row.Y, width, row.H);

		if (UiWidgets.IconButton(gui, next, UiIcon.Play, "Next tier", Color.Style.Action.Resume))
		{
			_reveal.Next();
			return;
		}

		if (!UiWidgets.IconButton(gui, skip, UiIcon.Skip, "Skip to the overview", Color.Style.Action.Skip))
		{
			return;
		}

		SkipTrophies();
	}

	/// <summary>Straight to the overview, and a Mythic reveal's music stops with the trophies.</summary>
	private void SkipTrophies()
	{
		_sounds.StopMythic();
		ShowOverview();
	}

	/// <summary>Copies the Discord text, then draws the overview alone until its picture is saved.</summary>
	private void Share()
	{
		GUIUtility.systemCopyBuffer = ShareText.Of(_report);
		FrogNotification.Success("Discord text copied, saving the picture");

		_sharing = true;
		_shownAt = float.NegativeInfinity;
		Plugin.Instance.StartCoroutine(ShareCapture.Save(() => _shareCard, () => _sharing = false));
	}

	private static RectInt Pixels(ImGui gui, ImRect rect)
	{
		float scale = gui.Canvas.ScreenScale;

		return new RectInt(Mathf.RoundToInt(rect.X * scale), Mathf.RoundToInt(rect.Y * scale),
			Mathf.RoundToInt(rect.W * scale), Mathf.RoundToInt(rect.H * scale));
	}

	private static void DrawRows(ImGui gui, UiColumn card, IEnumerable<ReportRow> rows, float text)
	{
		float size = text * _cardText;

		foreach (ReportRow row in rows)
		{
			Stat(gui, card.Row(1f), row.Label, row.Value, row.ValueColour, size);
		}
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

	/// <summary>The card lines of the fullest card in the upper row: the result, the time, the rules or the records.</summary>
	private static float UpperLines(RunReportView report)
	{
		return Mathf.Max(_resultLines, TimeRows(report).Count(), _modeLines + report.Rules.Count,
			RecordRows(report).Count());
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

	/// <summary>The count as far as it has counted up since the overview came in.</summary>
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

	private static Color32 Faded(Color32 colour, float opacity)
	{
		colour.a = (byte)(colour.a * opacity);

		return colour;
	}
}
