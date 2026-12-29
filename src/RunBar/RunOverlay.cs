using System;
using System.Collections.Generic;
using AuthorTimeHunting.LevelCard;
using AuthorTimeHunting.QuickEdit;
using AuthorTimeHunting.States;
using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.Util;
using Imui.Controls;
using Imui.Core;
using Imui.Style;
using UnityEngine;
using ZeepSDK.UI;
using Logger = AuthorTimeHunting.Util.Logger;

namespace AuthorTimeHunting.RunBar;

/// <summary>
///     The Hunt Bar: the score, the time left, what a skip costs and the timeline - as a band along an edge
///     (<see cref="RunBarRow" />), down a side (<see cref="RunBarColumn" />) or as an L around a corner, wherever
///     the settings put it (<see cref="RunBarPlacement" />). Moving the mouse slides the Hunt Controls out; the level
///     itself is the <see cref="LevelCard" />'s. Once the run is over the controls stay out.
/// </summary>
public class RunOverlay : IZeepGUIDrawer
{
	private const string _windowTitle = "ATH Run Bar";

	private const ImWindowFlag _windowFlags =
		ImWindowFlag.NoTitleBar | ImWindowFlag.NoCloseButton | ImWindowFlag.NoMovingAndResizing;

	private const float _widthFraction = 0.34f;
	private const float _minWidth = 520f;
	private const float _maxWidth = 760f;

	/// <summary>What the clock says once it has run out mid-attempt. Seven segments cannot write it.</summary>
	private const string _overtimeWord = "OVERTIME";

	/// <summary>The second window, the corner's side arm.</summary>
	private const string _armTitle = "ATH Run Bar Skips";

	/// <summary>How wide the Corner layout's side arm is.</summary>
	private const float _armFraction = 0.14f;

	private const float _minArm = 260f;
	private const float _maxArm = 320f;

	/// <summary>The room the side arm keeps free beside the rule code for its copy button, in rows.</summary>
	private const float _copyRoomRows = 1.5f;

	/// <summary>How much of the bar's width the score and the skip take. The clock gets the middle.</summary>
	private const float _scoreShare = 0.32f;

	private const float _skipShare = 0.3f;

	/// <summary>How tall the timeline under the bar is, in rows.</summary>
	private const float _timelineRows = 0.22f;

	/// <summary>How tall the hour's digits are, as a share of the bar's two rows.</summary>
	private const float _digitHeight = 0.62f;

	/// <summary>
	///     While a message shows or a snipe window is open, the clock's place holds two lines: how tall the lower one
	///     is, and the digits of each, as shares of the place.
	/// </summary>
	private const float _lowerLineShare = 0.58f;

	private const float _lowerDigitHeight = 0.48f;

	private const float _liftedDigitHeight = 0.36f;

	/// <summary>How long the clock takes to move up for the lower line, and back.</summary>
	private const float _liftSeconds = 0.3f;

	private const string _snipeWord = "SNIPE";

	/// <summary>How big the light in front of the clock is, as a share of its digits.</summary>
	private const float _lightShare = 0.48f;

	/// <summary>How small a message in segments may get to fit its line; a longer one is written in the font.</summary>
	private const float _smallestSegments = 0.6f;

	/// <summary>How often the clock switches between yellow and green at half time, per second.</summary>
	private const float _halfTimeBlinks = 2f;

	/// <summary>How often a paused clock blinks, per second.</summary>
	private const float _pauseBlinks = 1.5f;

	/// <summary>How long the controls take to slide all the way out, or back in.</summary>
	private const float _revealSeconds = 0.18f;

	/// <summary>How long the made-up bar stays after the pointer has left the place picker.</summary>
	private const float _previewSeconds = 0.3f;


	/// <summary>How long a new author medal's count stays green, and how long it then takes to fade back.</summary>
	private const float _flashSeconds = 0.85f;

	private const float _settleSeconds = 0.8f;

	/// <summary>One blink a second, lit for most of it. A recording light, not a turn signal.</summary>
	private const float _blinkOnFraction = 0.6f;

	/// <summary>How far the clock has moved up for the lower line: 0 in its place, 1 all the way.</summary>
	private static float _lift;

	/// <summary>The Vertical and Horizontal layouts, which are one band rather than a window.</summary>
	private readonly RunBarColumn _column;

