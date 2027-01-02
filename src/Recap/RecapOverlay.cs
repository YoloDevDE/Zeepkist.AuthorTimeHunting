using System;
using System.Collections.Generic;
using System.Linq;
using AuthorTimeHunting.Commands;
using AuthorTimeHunting.Community;
using AuthorTimeHunting.GameUi;
using AuthorTimeHunting.History;
using AuthorTimeHunting.Menu;
using AuthorTimeHunting.Service;
using AuthorTimeHunting.Share;
using AuthorTimeHunting.Sound;
using AuthorTimeHunting.States;
using AuthorTimeHunting.Trophies;
using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.Util;
using Imui.Controls;
using Imui.Core;
using Imui.Rendering;
using Imui.Style;
using UnityEngine;
using ZeepkistClient;
using ZeepSDK.UI;
using Logger = AuthorTimeHunting.Util.Logger;

namespace AuthorTimeHunting.Recap;

/// <summary>
///     The recap that comes up over the race when a run is over. The way a party game ends, the trophies come first,
///     one at a time in the middle of the screen, the fun prizes after them; then the overview with everything on one
///     page. Every card can be pressed: a trophy opens the levels it was earned on, the levels card all of them, and a
///     level its detail. The controller first picks the page or the buttons, A goes in and B back out. It stays, a respawn too,
///     until Close. A past
///     run's comes up from the history, in place of the ATH Menu, and leads back there.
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

	/// <summary>How much of the result card's height the NEW PB stamp takes.</summary>
	private const float _stampShare = 0.42f;

	/// <summary>
	///     When the NEW PB stamp lands, once the counts have counted up, how long it takes, how much bigger it starts,
	///     and how far it leans, in degrees - pressed on by hand, not set by a machine.
	/// </summary>
	private const float _stampAt = _countSeconds + 0.2f;

	private const float _stampSeconds = 0.25f;

	private const float _stampGrow = 1.6f;

	private const float _stampTilt = 12f;

	/// <summary>
	///     The card lines the RESULT card needs: name, headline, a gap, the counts and the trophies by
	///     tier.
	/// </summary>
	private const float _resultLines = 6.6f;

	/// <summary>The card lines the mode and the code take above the rules.</summary>
	private const float _modeLines = 2.3f;

	/// <summary>The card lines a card's title and the gap under it take.</summary>
	private const float _titleLines = 1.2f;

	/// <summary>How much of a line's width its value may take, the rest left for the label.</summary>
	private const float _valueShare = 0.6f;

	private const float _cardRadius = 0.04f;

	/// <summary>How long the medal counts take to count up, once the overview is in.</summary>
	private const float _countSeconds = 1f;

	private const float _buttonWidth = 0.19f;

	/// <summary>How tall a button is, in rows.</summary>
	private const float _buttonRows = 1.5f;

	/// <summary>How many buttons stand side by side in each of the overview's two rows.</summary>
	private const int _columns = 3;

	/// <summary>How many a guest in someone else's hunt gets: the hunt is not theirs to restart or end.</summary>
	private const int _guestColumns = 2;

	private const string _kicker = "HUNT RECAP";

	private const string _question = "Close the recap?";

	private const float _questionSize = 1.5f;

	/// <summary>How dark the half of the overview gets that the controller is not on.</summary>
	private const byte _dimAlpha = 130;

	/// <summary>How long after it comes up the recap cannot be closed, unless the settings let it be skipped.</summary>
	private const float _lockedSeconds = 5f;

	private const string _lockedHint =
		"The recap plays through. To skip it, enable \"Skip to Recap Button\" in the ATH settings.";

	/// <summary>The page lines the title and the kicker take.</summary>
	private const float _headerLines = _titleSize + 1.2f;

	private static readonly string _spacedTitle = UiScreen.Spaced("AUTHOR TIME HUNTING");

	/// <summary>
	///     The orange gold ink of the NEW PB stamp, warmer than the gold medal so the two are not taken for each
	///     other.
	/// </summary>
	private static readonly Color32 _bestColour = new(255, 160, 20, 255);

	/// <summary>What the two pages of a hunt with others are called on their tabs.</summary>
	private static readonly RecapPage[] _pages = [RecapPage.Lobby, RecapPage.Own];

	private readonly UiFadeIn _levelsFade = new(0.6f);

	private readonly LobbyRecapPage _lobbyPage;

	private readonly MedalArt _medals;

	private readonly UiPagePush _push = new();

	private readonly UiFadeIn _resultFade = new(0f);

	/// <summary>The levels and their details, the way the ATH Menu's recap draws them.</summary>
	private readonly ResultsScreen _results;

	/// <summary>The trophies tier by tier, before the overview.</summary>
	private readonly TrophyReveal _reveal;

	private readonly UiFadeIn _rulesFade = new(0.3f);

	private readonly HudSounds _sounds;

	private readonly UiTabs _tabs = new();

	private readonly UiFadeIn _timeFade = new(0.15f);

	private readonly UiFadeIn _trophiesFade = new(0.9f);

	/// <summary>Where the controller is on the overview.</summary>
	private RecapArea _area;

	/// <summary>The trophy whose levels are open: its card takes the focus back on the overview.</summary>
	private RunAward _award;

	/// <summary>Whether the NEW PB stamp's thud has sounded, once per recap.</summary>
	private bool _bestStamped;

	/// <summary>The stage or the area just changed: its first widget takes the focus.</summary>
	private bool _focusPage;

	private LobbyRecapView _heldLobby;

	/// <summary>
	///     The recap that was up when a past run was shared or shown from the history, and its run, to put back after
	///     it. Both null when none was.
	/// </summary>
	private RunReportView _heldReport;

	private IHuntRun _heldRun;

	/// <summary>The player hosts the multiplayer hunt of the recap, or did until it closed by itself.</summary>
	private bool _hosted;

	/// <summary>The whole lobby after a hunt with others, or null. It is the recap's first page then.</summary>
	private LobbyRecapView _lobby;

	private bool _mouseOverWindow;

	/// <summary>
	///     Whether the run earned NEW PB, the best of its rules when it was driven. Adjust UI's Preview Recap always
	///     has it, so the stamp can be seen without driving one.
	/// </summary>
	private bool _newBest;

	/// <summary>When the recap came up, which the lock on closing it counts from.</summary>
	private float _openedAt;

	/// <summary>Whether the player's own page was open already, so it only comes in piece by piece the first time.</summary>
	private bool _ownSeen;

	private RecapPage _page;

	/// <summary>The frame a past run's recap closed in: the key that closed it must not reach the menu under it.</summary>
	private int _pastClosed = -1;

	/// <summary>The recap of a run ended on the way out of its lobby, until the ATH Menu opens. Null without one.</summary>
	private RunReportView _postponed;

	/// <summary>The levels card was where the levels were opened from, so it takes the focus back.</summary>
	private bool _refocusLevels;

	private RunReportView _report;

	private IHuntRun _run;

	/// <summary>Where the overview was drawn last, in screen pixels from the bottom left.</summary>
	private RectInt _shareCard;

	/// <summary>Whether the overview is drawn alone, without buttons, for the frames until its picture is taken.</summary>
	private bool _sharing;

	/// <summary>Whether the recap only came up to share a past run, and goes again once its picture is saved.</summary>
	private bool _sharingPast;

	/// <summary>When the overview came in, which the counts count up from.</summary>
	private float _shownAt;

	private RecapStage _stage;

	public RecapOverlay(MedalArt medals, HudSounds sounds)
	{
		_medals = medals;
		_sounds = sounds;
		_lobbyPage = new LobbyRecapPage(medals);
		_results = new ResultsScreen(medals, true);
		_reveal = new TrophyReveal(sounds);
	}

	public bool Visible => _report != null;

	/// <summary>Whether it shows a past run from the history rather than the one just over.</summary>
	public bool ShowsPast { get; private set; }

	/// <summary>Whether it stands in place of the open ATH Menu: for a past run, or while a picture is drawn and saved.</summary>
	public bool CoversMenu => _sharing || ShowsPast || Time.frameCount == _pastClosed;

	private bool ControllerOnPage => _stage != RecapStage.Overview || _area == RecapArea.Page;

	private bool ControllerOnButtons =>
		_stage == RecapStage.Trophies || (_stage == RecapStage.Overview && _area != RecapArea.Page);

	/// <summary>Closes the recap for the player. A past run's leads back to the menu it was opened from.</summary>
	public void Close()
	{
		if (!ShowsPast)
		{
			Hide();
			return;
		}

		_pastClosed = Time.frameCount;
		Hide();
		PutBackHeld();
	}

	public void Hide()
	{
		_sounds.StopMythic();
		ShowsPast = false;
		_postponed = null;
		_report = null;
		_run = null;
		_lobby = null;
		_sharing = false;
		_results.Close();
	}

	/// <summary>Takes down the recap of a hunt with others, once the lobby goes on without it.</summary>
	public void HideLobby()
	{
		if (_lobby == null)
		{
			return;
		}

		Hide();
	}

	public void OnZeepGUI(ImGui gui)
	{
		UiTheme.Read(gui);
		PlayPostponed();

		if (_report == null || (Plugin.Instance.Services.Menu.Visible && !CoversMenu))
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

	/// <summary>Takes the recap down and plays it once the ATH Menu opens.</summary>
	public void Postpone()
	{
		RunReportView report = _report;

		Hide();
		Postpone(report);
	}

	/// <summary>Plays the recap of a run that is over already once the ATH Menu opens.</summary>
	public void Postpone(RunReportView report)
	{
		_postponed = report;
	}

	/// <summary>
	///     Shares a past run from the history: the recap comes up just long enough to save its picture, over the ATH
	///     Menu, and the recap that was up before is put back.
	/// </summary>
	public void SharePast(RunReportView report)
	{
		Hold();
		_sharingPast = true;
		Show(null, report, false);
		Share();
	}

	/// <summary>
	///     With <paramref name="animate" /> the trophies the settings want come one by one first; without, the overview is there
	///     at once, everything counted up, without a sound. After a hunt with others the <paramref name="lobby" /> is its first
	///     page.
	/// </summary>
	public void Show(IHuntRun run, RunReportView report, bool animate, LobbyRecapView lobby = null)
	{
		_lobby = lobby;
		Begin(run, report, animate, false, run == null ? report.Awards : Animated(report.Awards));
	}

	/// <summary>
	///     A past run's recap from the history, played like after the run. It takes the ATH Menu's place until it closes,
	///     and the recap that was up before is put back.
	/// </summary>
	public void ShowPast(RunReportView report)
	{
		Hold();
		_lobby = null;
		Begin(null, report, true, true, report.Awards);
	}

	private static float ActionHeight(ImGui gui)
	{
		return gui.GetRowHeight() * _buttonRows;
	}

	/// <summary>The trophies the settings want to come one by one, out of a hunt's that was just collected.</summary>
	private static IReadOnlyList<RunAward> Animated(IReadOnlyList<RunAward> awards)
	{
		return Plugin.Instance.MyConfig.TrophyAnimation.Value switch
		{
			TrophyAnimation.Never => [],
			TrophyAnimation.WhenOneIsNew => awards.Any(IsFirst) ? awards : [],
			TrophyAnimation.OnlyNew => awards.Where(IsFirst).ToList(),
			TrophyAnimation.OnlyEpic => awards.Where(IsEpic).ToList(),
			TrophyAnimation.NewOrEpic => awards.Where(award => IsFirst(award) || IsEpic(award)).ToList(),
			_ => awards,
		};
	}

	private static float ButtonGap(ImGui gui)
	{
		return gui.Style.Layout.Spacing * 2f;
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

	/// <summary>How tall a card of <paramref name="lines" /> card lines is, its title and padding included.</summary>
	private static float CardHeight(ImGui gui, float lines, float text)
	{
		return (lines + _titleLines) * text * _cardLine * _cardText + gui.Style.Layout.Spacing * 4f;
	}

	private static void DrawRows(ImGui gui, UiColumn card, IEnumerable<ReportRow> rows, float text)
	{
		float size = text * _cardText;

		foreach (ReportRow row in rows)
		{
			Stat(gui, card.Row(1f), row.Label, row.Value, row.ValueColour, size);
		}
	}

	/// <summary>Ends the hunt and leaves the online lobby for the main menu, the way the game's own Quit does.</summary>
	private static void ExitLobby(bool runs)
	{
		StopHunt(runs);
		ZeepkistNetwork.Disconnect("Exit Lobby");
	}

	private static Color32 Faded(Color32 colour, float opacity)
	{
		colour.a = (byte)(colour.a * opacity);

		return colour;
	}

	/// <summary>Ends the hunt and leaves the lobby for the game's own main menu, without ATH's.</summary>
	private static void GoToMainMenu(bool runs)
	{
		StopHunt(runs);
		MainMenuReturn.Go();
	}

	private static bool Hosts(IHuntRun run)
	{
		return run is CommunityRun community && community.Hunt != null;
	}

	private static bool IsEpic(RunAward award)
	{
		return award.Kind.Tier >= TrophyTier.Epic;
	}

	/// <summary>Whether the hunt just collected is the first that earned the trophy.</summary>
	private static bool IsFirst(RunAward award)
	{
		return Plugin.Instance.Services.Trophies.Of(award.Title)?.Count == 1;
	}

	private static void Left(ImGui gui, string value, Color32 colour, ImRect row, float size)
	{
		if (string.IsNullOrEmpty(value))
		{
			return;
		}

		gui.Canvas.Text(value.AsSpan(), colour, row, UiText.Fit(gui, value, size, row.W), 0f);
	}

	/// <summary>What is in the clipboard now: the picture with its text, or the text alone.</summary>
	private static void NoteShared(bool copied)
	{
		if (!copied)
		{
			FrogNotification.Success("Discord text copied", 4f);
			return;
		}

		FrogNotification.Success("Picture copied - paste it in Discord", 4f);
	}

	/// <summary>A hunt that closed by itself meanwhile starts anew, the way Play does.</summary>
	private static void Restart(bool runs)
	{
		if (runs)
		{
			AthRequests.Restart();
			return;
		}

		PlayPage.Start();
	}

	/// <summary>The button at <paramref name="index" /> of a row of <paramref name="count" />, the whole row centered.</summary>
	private static ImRect Slot(ImGui gui, ImRect row, int index, int count)
	{
		float width = row.W * _buttonWidth;
		float gap = ButtonGap(gui);
		float left = row.Center.x - (count * width + (count - 1) * gap) * 0.5f;

		return new ImRect(left + index * (width + gap), row.Y, width, row.H);
	}

	private static void Stat(ImGui gui, ImRect row, string label, string value, Color32 colour, float size)
	{
		gui.Canvas.Text(label.AsSpan(), Color.Style.Text.Muted, row, size, 0f);
		string shown = value ?? "";

		gui.Canvas.Text(shown.AsSpan(), colour, row, UiText.Fit(gui, shown, size, row.W * _valueShare), 1f);
	}

	private static void StopHunt(bool runs)
	{
		if (!runs)
		{
			return;
		}

		AthRequests.Stop();
	}

	private static string TierCount(IGrouping<TrophyTier, RunAward> tier)
	{
		return $"{tier.Count()} {tier.Key.ToString().ToUpperInvariant()}";
	}

	/// <summary>
	///     Turns everything drawn since <paramref name="first" /> around <paramref name="centre" />,
	///     counterclockwise.
	/// </summary>
	private static void Tilt(ImGui gui, int first, Vector2 centre, float degrees)
	{
		ImMeshBuffer buffer = gui.MeshBuffer;
		float cos = Mathf.Cos(degrees * Mathf.Deg2Rad);
		float sin = Mathf.Sin(degrees * Mathf.Deg2Rad);

		for (int i = first; i < buffer.VerticesCount; i++)
		{
			float x = buffer.Vertices[i].Position.x - centre.x;
			float y = buffer.Vertices[i].Position.y - centre.y;

			buffer.Vertices[i].Position.x = centre.x + x * cos - y * sin;
			buffer.Vertices[i].Position.y = centre.y + x * sin + y * cos;
		}
	}

	/// <summary>The TIME and EFFORT rows of the report, one after the other.</summary>
	private static IEnumerable<ReportRow> TimeRows(RunReportView report)
	{
		return report.Sections.Where(section => section.Title is "TIME" or "EFFORT").SelectMany(section => section.Rows);
	}

	/// <summary>The card lines of the fullest card in the upper row: the result, the time or the rules.</summary>
	private static float UpperLines(RunReportView report)
	{
		return Mathf.Max(_resultLines, TimeRows(report).Count(), _modeLines + report.Rules.Count);
	}

	private void Begin(IHuntRun run, RunReportView report, bool animate, bool past, IReadOnlyList<RunAward> animated)
	{
		ShowsPast = past;
		_results.PlaysLevels = !past;
		_hosted = Hosts(run) || (_hosted && run == _run);
		_run = run;
		_report = report;
		_newBest = Plugin.Instance.Services.AdjustUi.Visible ||
		           report.Awards.Any(award => award.Title == TrophyCatalog.NewBest.Title);
		_bestStamped = false;
		_results.Show(report);
		_stage = animate && animated.Any(award => award.Kind.Tier != TrophyTier.Stats) ?
			RecapStage.Trophies :
			RecapStage.Overview;
		_page = _lobby == null ? RecapPage.Own : RecapPage.Lobby;
		_ownSeen = false;
		_push.Stop();
		_shownAt = animate ? Time.unscaledTime : float.NegativeInfinity;
		_openedAt = _shownAt;
		Fade(animate);
		_reveal.Start(animated);
		_award = null;
		_refocusLevels = false;
		_area = RecapArea.Choice;
		_focusPage = true;
		UiFocus.Reset();
	}

	/// <summary>The room for the buttons over the button hints, across the page.</summary>
	private ImRect Buttons(ImGui gui, ImRect screen, ImRect page)
	{
		float margin = UiMetrics.Margin(gui);

		return new ImRect(page.X, screen.Y + ButtonHints.Height(gui) + margin, page.W, ButtonsHeight(gui));
	}

	/// <summary>
	///     The room the buttons take: two rows once the trophies are through, one before and for a past run. The shared
	///     picture has no buttons and keeps its size.
	/// </summary>
	private float ButtonsHeight(ImGui gui)
	{
		if (_sharing)
		{
			return UiMetrics.ButtonHeight(gui);
		}

		if (_stage == RecapStage.Trophies || ShowsPast)
		{
			return ActionHeight(gui);
		}

		return ActionHeight(gui) * 2f + ButtonGap(gui);
	}

	/// <summary>
	///     Escape closes the recap. B skips the trophies, steps back out of the levels and the overview's details, and
	///     then asks before it closes. While the recap is locked, B only says how to skip it. True when the recap was closed.
	/// </summary>
	private bool Cancel()
	{
		bool escape = Input.GetKeyDown(KeyCode.Escape);

		if (!escape && !UiFocus.Cancelled)
		{
			return false;
		}

		if (!escape && StepOut())
		{
			return false;
		}

		if (escape)
		{
			Close();
			return true;
		}

		if (Locked())
		{
			FrogNotification.Info(_lockedHint, 4f);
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
				Close();
				return true;
		}
	}

	/// <summary>What B does here, for the button hints: nothing of its own on the overview's choice, where it closes.</summary>
	private string CancelWord()
	{
		if (_stage == RecapStage.Overview && _area != RecapArea.Choice)
		{
			return _area == RecapArea.Question ? "Keep Open" : "Back";
		}

		return _stage switch
		{
			RecapStage.Trophies => SkipAllowed() ? "Skip" : null,
			RecapStage.Levels => "Back",
			_ => null,
		};
	}

	/// <summary>The room of the picked cards under the levels, or the bottom of the levels without any.</summary>
	private ImRect CardsUnder(ImGui gui, ImRect levels, float gap)
	{
		float height = CardsBar.Height(gui, _report.Cards);

		if (height <= 0f)
		{
			return new ImRect(levels.X, levels.Y, levels.W, 0f);
		}

		return new ImRect(levels.X, levels.Y - gap - height, levels.W, height);
	}

	/// <summary>The count as far as it has counted up since the overview came in.</summary>
	private int Counted(int count)
	{
		float progress = Mathf.Clamp01((Time.unscaledTime - _shownAt) / _countSeconds);

		return Mathf.RoundToInt(count * UiMotion.Ease(progress));
	}

	/// <summary>
	///     Darkens the buttons while the controller is in the page, and the page behind the question for the mouse too.
	/// </summary>
	private void Dim(ImGui gui, ImRect page, ImRect buttons)
	{
		bool asking = _stage == RecapStage.Overview && _area == RecapArea.Question;
		bool inside = UiFocus.Active && _stage != RecapStage.Trophies && ControllerOnPage;

		if (!asking && !inside)
		{
			return;
		}

		gui.Canvas.Rect(asking ? page : buttons, new Color32(0, 0, 0, _dimAlpha));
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

	private void DrawAwardRow(ImGui gui, string heading, IReadOnlyList<RunAward> awards)
	{
		if (awards.Count == 0)
		{
			return;
		}

		AwardsPanel.DrawHeading(gui, heading, awards);
		AwardsPanel.Draw(gui, awards, float.PositiveInfinity, _award, OpenAward);
	}

	/// <summary>The race darkened. In the main menu a past run has the ATH Menu's backdrop, as there is no race.</summary>
	private void DrawBackdrop(ImGui gui, ImRect screen)
	{
		if (!ShowsPast || GameStateObserver.IsInOnlineLobby)
		{
			gui.Canvas.Rect(screen, Color.Style.Surface.Shade);
			return;
		}

		ModServices services = Plugin.Instance.Services;

		UiScreen.MenuBackdrop(gui, screen, services.MenuBackground.Texture, services.MenuPattern.Texture);
	}

	/// <summary>
	///     A round rubber stamp in orange gold ink in the top right corner of the result, NEW PB in two rings, when the
	///     run is the best of its rules so far. Once the counts are up it lands, shrinking into place with a thud like
	///     the Level Summary's stamp, leaning as if pressed by hand.
	/// </summary>
	private void DrawBestStamp(ImGui gui, ImRect result)
	{
		float press = UiMotion.Ease(Mathf.Clamp01((Time.unscaledTime - _shownAt - _stampAt) / _stampSeconds));

		if (!_newBest || press <= 0f)
		{
			return;
		}

		float rest = result.H * _stampShare;
		float side = rest * Mathf.Lerp(_stampGrow, 1f, press);
		float pad = gui.Style.Layout.Spacing * 2f;
		Vector2 centre = new(result.Right - pad - rest * 0.5f, result.Top - pad - rest * 0.5f);
		ImRect stamp = new(centre.x - side * 0.5f, centre.y - side * 0.5f, side, side);
		ImRect inner = stamp.WithPadding(side * 0.1f);
		Color32 ink = Faded(_bestColour, press);
		int first = gui.MeshBuffer.VerticesCount;

		gui.Canvas.RectOutline(stamp, ink, side * 0.06f, side * 0.5f);
		gui.Canvas.RectOutline(inner, ink, side * 0.025f, inner.H * 0.5f);
		UiText.Centre(gui, "NEW", ink, new ImRect(stamp.X, centre.y + side * 0.1f, side, side * 0.2f), side * 0.15f);
		UiText.Centre(gui, "PB", ink, new ImRect(stamp.X, centre.y - side * 0.24f, side, side * 0.34f), side * 0.32f);
		Tilt(gui, first, centre, _stampTilt);
		ThudBest(press);
	}

	/// <summary>
	///     While the trophies come: Next tier and Skip, to the overview. After: what to do with the run over the ways
	///     out of it. A past run is only replayed, shared or left.
	/// </summary>
	private void DrawButtons(ImGui gui, ImRect area)
	{
		if (ShowsPast && _stage != RecapStage.Trophies)
		{
			DrawPastButtons(gui, area);
			return;
		}

		if (_stage == RecapStage.Trophies)
		{
			DrawTrophyButtons(gui, area);
			return;
		}

		float height = ActionHeight(gui);
		ImRect upper = new(area.X, area.Top - height, area.W, height);
		ImRect lower = new(area.X, area.Y, area.W, height);

		if (_stage == RecapStage.Overview && _area == RecapArea.Question)
		{
			DrawQuestion(gui, upper, lower);
			return;
		}

		if (IsGuest())
		{
			DrawRunButtons(gui, upper, 0, _guestColumns);
			DrawOpenMenu(gui, lower, _guestColumns);
			DrawClose(gui, lower, _guestColumns);
			return;
		}

		DrawRestart(gui, upper);

		if (_report == null)
		{
			return;
		}

		DrawRunButtons(gui, upper, 1, _columns);
		DrawOpenMenu(gui, lower, _columns);
		DrawClose(gui, lower, _columns);
		DrawExitLobby(gui, lower);
	}

	/// <summary>The cards picked in the hunt, coming in with the levels. Nothing for a hunt without any.</summary>
	private void DrawCards(ImGui gui)
	{
		if (_report.Cards.Count == 0)
		{
			return;
		}

		_levelsFade.Begin(gui);

		try
		{
			CardsBar.Draw(
				gui,
				gui.AddLayoutRectWithSpacing(gui.GetLayoutWidth(), CardsBar.Height(gui, _report.Cards)),
				_report.Cards
			);
		}
		finally
		{
			_levelsFade.End(gui);
		}
	}

	/// <summary>
	///     The whole overview as one big button for the controller, on a layer with the buttons under it: A goes into its
	///     details. The mouse never sees it, it has everything at once.
	/// </summary>
	private void DrawChoice(ImGui gui, ImRect page)
	{
		if (!ControllerOnPage)
		{
			UiFocus.HoldScroll();
		}

		if (_stage != RecapStage.Overview || _area != RecapArea.Choice || _page == RecapPage.Lobby)
		{
			return;
		}

		uint id = gui.GetNextControlId();

		UiFocus.Register(id, page);

		if (!UiFocus.Accepted(id))
		{
			return;
		}

		Enter(RecapArea.Page);
	}

	/// <summary>Closes the recap and ends the hunt, the player stays in the lobby. Without a hunt to end it only closes.</summary>
	private void DrawClose(ImGui gui, ImRect row, int columns)
	{
		bool stops = IsPreview() || IsRunning();

		if (!UiWidgets.ActionButton(
			    gui,
			    Slot(gui, row, 1, columns),
			    stops ? UiIcon.Stop : UiIcon.Exit,
			    stops ? "Close and Stop ATH" : "Close Recap",
			    Color.Style.Text.Strong,
			    true
		    ))
		{
			return;
		}

		Leave(() => StopHunt(stops));
	}

	/// <summary>
	///     The rule code with Copy beside it, so the hunt can be played again or shared. A run from before codes
	///     says it has none.
	/// </summary>
	private void DrawCode(ImGui gui, ImRect row, float size)
	{
		if (string.IsNullOrEmpty(_report.RuleCode))
		{
			Left(gui, "No rule code - this hunt is older than codes", Color.Style.Text.Muted, row, size);
			return;
		}

		ImRect code = row.TakeLeft(row.W * 0.72f, gui.Style.Layout.InnerSpacing, out ImRect copy);

		Left(gui, _report.RuleCode, Color.Style.Text.Strong, code, size);

		if (!UiWidgets.IconButton(gui, copy, UiIcon.Copy, "Copy", Color.Style.Action.Skip))
		{
			return;
		}

		RuleCodeClipboard.Copy(_report.RuleCode);
	}

	/// <summary>The counts counting up, and the trophies by tier under them.</summary>
	private void DrawCounts(ImGui gui, UiColumn card, float size)
	{
		ImRect counts = card.Row(2.2f);
		int columns = _report.HasSkipMedal ? 3 : 2;

		UiWidgets.MedalCount(
			gui,
			UiWidgets.Column(gui, counts, 0, columns),
			_medals.Of(_report.Goal),
			Counted(_report.AuthorMedals),
			MedalColours.Of(_report.Goal)
		);
		UiWidgets.IconCount(
			gui,
			UiWidgets.Column(gui, counts, columns - 1, columns),
			UiIcon.Skull,
			Counted(_report.Penalties),
			Color.Style.Skip.Penalty
		);
		DrawTierCounts(gui, card.Row(1.2f), size);

		if (!_report.HasSkipMedal)
		{
			return;
		}

		UiWidgets.MedalCount(
			gui,
			UiWidgets.Column(gui, counts, 1, columns),
			_medals.Of(_report.SkipMedal),
			Counted(_report.GoldMedals),
			MedalColours.Of(_report.SkipMedal)
		);
	}

	private void DrawExitLobby(ImGui gui, ImRect row)
	{
		if (!UiWidgets.ActionButton(
			    gui,
			    Slot(gui, row, _columns - 1, _columns),
			    UiIcon.Exit,
			    "Exit Lobby",
			    Color.Style.Status.Bad,
			    true
		    ))
		{
			return;
		}

		bool stops = IsRunning();

		Leave(() => ExitLobby(stops));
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

	/// <summary>The levels as one card across the page. Pressed, it lists them all.</summary>
	private void DrawLevelsCard(ImGui gui)
	{
		_levelsFade.Begin(gui);

		try
		{
			bool pressed = LevelsBar.Draw(gui, UiMetrics.Row(gui, LevelsBar.Rows), _report.Levels);

			RefocusLevels();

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

	private bool DrawNextTier(ImGui gui, ImRect rect)
	{
		if (!UiWidgets.ActionButton(gui, rect, UiIcon.Play, "Next tier", Color.Style.Status.Positive, true))
		{
			return false;
		}

		_reveal.Next();
		return true;
	}

	private void DrawOpenMenu(ImGui gui, ImRect row, int columns)
	{
		if (!UiWidgets.ActionButton(gui, Slot(gui, row, 0, columns), UiIcon.Flag, "Open ATH Menu", Color.Style.Text.Strong, true))
		{
			return;
		}

		Leave(() => Plugin.Instance.Services.Menu.Visible = true);
	}

	/// <summary>
	///     Everything on one page: the result, the time and the rules side by side, the levels under them, then the
	///     trophies. Every card that leads somewhere can be pressed.
	/// </summary>
	private void DrawOverview(ImGui gui)
	{
		float text = gui.Style.Layout.TextSize;
		ImRect upper = gui.AddLayoutRectWithSpacing(gui.GetLayoutWidth(), CardHeight(gui, UpperLines(_report), text));

		DrawUpper(gui, upper, text);
		DrawLevelsCard(gui);
		DrawCards(gui);
		DrawTrophies(gui);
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

	/// <summary>The open page, and while one pushes the other out both.</summary>
	private void DrawPages(ImGui gui, ImRect page)
	{
		if (_push.Running)
		{
			_push.Draw(gui, page.W, () => _lobbyPage.Draw(gui, page, _lobby), () => DrawOverview(gui));
			return;
		}

		if (_page == RecapPage.Own)
		{
			DrawOverview(gui);
			return;
		}

		_lobbyPage.Draw(gui, page, _lobby);
	}

	/// <summary>Replay Recap, Share and Back in one row, for a past run.</summary>
	private void DrawPastButtons(ImGui gui, ImRect row)
	{
		DrawRunButtons(gui, row, 0, _columns);

		if (!UiWidgets.ActionButton(
			    gui,
			    Slot(gui, row, _columns - 1, _columns),
			    UiIcon.Back,
			    "Back",
			    Color.Style.Text.Strong,
			    true
		    ))
		{
			return;
		}

		Close();
	}

	/// <summary>Whether to close the recap, in place of the buttons. Keep Open is drawn first, so it has the focus.</summary>
	private void DrawQuestion(ImGui gui, ImRect upper, ImRect lower)
	{
		UiText.Centre(gui, _question, Color.Style.Text.Strong, upper, gui.Style.Layout.TextSize * _questionSize);

		if (UiWidgets.ActionButton(gui, Slot(gui, lower, 2, 3), UiIcon.Play, "Keep Open", Color.Style.Status.Positive, true))
		{
			Enter(RecapArea.Choice);
			return;
		}

		if (UiWidgets.ActionButton(
			    gui,
			    Slot(gui, lower, 1, 3),
			    UiIcon.Flag,
			    "Main Menu",
			    Color.Style.Text.Strong,
			    GameStateObserver.IsInOnlineLobby
		    ))
		{
			bool stops = IsRunning();

			Leave(() => GoToMainMenu(stops));
			return;
		}

		if (!UiWidgets.ActionButton(gui, Slot(gui, lower, 0, 3), UiIcon.Exit, "Close Recap", Color.Style.Status.Bad, true))
		{
			return;
		}

		Close();
	}

	private void DrawRestart(ImGui gui, ImRect row)
	{
		ImRect restart = Slot(gui, row, 0, _columns);

		if (!UiHold.Button(
			    gui,
			    restart,
			    "Hold Restart Hunt to restart the hunt",
			    () => UiWidgets.ActionButton(gui, restart, UiIcon.Restart, "Restart Hunt", Color.Style.Status.Positive, !IsDuel())
		    ) || IsDuel())
		{
			return;
		}

		bool runs = IsRunning();

		Leave(() => Restart(runs));
	}

	/// <summary>Who drove, what it came to, and the three counts counting up.</summary>
	private void DrawResult(ImGui gui, ImRect rect, float text)
	{
		UiColumn card = Card(gui, rect, "RESULT", Color.Zeepkist.Medal.AuthorText, text);
		float size = text * _cardText;

		DrawBestStamp(gui, rect);

		Left(gui, _report.PlayerName, Color.Style.Text.Strong, card.Row(1.4f), size * 1.4f);
		Left(gui, _report.Headline, Color.Zeepkist.Medal.AuthorText, card.Row(1.2f), size * 1.2f);
		card.Space(0.6f);
		DrawCounts(gui, card, size);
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

	/// <summary>Replay Recap and Share, from the column <paramref name="first" /> on.</summary>
	private void DrawRunButtons(ImGui gui, ImRect row, int first, int columns)
	{
		if (UiWidgets.ActionButton(
			    gui,
			    Slot(gui, row, first, columns),
			    UiIcon.Repeat,
			    "Replay Recap",
			    Color.Style.Text.Strong,
			    _report.Awards.Count > 0
		    ))
		{
			Begin(_run, _report, true, ShowsPast, _report.Awards);
			return;
		}

		if (!UiWidgets.ActionButton(
			    gui,
			    Slot(gui, row, first + 1, columns),
			    UiIcon.Share,
			    "Share",
			    Color.Style.Status.Info,
			    true
		    ))
		{
			return;
		}

		Share();
	}

	/// <summary>
	///     The picture a run is shared as, drawn for it and never scrolled: the result, the time and the rules, the
	///     levels, and every trophy and stat as a small calling card under them, all on one page. The player bar on
	///     top says who drove it, so the result keeps only its counts. Nothing fades in: the picture is taken a
	///     couple of frames after it is first drawn.
	/// </summary>
	private void DrawShareCard(ImGui gui, ImRect page)
	{
		float text = gui.Style.Layout.TextSize;
		float gap = UiMetrics.Gap(gui) * 2f;
		float barHeight = PlayerBar.Height(gui);
		float upperHeight = CardHeight(gui, UpperLines(_report), text);
		float levelsHeight = gui.GetRowHeight() * LevelsBar.Rows;
		ImRect bar = new(page.X, page.Top - barHeight, page.W, barHeight);
		ImRect upper = new(page.X, bar.Y - gap - upperHeight, page.W, upperHeight);
		ImRect levels = new(page.X, upper.Y - gap - levelsHeight, page.W, levelsHeight);
		ImRect cards = CardsUnder(gui, levels, gap);

		ImRect result = UiWidgets.CardColumn(gui, upper, 0, 3);

		PlayerBar.Draw(gui, bar, false);
		DrawCounts(gui, Card(gui, result, "RESULT", Color.Zeepkist.Medal.AuthorText, text), text * _cardText);
		DrawBestStamp(gui, result);
		DrawRows(
			gui,
			Card(gui, UiWidgets.CardColumn(gui, upper, 1, 3), "TIME & EFFORT", Color.Style.Text.Section, text),
			TimeRows(_report),
			text
		);
		DrawRules(gui, UiWidgets.CardColumn(gui, upper, 2, 3), text);
		LevelsBar.Draw(gui, levels, _report.Levels);
		CardsBar.Draw(gui, cards, _report.Cards);
		AwardChips.Draw(
			gui,
			new ImRect(page.X, page.Y, page.W, cards.Y - gap - page.Y),
			[.. _report.Trophies.Select(award => award.ForSharing()), .. _report.Stats]
		);
	}

	private void DrawStage(ImGui gui, ImRect page)
	{
		if (_sharing)
		{
			DrawShareCard(gui, page);
			return;
		}

		switch (_stage)
		{
			case RecapStage.Trophies:
				DrawReveal(gui, page);
				return;
			case RecapStage.Levels:
				DrawLevels(gui);
				return;
			default:
				DrawPages(gui, page);
				return;
		}
	}

	/// <summary>The tabs of the two pages after a hunt with others, over the page. LB and RB turn it too.</summary>
	private void DrawTabs(ImGui gui, ImRect page)
	{
		float height = TabsHeight(gui);

		if (height <= 0f || _area == RecapArea.Question)
		{
			return;
		}

		RecapPage picked = _page;

		gui.Layout.Push(ImAxis.Vertical, new ImRect(page.X + page.W * 0.25f, page.Top, page.W * 0.5f, height));

		try
		{
			picked = _tabs.Bar(gui, _pages, _page, page => page == RecapPage.Lobby ? "Lobby" : "You", _ => false);
		}
		finally
		{
			gui.Layout.Pop();
		}

		Turn(picked);
	}

	/// <summary>How many trophies the run earned of each tier, the rarest first, each in its tier's color.</summary>
	private void DrawTierCounts(ImGui gui, ImRect row, float most)
	{
		List<IGrouping<TrophyTier, RunAward>> tiers = _report.Trophies.GroupBy(award => award.Kind.Tier)
			.OrderByDescending(tier => tier.Key)
			.ToList();
		float size = UiText.Fit(gui, string.Join("   ", tiers.Select(TierCount)), most, row.W);
		float x = row.X;
		float gap = UiText.Width(gui, "   ", size);

		foreach (IGrouping<TrophyTier, RunAward> tier in tiers)
		{
			string count = TierCount(tier);
			float width = UiText.Width(gui, count, size);

			UiText.Draw(gui, count, TrophyCatalog.ColorOf(tier.Key), new ImRect(x, row.Y, width, row.H), size, 0f);
			x += width + gap;
		}
	}

	/// <summary>
	///     The run's stats in a row of their own, then every trophy as a card. A card opens the levels it was earned
	///     on.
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
			DrawAwardRow(gui, "STATS", _report.Stats);
			DrawAwardRow(gui, "TROPHIES", _report.Trophies);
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
	///     Next tier first, so the focus lands there while no card has come yet, then Skip - each only if the
	///     settings turn it on. Whichever there are stand together in the middle.
	/// </summary>
	private void DrawTrophyButtons(ImGui gui, ImRect row)
	{
		bool next = Plugin.Instance.MyConfig.RecapNextTier.Value;
		bool skipAllowed = SkipAllowed();
		int count = (next ? 1 : 0) + (skipAllowed ? 1 : 0);

		if (next && DrawNextTier(gui, Slot(gui, row, 0, count)))
		{
			return;
		}

		if (!skipAllowed)
		{
			return;
		}

		if (!UiWidgets.ActionButton(
			    gui,
			    Slot(gui, row, count - 1, count),
			    UiIcon.Skip,
			    "Skip to the overview",
			    Color.Style.Status.Info,
			    true
		    ))
		{
			return;
		}

		SkipTrophies();
	}

	/// <summary>The result, the time and the rules, coming in left to right.</summary>
	private void DrawUpper(ImGui gui, ImRect row, float text)
	{
		_resultFade.Begin(gui);
		DrawResult(gui, UiWidgets.CardColumn(gui, row, 0, 3), text);
		_resultFade.End(gui);

		_timeFade.Begin(gui);
		DrawRows(
			gui,
			Card(gui, UiWidgets.CardColumn(gui, row, 1, 3), "TIME & EFFORT", Color.Style.Text.Section, text),
			TimeRows(_report),
			text
		);
		_timeFade.End(gui);

		_rulesFade.Begin(gui);
		DrawRules(gui, UiWidgets.CardColumn(gui, row, 2, 3), text);
		_rulesFade.End(gui);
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

	/// <summary>Moves the controller to another area. The A or B that did it is spent, so it presses nothing there.</summary>
	private void Enter(RecapArea area)
	{
		_area = area;
		_focusPage = true;
		UiFocus.Reset();
	}

	/// <summary>The overview's parts fade in one after the other, or are all there at once.</summary>
	private void Fade(bool animate)
	{
		foreach (UiFadeIn fade in (UiFadeIn[])[_resultFade, _timeFade, _rulesFade, _levelsFade, _trophiesFade])
		{
			if (!animate)
			{
				fade.Settle();
				continue;
			}

			fade.Restart();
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

	private void Hold()
	{
		_heldLobby = _lobby;
		_heldReport = _report;
		_heldRun = _run;
	}

	/// <summary>Whether the recap is of a duel just played, which cannot be restarted.</summary>
	private bool IsDuel()
	{
		return _run?.Ctx?.Settings.Duel == true;
	}

	/// <summary>Whether the recap is of a multiplayer hunt someone else hosts.</summary>
	private bool IsGuest()
	{
		return _run is CommunityRun && !_hosted;
	}

	/// <summary>Whether it is previewed in Adjust UI: its buttons look like after a run, but the ways out only close it.</summary>
	private bool IsPreview()
	{
		return !ShowsPast && Plugin.Instance.Services.AdjustUi.Visible;
	}

	/// <summary>Whether the run's hunt still runs here, so there is one to stop.</summary>
	private bool IsRunning()
	{
		if (_run is CommunityRun run)
		{
			return run.Hunt != null;
		}

		return _run != null && _run == Plugin.Instance.Services.SoloRun;
	}

	/// <summary>Closes the recap, then does what the button says. In a preview it only closes.</summary>
	private void Leave(Action then)
	{
		bool preview = IsPreview();

		Hide();

		if (preview)
		{
			return;
		}

		then();
	}

	/// <summary>
	///     Whether B is kept from ending the recap: while the trophies come and in its first seconds, so
	///     it is not missed by accident. The setting to skip lifts it, and a preview is never locked.
	/// </summary>
	private bool Locked()
	{
		if (SkipAllowed() || IsPreview())
		{
			return false;
		}

		return _stage == RecapStage.Trophies || Time.unscaledTime - _openedAt < _lockedSeconds;
	}

	private void OpenAllLevels()
	{
		_award = null;
		_results.OpenLevels(_report.Levels);
		OpenLevelsStage();
	}

	private void OpenAward(RunAward award)
	{
		_award = award;
		_results.OpenAward(award);
		OpenLevelsStage();
	}

	private void OpenLevelsStage()
	{
		_stage = RecapStage.Levels;
		_area = RecapArea.Page;
		_focusPage = true;
	}

	/// <summary>The space between the header and the buttons, as wide as a menu in columns.</summary>
	private ImRect Page(ImGui gui, ImRect screen)
	{
		float line = gui.Style.Layout.TextSize * _lineHeight;
		float margin = UiMetrics.Margin(gui);
		float width = UiScreen.Wide(screen);
		float top = screen.Top - line * (_topSpace + _headerLines) - TabsHeight(gui);
		float bottom = screen.Y + ButtonHints.Height(gui) + ButtonsHeight(gui) + margin * 2f;

		return new ImRect(screen.X + (screen.W - width) * 0.5f, bottom, width, top - bottom);
	}

	/// <summary>The header on top and the buttons at the bottom stay put; the page between them is the stage.</summary>
	private void Paint(ImGui gui, ImRect screen, ImRect page)
	{
		if (Cancel())
		{
			return;
		}

		if (_sharing)
		{
			PaintShared(gui, screen, page);
			return;
		}

		DrawBackdrop(gui, screen);
		DrawHeader(gui, screen);

		ImRect buttons = Buttons(gui, screen, page);

		UiFocus.Mute(!ControllerOnPage || _push.Running);
		DrawPageClipped(gui, page);
		UiFocus.Mute(false);

		if (_report == null)
		{
			return;
		}

		DrawTabs(gui, page);
		DrawChoice(gui, page);
		UiFocus.Mute(!ControllerOnButtons);
		DrawButtons(gui, buttons);
		UiFocus.Mute(false);
		Dim(gui, page, buttons);
		ButtonHints.Draw(gui, screen, CancelWord(), "Close");
		UiScroll.Wheel(gui, page);
		UiScroll.Stick(gui);
	}

	/// <summary>
	///     The picture a run is shared as, from the page up to the top of the screen: over the ATH Menu's backdrop,
	///     its credit in the corner.
	/// </summary>
	private void PaintShared(ImGui gui, ImRect screen, ImRect page)
	{
		ModServices services = Plugin.Instance.Services;
		ImRect picture = new(page.X, page.Y, page.W, screen.Top - page.Y);

		UiScreen.MenuBackdrop(gui, screen, services.MenuBackground.Texture, services.MenuPattern.Texture);
		DrawHeader(gui, screen);
		DrawPageClipped(gui, page);
		UiScreen.Credit(gui, picture);
		_shareCard = ShareCapture.Pixels(gui, picture);
	}

	private void PlayPostponed()
	{
		if (_postponed == null || !Plugin.Instance.Services.Menu.Visible)
		{
			return;
		}

		RunReportView report = _postponed;

		_postponed = null;
		ShowPast(report);
	}

	private void PutBackHeld()
	{
		if (_heldReport == null)
		{
			return;
		}

		Show(_heldRun, _heldReport, false, _heldLobby);
		_heldLobby = null;
		_heldReport = null;
		_heldRun = null;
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

	/// <summary>
	///     Draws the overview alone until its picture is in the clipboard with its Discord text. The note
	///     that says so waits for the picture, so it is not in it.
	/// </summary>
	private void Share()
	{
		string text = ShareText.Of(_report);

		_sharing = true;
		_shownAt = float.NegativeInfinity;
		Plugin.Instance.StartCoroutine(ShareCapture.Take(() => _shareCard, text, Shared));
	}

	/// <summary>
	///     The picture is taken. A past run shared from the history makes way for the recap that was up
	///     before.
	/// </summary>
	private void Shared(bool copied)
	{
		_sharing = false;
		NoteShared(copied);

		if (!_sharingPast)
		{
			return;
		}

		_sharingPast = false;
		Hide();
		PutBackHeld();
	}

	/// <summary>The trophies are through: the overview comes in, its counts counting up from here.</summary>
	private void ShowOverview()
	{
		_stage = RecapStage.Overview;
		_area = RecapArea.Choice;
		_shownAt = Time.unscaledTime;
		_focusPage = true;
	}

	/// <summary>Whether the trophies can be skipped: a past run's always, as they were seen before.</summary>
	private bool SkipAllowed()
	{
		return ShowsPast || Plugin.Instance.MyConfig.RecapSkip.Value;
	}

	/// <summary>Straight to the overview, and a Mythic reveal's music stops with the trophies.</summary>
	private void SkipTrophies()
	{
		_sounds.StopMythic();
		ShowOverview();
	}

	/// <summary>
	///     B on the overview: out of its details or the question to the choice, and from there to the question. A past run's
	///     recap is a press away in the history, so it closes without one. True when B is spent.
	/// </summary>
	private bool StepOut()
	{
		if (_stage != RecapStage.Overview)
		{
			return false;
		}

		if (_area != RecapArea.Choice)
		{
			Enter(RecapArea.Choice);
			return true;
		}

		if (ShowsPast || Locked())
		{
			return false;
		}

		Enter(RecapArea.Question);
		_sounds.Question();
		return true;
	}

	private float TabsHeight(ImGui gui)
	{
		if (_lobby == null || _sharing || _stage != RecapStage.Overview)
		{
			return 0f;
		}

		return UiMetrics.ButtonHeight(gui) + UiMetrics.Gap(gui);
	}

	/// <summary>The stamp's thud, once, as it lands - not while the picture of the run is taken.</summary>
	private void ThudBest(float press)
	{
		if (_bestStamped || _sharing || press < 1f)
		{
			return;
		}

		_bestStamped = true;
		_sounds.PersonalBest();
	}

	/// <summary>The player's own page lies right of the lobby's: one pushes the other out. Both are fully there as they move.</summary>
	private void Turn(RecapPage page)
	{
		if (page == _page || _push.Running)
		{
			return;
		}

		_page = page;
		_area = RecapArea.Choice;
		_push.Start(page == RecapPage.Own);
		UiFocus.Reset();

		if (!_ownSeen)
		{
			_ownSeen = true;
			_shownAt = Time.unscaledTime;
		}

		Fade(false);
	}
}