	/// <summary>First of the run's windows to come in.</summary>
	private readonly UiFadeIn _fade = new(0.5f);

	private readonly MedalArt _medals;

	/// <summary>Whether the mouse is in use, which brings the controls out. Over the bar they stay out regardless.</summary>
	private readonly PointerActivity _pointer = new();

	private readonly RunBarRow _row;

	/// <summary>When the author medal count last went up.</summary>
	private float _authorGained = float.NegativeInfinity;

	/// <summary>The author medal count last seen, or -1 before the first; a rise is what flashes.</summary>
	private int _authorMedals = -1;

	private bool _mouseOverArm;

	private bool _mouseOverWindow;

	/// <summary>Until when the made-up bar shows.</summary>
	private float _previewUntil;

	/// <summary>How far the controls are out: 0 hidden under the bar, 1 all the way out.</summary>
	private float _reveal;

	public RunOverlay(MedalArt medals)
	{
		_medals = medals;
		_column = new RunBarColumn(medals);
		_row = new RunBarRow(medals);
	}

	/// <summary>Starting a hunt arms the bar; the first level is what puts it on screen.</summary>
	public IHuntRun ActiveRun
	{
		get;
		set
		{
			field = value;
			RunMessage.Clear();

			if (value != null)
			{
				Visible = true;
			}
		}
	}

	public bool Visible { get; set; }

	/// <summary>
	///     How much room the bar takes with the Hunt Controls all the way out, so nothing has to move when they come;
	///     nothing while it is not on screen. The Level Card's windows sharing its place go after it.
	/// </summary>
	public Vector2 Footprint { get; private set; }

	/// <summary>Whether the made-up bar is up: while its place is being picked and no hunt runs.</summary>
	public bool Previewing => ActiveRun == null && Time.unscaledTime < _previewUntil;

	public void OnZeepGUI(ImGui gui)
	{
		UiTheme.Read(gui);
		Footprint = Vector2.zero;

		if ((!Visible && !Previewing) || !Plugin.Instance.MyConfig.ShowRunBar.Value)
		{
			return;
		}

		try
		{
			Draw(gui);
		}
		catch (Exception e)
		{
			Logger.LogError($"RunOverlay: Draw failed, hiding it: {e.Message}\n{e.StackTrace}");
			Visible = false;
		}
	}

	/// <summary>
	///     The hour, big and centered as a digital display, with the light that says it is running in front of it.
	///     Shared with the <see cref="RunBarRow" /> and the <see cref="RunBarColumn" />. In overtime it is a word. A
	///     message or an open snipe window takes its place, and it moves up over it, smaller.
	/// </summary>
	public static void DrawClock(ImGui gui, RunHudView view, ImRect rect)
	{
		RunMessage.Tick();
		UiSpotlight.Draw(gui, rect, HudSpot.Timer);

		bool lifted = RunMessage.Shown || view.SnipeLeft != null;

		_lift = Mathf.MoveTowards(_lift, lifted ? 1f : 0f, Time.unscaledDeltaTime / _liftSeconds);

		float ease = UiMotion.Ease(_lift);
		float height = rect.H * Mathf.Lerp(1f, 1f - _lowerLineShare, ease);
		float digits = rect.H * Mathf.Lerp(_digitHeight, _liftedDigitHeight, ease);
		ImRect upper = new(rect.X, rect.Top - height, rect.W, height);

		DrawLowerLine(gui, view, new ImRect(rect.X, rect.Y, rect.W, rect.H * _lowerLineShare),
			rect.H * _lowerDigitHeight * ease);

		if (view.Overtime && !view.Over)
		{
			DrawOvertime(gui, upper, digits);
			return;
		}

		DrawTime(gui, view, upper, digits);
	}

	/// <summary>The message while one shows, else the open snipe window.</summary>
	private static void DrawLowerLine(ImGui gui, RunHudView view, ImRect rect, float digits)
	{
		if (RunMessage.Shown)
		{
			DrawMessage(gui, rect, digits);
			return;
		}

		DrawSnipe(gui, view, rect, digits);
	}

	/// <summary>
	///     The message in segments like the clock's, or in the font if it has other characters, like a player's name can,
	///     or is so long that segments would get too small to read.
	/// </summary>
	private static void DrawMessage(ImGui gui, ImRect rect, float digits)
	{
		string text = RunMessage.Text;
		float fit = Mathf.Min(1f, rect.W / Mathf.Max(1f, UiSegmentLetters.Width(text, digits)));

		if (fit < _smallestSegments || !UiSegmentLetters.CanWrite(text))
		{
			UiText.Draw(gui, text, RunMessage.Colour, rect, digits, 0.5f);
			return;
		}

		UiSegmentLetters.Draw(gui, rect, text, RunMessage.Colour, digits * fit);
	}

	/// <summary>
	///     The run's time, <paramref name="digits" /> tall and centered in the line, its light in front of it.
	/// </summary>
	private static void DrawTime(ImGui gui, RunHudView view, ImRect rect, float digits)
	{
		float light = digits * _lightShare;
		float gap = gui.Style.Layout.InnerSpacing;
		float text = Mathf.Min(UiSegments.Width(view.TimeLeft, digits), rect.W - (light + gap) * 2f);
		float x = rect.Center.x - text * 0.5f;

		DrawLive(gui, new ImRect(x - gap - light, rect.Y, light, rect.H), view);
		UiSegments.Draw(gui, new ImRect(x, rect.Y + (rect.H - digits) * 0.5f, text, digits),
			view.TimeLeft, ClockColour(view), Color.Style.Surface.Segment);
	}

	/// <summary>
	///     "SNIPE 0:18" in red segments like a message, <paramref name="digits" /> tall or as small as the line needs.
	///     Nothing while no window is open.
	/// </summary>
	private static void DrawSnipe(ImGui gui, RunHudView view, ImRect rect, float digits)
	{
		if (view.SnipeLeft == null)
		{
			return;
		}

		float gap = gui.Style.Layout.InnerSpacing * 2f;
		float natural = UiSegmentLetters.Width(_snipeWord, digits) + UiSegments.Width(view.SnipeLeft, digits);
		float size = digits * Mathf.Min(1f, (rect.W - gap) / Mathf.Max(1f, natural));
		float word = UiSegmentLetters.Width(_snipeWord, size);
		float time = UiSegments.Width(view.SnipeLeft, size);
		float x = rect.Center.x - (word + gap + time) * 0.5f;

		UiSegmentLetters.Draw(gui, new ImRect(x, rect.Y, word, rect.H), _snipeWord, Color.Style.Status.Alert, size);
		UiSegments.Draw(gui, new ImRect(x + word + gap, rect.Center.y - size * 0.5f, time, size), view.SnipeLeft,
			Color.Style.Status.Alert, Color.Style.Surface.Segment);
	}

	/// <summary>Puts a made-up bar on screen for a moment, so its place can be picked while it is seen.</summary>
	public void Preview()
	{
		_previewUntil = Time.unscaledTime + _previewSeconds;
	}

	/// <summary>Fades the bar in whenever a level puts it back on screen, in its Scale and Font.</summary>
	private void Draw(ImGui gui)
	{
		IHuntRun run = ActiveRun;
		RunHudView view = Previewing ? RunHudView.Preview() : RunHudView.ForFrame(run);

		if (view == null)
		{
			return;
		}

		PluginConfig config = Plugin.Instance.MyConfig;
		ImStyleSheet previous = gui.Style;

		UiScale.Push(gui, UiScale.Factor(config.RunBarScale.Value), UiScale.Factor(config.RunBarFont.Value));
		_fade.Begin(gui);

		try
		{
			DrawWindow(gui, run, view);
		}
		finally
		{
			_fade.End(gui);
			gui.Style = previous;
		}
	}

	/// <summary>
	///     The bar in the shape the settings pick. The controls sit next to it inside its window, so growing the
	///     window while the mouse is in use is what slides them into view.
	/// </summary>
	private void DrawWindow(ImGui gui, IHuntRun run, RunHudView view)
	{
		PluginConfig config = Plugin.Instance.MyConfig;
		HudLayout layout = config.RunBarLayout.Value;
		HudVertical vertical = RunBarPlacement.Row(layout, config.RunBarVertical.Value);
		HudHorizontal horizontal = RunBarPlacement.Column(layout, config.RunBarHorizontal.Value);

		_mouseOverWindow = _mouseOverWindow && layout == HudLayout.Corner;
		_mouseOverArm = _mouseOverArm && layout == HudLayout.Corner;

		bool overPills = (layout == HudLayout.Vertical && _column.MouseOver)
		                 || (layout == HudLayout.Horizontal && _row.MouseOver);
		bool wanted = _pointer.Active() || _mouseOverWindow || _mouseOverArm || overPills || view.Over;

		_reveal = Mathf.MoveTowards(_reveal, wanted ? 1f : 0f, Time.unscaledDeltaTime / _revealSeconds);
		Footprint = layout switch
		{
			HudLayout.Vertical => RunBarColumn.Footprint(gui, view),
			HudLayout.Corner => CornerFootprint(gui, view),
			_ => RunBarRow.Footprint(gui, view)
		};

		switch (layout)
		{
			case HudLayout.Vertical:
				_column.Draw(gui, run, view, vertical, horizontal, _reveal, AuthorColour(gui, view.AuthorMedals));
				return;
			case HudLayout.Corner:
				DrawCorner(gui, run, view, vertical, horizontal);
				return;
			default:
				_row.Draw(gui, run, view, vertical, horizontal, _reveal, AuthorColour(gui, view.AuthorMedals));
				return;
		}
	}

	/// <summary>
	///     The L around a corner, in two windows: score and clock along the edge, the skips down the side under the
	///     clock, and the controls sliding out of the side.
	/// </summary>
	private void DrawCorner(ImGui gui, IHuntRun run, RunHudView view, HudVertical vertical,
		HudHorizontal horizontal)
	{
		float bar = BarHeight(gui);
		float skips = gui.GetRowHeight() * 2f;
		float drawer = DrawerRoom(gui);
		float width = UiMetrics.Width(gui, _widthFraction, _minWidth, _maxWidth) * (1f - _skipShare);

		ImRect edge = RunBarPlacement.Place(gui, vertical, horizontal, width, bar + Chrome(gui), bar + Chrome(gui));
		ImRect side = RunBarPlacement.SideArm(edge, vertical, horizontal, ArmWidth(gui),
			skips + drawer + CodeRoom(gui, view, UiMotion.Ease(_reveal)) + Chrome(gui), gui.Style.Layout.Spacing);

		DrawEdgeArm(gui, view, edge, horizontal == HudHorizontal.Left);
		DrawSideArm(gui, run, view, side, vertical == HudVertical.Bottom, drawer, skips);
	}

	/// <summary>The L's two arms together: the one along the edge, and the skips and the Hunt Controls under it.</summary>
	private static Vector2 CornerFootprint(ImGui gui, RunHudView view)
	{
		float edge = UiMetrics.Width(gui, _widthFraction, _minWidth, _maxWidth) * (1f - _skipShare);
		float bar = BarHeight(gui) + Chrome(gui);
		float drawer = ControlPanel.DrawerHeight(gui) + gui.Style.Layout.Spacing;
		float side = gui.GetRowHeight() * 2f + drawer + CodeRoom(gui, view, 1f) + Chrome(gui);

		return new Vector2(Mathf.Max(edge, ArmWidth(gui)), bar + gui.Style.Layout.Spacing + side);
	}

	private void DrawEdgeArm(ImGui gui, RunHudView view, ImRect rect, bool left)
	{
		if (!BeginBar(gui, rect))
		{
			return;
		}

		try
		{
			UiWarningFrame.Draw(gui, rect, gui.Style.Window.Box.BorderRadius.TopLeft, view);
			QuickEditFrame.Draw(gui, rect, gui.Style.Window.Box.BorderRadius.TopLeft, HudTarget.RunBar);
			DrawArm(gui, view, gui.AddLayoutRect(gui.GetLayoutWidth(), BarHeight(gui)), left);
		}
		finally
		{
			gui.EndWindow();
		}
	}

	private void DrawSideArm(ImGui gui, IHuntRun run, RunHudView view, ImRect rect, bool bottom, float drawer,
		float skips)
	{
		if (!BeginArm(gui, rect))
		{
			return;
		}

		try
		{
			UiWarningFrame.Draw(gui, rect, gui.Style.Window.Box.BorderRadius.TopLeft, view);
			QuickEditFrame.Draw(gui, rect, gui.Style.Window.Box.BorderRadius.TopLeft, HudTarget.RunBar);
			float code = CodeRoom(gui, view, UiMotion.Ease(_reveal));
			ImRect content = LayoutBar(gui, bottom, drawer + code, skips);

			DrawSkips(gui, view, content);
			DrawControls(gui, run, view, content, bottom);
			DrawCode(gui, view, new ImRect(content.X, bottom ? content.Top + drawer : content.Y - drawer - code,
				content.W, code), bottom);
		}
		finally
		{
			gui.EndWindow();
		}
	}

	/// <summary>The bar's window, as see-through as the settings say. False while Imui does not draw it.</summary>
	private bool BeginBar(ImGui gui, ImRect rect)
	{
		bool open = true;

		ImStyleWindow style = UiWindow.Translucent(gui, Opacity());
		bool began = gui.BeginWindow(_windowTitle, ref open, ref _mouseOverWindow, rect, _windowFlags);

		gui.Style.Window = style;

		return began;
	}

	/// <summary>The same for the corner's side arm, the bar's second window.</summary>
	private bool BeginArm(ImGui gui, ImRect rect)
	{
		bool open = true;

		ImStyleWindow style = UiWindow.Translucent(gui, Opacity());
		bool began = gui.BeginWindow(_armTitle, ref open, ref _mouseOverArm, rect, _windowFlags);

		gui.Style.Window = style;

		return began;
	}

	private static float Opacity()
	{
		return Plugin.Instance.MyConfig.RunBarOpacity.Value / 100f;
	}

	/// <summary>How much room the controls take right now, growing with how far they are out.</summary>
	private float DrawerRoom(ImGui gui)
	{
		return (ControlPanel.DrawerHeight(gui) + gui.Style.Layout.Spacing) * UiMotion.Ease(_reveal);
	}

	/// <summary>What a window needs around what it holds.</summary>
	private static float Chrome(ImGui gui)
	{
		return UiMetrics.ContentPadding(gui) + 1f;
	}

	/// <summary>The bar's place in the window. At the bottom the drawer's room comes first, so the bar stays below it.</summary>
	private static ImRect LayoutBar(ImGui gui, bool bottom, float drawer, float height)
	{
		if (bottom)
		{
			gui.AddLayoutRect(gui.GetLayoutWidth(), drawer);
		}

		return gui.AddLayoutRect(gui.GetLayoutWidth(), height);
	}

	/// <summary>
	///     The controls, placed next to the bar whether or not the window is tall enough yet to show them: under it
	///     at the top of the screen, over it at the bottom. Not drawn at all while fully hidden, so a button cannot be
	///     clicked through the bar's edge.
	/// </summary>
	private void DrawControls(ImGui gui, IHuntRun run, RunHudView view, ImRect bar, bool bottom)
	{
		if (_reveal <= 0f)
		{
			return;
		}

		float height = ControlPanel.DrawerHeight(gui);
		float gap = gui.Style.Layout.Spacing;
		float y = bottom ? bar.Top + gap : bar.Y - gap - height;

		float room = DrawerRoom(gui);

		gui.Canvas.PushClipRect(new ImRect(bar.X, bottom ? bar.Top : bar.Y - room, bar.W, room));

		try
		{
			ControlPanel.Drawer(gui, new ImRect(bar.X, y, bar.W, height), run, view);
		}
		finally
		{
			gui.Canvas.PopClipRect();
		}
	}

	/// <summary>The rule code at the side arm's outer end, with its copy button once the controls are out.</summary>
	private void DrawCode(ImGui gui, RunHudView view, ImRect room, bool bottom)
	{
		float height = room.H - gui.Style.Layout.Spacing;

		RunBarCode.DrawBeside(gui, new ImRect(room.X, bottom ? room.Top - height : room.Y, room.W, height), view,
			CodeLines(gui, view), UiMotion.Ease(_reveal));
	}

	/// <summary>How much room the rule code and the gap in front of it take in the side arm.</summary>
	private static float CodeRoom(ImGui gui, RunHudView view, float ease)
	{
		float code = RunBarCode.BesideSize(gui, CodeLines(gui, view), ease).y;

		return code <= 0f ? 0f : code + gui.Style.Layout.Spacing;
	}

	/// <summary>The rule code in lines that leave room for the copy button, so nothing breaks anew when it comes.</summary>
	private static List<string> CodeLines(ImGui gui, RunHudView view)
	{
		float width = ArmWidth(gui) - gui.Style.Window.ContentPadding.Horizontal - gui.GetRowHeight() * _copyRoomRows;

		return RunBarCode.Lines(gui, view, width);
	}

	/// <summary>The corner's arm along the edge: the score and the clock, the clock at the corner's end, the timeline under both.</summary>
	private void DrawArm(ImGui gui, RunHudView view, ImRect content, bool left)
	{
		float row = gui.GetRowHeight();
		float gap = gui.Style.Layout.Spacing;
		float timeline = row * _timelineRows;
		float y = content.Y + timeline + gap;

		float scoreWidth = content.W * _scoreShare / (1f - _skipShare);
		float clockWidth = content.W - scoreWidth - gap * 2f;
		float scoreX = left ? content.X + clockWidth + gap * 2f : content.X;
		float clockX = left ? content.X : content.X + scoreWidth + gap * 2f;

		DrawScore(gui, view, new ImRect(scoreX, y, scoreWidth, row * 2f));
		Divider(gui, Mathf.Max(scoreX, clockX) - gap, y, row);
		DrawClock(gui, view, new ImRect(clockX, y, clockWidth, row * 2f));

		UiWidgets.Timeline(gui, new ImRect(content.X, content.Y, content.W, timeline), view.Timeline, view.Minute);
	}

	/// <summary>"OVERTIME" where the hour was, blinking yellow like a paused clock.</summary>
	private static void DrawOvertime(ImGui gui, ImRect rect, float digits)
	{
		Color32 colour = Color32.Lerp(Color.Style.Status.Warning, Color.Style.Surface.Track, PauseBlink());

		UiText.Draw(gui, _overtimeWord, colour, rect, digits, 0.5f);
	}

	/// <summary>
	///     A paused clock blinks yellow, so a stopped hour cannot be mistaken for a running one. At half time it blinks
	///     yellow and green. A run that is over keeps its zero, dimmed.
	/// </summary>
	private static Color32 ClockColour(RunHudView view)
	{
		if (view.Over)
		{
			return Color.Style.Text.Muted;
		}

		if (view.Paused)
		{
			return Color32.Lerp(Color.Style.Status.Close, Color.Style.Surface.Track, PauseBlink());
		}

		return RunMessage.ShowsHalfTime ? HalfTimeColour() : view.TimeColour;
	}

	private static Color32 HalfTimeColour()
	{
		bool yellow = Time.unscaledTime * _halfTimeBlinks % 1f < 0.5f;

		return yellow ? Color.Style.Status.Close : Color.Style.Status.Positive;
	}

	/// <summary>0 lit, 1 dark, swinging between them <see cref="_pauseBlinks" /> times a second.</summary>
	private static float PauseBlink()
	{
		return (Mathf.Sin(Time.unscaledTime * _pauseBlinks * 2f * Mathf.PI) + 1f) * 0.35f;
	}

	/// <summary>
	///     The dot a live broadcast puts in the corner: on for most of every second, hard edges both ways.
	///     Unscaled time, so the game slowing down cannot stretch the second. Paused, it is a pause sign; once the
	///     run is over, the finish flag.
	/// </summary>
	private static void DrawLive(ImGui gui, ImRect rect, RunHudView view)
	{
		ImRect dot = new(rect.X, rect.Center.y - rect.W * 0.5f, rect.W, rect.W);

		if (view.Over)
		{
			UiIcons.Draw(gui, dot, UiIcon.Flag, Color.Style.Text.Strong);

			return;
		}

		if (view.Paused)
		{
			UiIcons.Draw(gui, dot, UiIcon.Pause, Color32.Lerp(Color.Style.Status.Close, Color.Style.Surface.Track,
				PauseBlink()));

			return;
		}

		if (!view.Running)
		{
			UiIcons.Draw(gui, dot, UiIcon.Stop, Color.Style.Text.Muted);

			return;
		}

		if (Time.unscaledTime % 1f > _blinkOnFraction)
		{
			return;
		}

		gui.Canvas.Circle(dot.Center, dot.H * 0.25f, Color.Style.Status.Alert);
	}

	/// <summary>The target medals, the skip medals if there are any, and the penalties so far, side by side.</summary>
	private void DrawScore(ImGui gui, RunHudView view, ImRect rect)
	{
		float row = rect.H * 0.5f;
		int counts = RunBarBand.MedalCounts(view);
		float column = rect.W / counts;
		float penalties = rect.X + column * (counts - 1);
		float y = rect.Y + row * 0.5f;

		UiWidgets.Medal(gui, Icon(rect.X, y, row), _medals.Of(view.Goal), Color.Zeepkist.Medal.Author);
		DrawCount(gui, new ImRect(rect.X, y, column, row), view.AuthorMedals, AuthorColour(gui, view.AuthorMedals));

		UiIcons.Draw(gui, Icon(penalties, y, row), UiIcon.Skull, Tint(gui, view.Penalties, Color.Style.Status.Penalty));
		DrawCount(gui, new ImRect(penalties, y, column, row), view.Penalties, Color.Style.Status.Penalty);
		UiSpotlight.Draw(gui, new ImRect(rect.X, rect.Y, column, rect.H), HudSpot.Target);
		UiSpotlight.Draw(gui, rect, HudSpot.Score);

		if (!view.HasSkipMedal)
		{
			return;
		}

		UiWidgets.Medal(gui, Icon(rect.X + column, y, row), _medals.Of(view.SkipMedal), Color.Zeepkist.Medal.Gold);
		DrawCount(gui, new ImRect(rect.X + column, y, column, row), view.GoldMedals, Color.Zeepkist.Medal.Gold);
	}

	/// <summary>Skip, with what it would cost, over Broken.</summary>
	private void DrawSkips(ImGui gui, RunHudView view, ImRect rect)
	{
		ControlPanel.Skips(gui, rect, view, _medals);
	}

	/// <summary>The square an icon of a count sits in, at the left of its third.</summary>
	private static ImRect Icon(float x, float y, float row)
	{
		float size = row * 0.85f;

		return new ImRect(x, y + (row - size) * 0.5f, size, size);
	}

	/// <summary>The author count's color: green for a moment after a new medal, then back to its own.</summary>
	private Color32 AuthorColour(ImGui gui, int count)
	{
		Track(count);

		float since = Time.unscaledTime - _authorGained;
		float green = 1f - Mathf.Clamp01((since - _flashSeconds) / _settleSeconds);

		return Color32.Lerp(Tint(gui, count, Color.Zeepkist.Medal.AuthorText), Color.Style.Status.Positive, green);
	}

	/// <summary>Notes a rise in the author medals. The first count of a run, or a lower one, is just taken.</summary>
	private void Track(int count)
	{
		if (count == _authorMedals)
		{
			return;
		}

		bool gained = _authorMedals >= 0 && count > _authorMedals;

		_authorMedals = count;

		if (!gained)
		{
			return;
		}

		_authorGained = Time.unscaledTime;
	}

	/// <summary>The number to the right of a count's icon, in the clock's digits. A zero is drawn muted.</summary>
	private static void DrawCount(ImGui gui, ImRect rect, int count, Color32 colour)
	{
		float offset = rect.H * 0.85f + gui.Style.Layout.InnerSpacing;
		float height = gui.GetRowHeight() * RunBarBand.DigitRows;
		string text = UiNumbers.Text(count);
		float width = Mathf.Min(UiSegments.Width(text, height), rect.W - offset);

		UiSegments.Draw(gui, new ImRect(rect.X + offset, rect.Center.y - height * 0.5f, width, height), text,
			Tint(gui, count, colour), Color.Style.Surface.Segment);
	}

	private static Color32 Tint(ImGui gui, int count, Color32 colour)
	{
		return count == 0 ? UiText.Muted(gui) : colour;
	}

	/// <summary>The hairline between two columns, a little shorter than they are.</summary>
	private static void Divider(ImGui gui, float x, float y, float row)
	{
		gui.Canvas.Rect(new ImRect(x, y + row * 0.15f, 1f, row * 1.7f), Color.Style.Surface.Track);
	}

	/// <summary>Two rows of text and the timeline.</summary>
	private static float BarHeight(ImGui gui)
	{
		float row = gui.GetRowHeight();

		return row * 2f + gui.Style.Layout.Spacing + row * _timelineRows;
	}

	private static float ArmWidth(ImGui gui)
	{
		return UiMetrics.Width(gui, _armFraction, _minArm, _maxArm);
	}
}
