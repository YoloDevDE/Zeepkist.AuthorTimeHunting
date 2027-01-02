using System;
using System.Collections.Generic;
using AuthorTimeHunting.LevelCard;
using AuthorTimeHunting.QuickEdit;
using AuthorTimeHunting.Service;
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
///     itself is the <see cref="LevelCard" />'s. Once the run is over the controls stay out. Compact, it is only the
///     clock while an attempt is driven.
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

	/// <summary>The same with the free skips as a fourth count.</summary>
	private const float _wideScoreShare = 0.37f;

	private const float _skipShare = 0.3f;

	/// <summary>How tall the timeline under the bar is, in rows.</summary>
	private const float _timelineRows = 0.22f;

	/// <summary>How tall the hour's digits are, as a share of the bar's two rows.</summary>
	private const float _digitHeight = 0.62f;

	/// <summary>How big the light in front of the clock is, as a share of its digits.</summary>
	private const float _lightShare = 0.48f;

	/// <summary>How often the clock switches between yellow and green at half time, per second.</summary>
	private const float _halfTimeBlinks = 2f;

	/// <summary>How often a paused clock blinks, per second.</summary>
	private const float _pauseBlinks = 1.5f;

	/// <summary>How long the controls take to slide all the way out, or back in.</summary>
	private const float _revealSeconds = 0.18f;

	/// <summary>How long what Compact leaves out takes to tuck away, or to come back.</summary>
	private const float _compactSeconds = 0.25f;

	/// <summary>How long the made-up bar stays after the pointer has left the place picker.</summary>
	private const float _previewSeconds = 0.3f;

	/// <summary>How long a new author medal's count stays green, and how long it then takes to fade back.</summary>
	private const float _flashSeconds = 0.85f;

	private const float _settleSeconds = 0.8f;

	/// <summary>One blink a second, lit for most of it. A recording light, not a turn signal.</summary>
	private const float _blinkOnFraction = 0.6f;

	/// <summary>The Vertical and Horizontal layouts, which are one band rather than a window.</summary>
	private readonly RunBarColumn _column;

	/// <summary>First of the hunt's windows to come in.</summary>
	private readonly UiFadeIn _fade = new(0.5f);

	private readonly MedalArt _medals;

	/// <summary>Whether the mouse is in use, which brings the controls out. Over the bar they stay out regardless.</summary>
	private readonly PointerActivity _pointer = new();

	private readonly RunBarRow _row;

	/// <summary>When the author medal count last went up.</summary>
	private float _authorGained = float.NegativeInfinity;

	/// <summary>The author medal count last seen, or -1 before the first; a rise is what flashes.</summary>
	private int _authorMedals = -1;

	/// <summary>How far what Compact leaves out is tucked away: 0 all out, 1 only the clock, the timeline and the rule code.</summary>
	private float _compact;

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
			VoteMessage.Clear();

			if (value != null)
			{
				Visible = true;
			}
		}
	}

	public bool Visible { get; set; }

	public RunBarPose Pose { get; set; }

	/// <summary>
	///     How much room the bar takes with the Hunt Controls all the way out, so nothing has to move when they come;
	///     nothing while it is not on screen. The Level Card's windows sharing its place go after it.
	/// </summary>
	public Vector2 Footprint { get; private set; }

	/// <summary>Where the bar stands with all that is out under it, or null while it is hidden or not Horizontal.</summary>
	public ImRect? Row =>
		Footprint.y > 0f && Plugin.Instance.MyConfig.RunBarLayout.Value == HudLayout.Horizontal ? _row.Place : null;

	/// <summary>Whether the made-up bar is up: while its place is being picked and no hunt runs.</summary>
	public bool Previewing => ActiveRun == null && Time.unscaledTime < _previewUntil;

	/// <summary>
	///     The hour, big and centered as a digital display, with the light that says it is running in front of it.
	///     Shared with the <see cref="RunBarRow" /> and the <see cref="RunBarColumn" />. An overtime without a clock is a word.
	/// </summary>
	public static void DrawClock(ImGui gui, RunHudView view, ImRect rect)
	{
		float digits = rect.H * _digitHeight;

		UiSpotlight.Draw(gui, rect, HudSpot.Timer);

		if (view.Overtime && !view.CountsOvertime && !view.Over)
		{
			DrawOvertime(gui, rect, digits);
			return;
		}

		DrawTime(gui, view, rect, digits);
	}

	/// <summary>A hunt starts, so the bar fades in once. After that it comes and goes at once.</summary>
	public void FadeIn()
	{
		_fade.Restart();
	}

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

	/// <summary>Puts a made-up bar on screen for a moment, so its place can be picked while it is seen.</summary>
	public void Preview()
	{
		_previewUntil = Time.unscaledTime + _previewSeconds;
	}

	private static float ArmWidth(ImGui gui)
	{
		return UiMetrics.Width(gui, _armFraction, _minArm, _maxArm);
	}

	/// <summary>Two rows of text and the timeline.</summary>
	private static float BarHeight(ImGui gui)
	{
		float row = gui.GetRowHeight();

		return row * 2f + gui.Style.Layout.Spacing + row * _timelineRows;
	}

	/// <summary>What a window needs around what it holds.</summary>
	private static float Chrome(ImGui gui)
	{
		return UiMetrics.ContentPadding(gui) + 1f;
	}

	/// <summary>
	///     A paused clock blinks yellow, so a stopped hour cannot be mistaken for a running one. At half time it blinks
	///     yellow and green. A run that is over is dimmed.
	/// </summary>
	private static Color32 ClockColour(RunHudView view)
	{
		if (view.Over)
		{
			return Color.Style.Text.Muted;
		}

		if (view.Paused)
		{
			return Color32.Lerp(Color.Style.Clock.Paused, Color.Style.Surface.Track, PauseBlink());
		}

		return RunMessage.ShowsHalfTime ? HalfTimeColour() : view.TimeColour;
	}

	/// <summary>What the score leaves the clock on that arm.</summary>
	private static float ClockWidth(ImGui gui, RunHudView view)
	{
		float share = RunBarBand.MedalCounts(view) > 3 ? _wideScoreShare : _scoreShare;

		return InnerWidth(gui) * (1f - share / (1f - _skipShare)) - gui.Style.Layout.Spacing * 2f;
	}

	/// <summary>The rule code in lines that leave room for the copy button, so nothing breaks anew when it comes.</summary>
	private static List<string> CodeLines(ImGui gui, RunHudView view)
	{
		float width = ArmWidth(gui) - gui.Style.Window.ContentPadding.Horizontal - gui.GetRowHeight() * _copyRoomRows;

		return RunBarCode.Lines(gui, view, width);
	}

	/// <summary>How much room the rule code and the gap in front of it take in the side arm.</summary>
	private static float CodeRoom(ImGui gui, RunHudView view, float ease)
	{
		float code = RunBarCode.BesideSize(gui, CodeLines(gui, view), ease).y;

		return code <= 0f ? 0f : code + gui.Style.Layout.Spacing;
	}

	/// <summary>How tall the side arm is with the skips and the controls tucked away, or 0 with nothing left on it.</summary>
	private static float CompactSide(ImGui gui, RunHudView view)
	{
		float held = CodeRoom(gui, view, 0f) + MessageDrawer.Height(gui, RunMessage.Out);

		return held <= 0f ? 0f : held + Chrome(gui);
	}

	/// <summary>The L's two arms together: the one along the edge, and the skips and the Hunt Controls under it.</summary>
	private static Vector2 CornerFootprint(ImGui gui, RunHudView view)
	{
		float edge = EdgeWidth(gui);
		float bar = BarHeight(gui) + Chrome(gui);
		float drawer = ControlPanel.DrawerHeight(gui) + gui.Style.Layout.Spacing;
		float side = gui.GetRowHeight() * 2f + drawer + CodeRoom(gui, view, 1f) + Chrome(gui);

		return new Vector2(Mathf.Max(edge, ArmWidth(gui)), bar + gui.Style.Layout.Spacing + side);
	}

	/// <summary>The hairline between two columns, a little shorter than they are.</summary>
	private static void Divider(ImGui gui, float x, float y, float row)
	{
		gui.Canvas.Rect(new ImRect(x, y + row * 0.15f, 1f, row * 1.7f), Color.Style.Surface.Track);
	}

	/// <summary>The number to the right of a count's icon, in the clock's digits. A zero is drawn muted.</summary>
	private static void DrawCount(ImGui gui, ImRect rect, int count, Color32 colour)
	{
		DrawDigits(gui, rect, UiNumbers.Text(count), Tint(gui, count, colour));
	}

	private static void DrawDigits(ImGui gui, ImRect rect, string text, Color32 colour)
	{
		float offset = rect.H * 0.85f + gui.Style.Layout.InnerSpacing;
		float height = gui.GetRowHeight() * RunBarBand.DigitRows;
		float width = Mathf.Min(UiSegments.Width(text, height), rect.W - offset);

		UiSegments.Draw(
			gui,
			new ImRect(rect.X + offset, rect.Center.y - height * 0.5f, width, height),
			text,
			colour,
			Color.Style.Surface.Segment
		);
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
			UiIcons.Draw(gui, dot, UiIcon.Pause, Color32.Lerp(Color.Style.Clock.Paused, Color.Style.Surface.Track, PauseBlink()));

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

	/// <summary>"OVERTIME" where the hour was, blinking yellow like a paused clock.</summary>
	private static void DrawOvertime(ImGui gui, ImRect rect, float digits)
	{
		Color32 colour = Color32.Lerp(Color.Style.Clock.Overtime, Color.Style.Surface.Track, PauseBlink());

		UiText.Draw(gui, _overtimeWord, colour, rect, digits, 0.5f);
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
		UiSegments.Draw(
			gui,
			new ImRect(x, rect.Y + (rect.H - digits) * 0.5f, text, digits),
			view.TimeLeft,
			ClockColour(view),
			Color.Style.Surface.Segment
		);
	}

	/// <summary>How wide the corner's arm along the edge is with everything out, and the room in it.</summary>
	private static float EdgeWidth(ImGui gui)
	{
		return UiMetrics.Width(gui, _widthFraction, _minWidth, _maxWidth) * (1f - _skipShare);
	}

	private static Color32 HalfTimeColour()
	{
		bool yellow = Time.unscaledTime * _halfTimeBlinks % 1f < 0.5f;

		return yellow ? Color.Style.Status.Close : Color.Style.Status.Positive;
	}

	/// <summary>The square an icon of a count sits in, at the left of its third.</summary>
	private static ImRect Icon(float x, float y, float row)
	{
		float size = row * 0.85f;

		return new ImRect(x, y + (row - size) * 0.5f, size, size);
	}

	private static float InnerWidth(ImGui gui)
	{
		return EdgeWidth(gui) - gui.Style.Window.ContentPadding.Horizontal;
	}

	/// <summary>Whether an attempt is being driven: from the end of its countdown to the finish, a respawn or a pause.</summary>
	private static bool IsDriving(IHuntRun run, RunHudView view)
	{
		return run != null && view.Running && GameStateObserver.RunTime > 0d && !GameStateObserver.HasFinished;
	}

	private static float Opacity()
	{
		return Plugin.Instance.MyConfig.RunBarOpacity.Value / 100f;
	}

	/// <summary>0 lit, 1 dark, swinging between them <see cref="_pauseBlinks" /> times a second.</summary>
	private static float PauseBlink()
	{
		return (Mathf.Sin(Time.unscaledTime * _pauseBlinks * 2f * Mathf.PI) + 1f) * 0.35f;
	}

	private static Color32 Tint(ImGui gui, int count, Color32 colour)
	{
		return count == 0 ? UiText.Muted(gui) : colour;
	}

	/// <summary>The author count's color: green for a moment after a new medal, then back to its own.</summary>
	private Color32 AuthorColour(ImGui gui, int count)
	{
		Track(count);

		float since = Time.unscaledTime - _authorGained;
		float green = 1f - Mathf.Clamp01((since - _flashSeconds) / _settleSeconds);

		return Color32.Lerp(Tint(gui, count, Color.Zeepkist.Medal.AuthorText), Color.Style.Status.Positive, green);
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

	/// <summary>The bar's window, as see-through as the settings say. False while Imui does not draw it.</summary>
	private bool BeginBar(ImGui gui, ImRect rect)
	{
		bool open = true;

		ImStyleWindow style = UiWindow.Translucent(gui, Opacity());
		bool began = gui.BeginWindow(_windowTitle, ref open, ref _mouseOverWindow, rect, _windowFlags);

		gui.Style.Window = style;

		return began;
	}

	/// <summary>The bar in its Scale and Font.</summary>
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
	///     The corner's arm along the edge: the score and the clock, the clock at the corner's end, the timeline under
	///     both. It closes on the clock, with the score cut off where the arm ends.
	/// </summary>
	private void DrawArm(ImGui gui, RunHudView view, ImRect content, bool left, float open)
	{
		float row = gui.GetRowHeight();
		float gap = gui.Style.Layout.Spacing;
		float timeline = row * _timelineRows;
		float y = content.Y + timeline + gap;
		float clockWidth = ClockWidth(gui, view);
		float scoreWidth = InnerWidth(gui) - clockWidth - gap * 2f;
		float clockX = left ? content.X : content.Right - clockWidth;
		float scoreX = left ? clockX + clockWidth + gap * 2f : clockX - gap * 2f - scoreWidth;

		DrawClock(gui, view, new ImRect(clockX, y, clockWidth, row * 2f));
		UiWidgets.Timeline(gui, new ImRect(content.X, content.Y, content.W, timeline), view.Timeline, view.Minute);

		if (open <= 0f)
		{
			return;
		}

		gui.Canvas.PushClipRect(content);

		try
		{
			DrawScore(gui, view, new ImRect(scoreX, y, scoreWidth, row * 2f));
			Divider(gui, Mathf.Max(scoreX, clockX) - gap, y, row);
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

		RunBarCode.DrawBeside(
			gui,
			new ImRect(room.X, bottom ? room.Top - height : room.Y, room.W, height),
			view,
			CodeLines(gui, view),
			UiMotion.Ease(_reveal)
		);
	}

	/// <summary>With the skips and the controls tucked away, the side arm holds the message while one is out, and the rule code.</summary>
	private void DrawCompactSide(ImGui gui, RunHudView view, ImRect edge, HudVertical vertical, HudHorizontal horizontal)
	{
		float message = MessageDrawer.Height(gui, RunMessage.Out);
		float code = CodeRoom(gui, view, 0f);
		float height = CompactSide(gui, view);
		bool bottom = vertical == HudVertical.Bottom;

		if (height <= 0f)
		{
			return;
		}

		ImRect side = RunBarPlacement.SideArm(edge, vertical, horizontal, ArmWidth(gui), height, gui.Style.Layout.Spacing);

		if (!BeginArm(gui, side))
		{
			return;
		}

		try
		{
			UiWarningFrame.Draw(gui, side, gui.Style.Window.Box.BorderRadius.TopLeft, view);
			ImRect arm = gui.AddLayoutRect(gui.GetLayoutWidth(), message + code);

			MessageDrawer.DrawRunMessage(gui, new ImRect(arm.X, bottom ? arm.Y : arm.Top - message, arm.W, message), bottom);
			RunBarCode.DrawBeside(
				gui,
				new ImRect(arm.X, bottom ? arm.Y + message : arm.Y, arm.W, code),
				view,
				CodeLines(gui, view),
				0f
			);
		}
		finally
		{
			gui.EndWindow();
		}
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

	/// <summary>
	///     The L around a corner, in two windows: score and clock along the edge, the skips down the side under the
	///     clock, a message sliding out between them, and the controls sliding out of the side.
	/// </summary>
	private void DrawCorner(ImGui gui, IHuntRun run, RunHudView view, HudVertical vertical, HudHorizontal horizontal, float open)
	{
		float bar = BarHeight(gui);
		float skips = gui.GetRowHeight() * 2f;
		float drawer = DrawerRoom(gui);
		float width = EdgeWidth(gui);
		float tucked = (width - ClockWidth(gui, view) - gui.Style.Window.ContentPadding.Horizontal) * (1f - open);

		ImRect edge = RunBarPlacement.Place(gui, vertical, horizontal, width - tucked, bar + Chrome(gui), bar + Chrome(gui));

		DrawEdgeArm(gui, view, edge, horizontal == HudHorizontal.Left, open);

		if (open <= 0f)
		{
			DrawCompactSide(gui, view, edge, vertical, horizontal);
			return;
		}

		float full = skips + drawer + CodeRoom(gui, view, UiMotion.Ease(_reveal)) + MessageDrawer.Height(gui, RunMessage.Out) +
		             MessageDrawer.Height(gui, VoteMessage.Out) + Chrome(gui);
		ImRect side = RunBarPlacement.SideArm(
			edge,
			vertical,
			horizontal,
			ArmWidth(gui),
			Mathf.Lerp(CompactSide(gui, view), full, open),
			gui.Style.Layout.Spacing
		);

		DrawSideArm(gui, run, view, side, vertical == HudVertical.Bottom, drawer, skips);
	}

	private void DrawEdgeArm(ImGui gui, RunHudView view, ImRect rect, bool left, float open)
	{
		if (!BeginBar(gui, rect))
		{
			return;
		}

		try
		{
			UiWarningFrame.Draw(gui, rect, gui.Style.Window.Box.BorderRadius.TopLeft, view);
			QuickEditFrame.Draw(gui, rect, gui.Style.Window.Box.BorderRadius.TopLeft, HudTarget.RunBar);
			DrawArm(gui, view, gui.AddLayoutRect(gui.GetLayoutWidth(), BarHeight(gui)), left, open);
		}
		finally
		{
			gui.EndWindow();
		}
	}

	private void DrawFreeSkips(ImGui gui, ImRect rect, RunHudView view)
	{
		int left = view.FreeSkips.Value;
		Color32 colour = Tint(gui, left, Color.Style.Skip.Free);

		Divider(gui, rect.X - gui.Style.Layout.Spacing, rect.Y - rect.H * 0.5f, rect.H);
		UiWidgets.Medal(gui, Icon(rect.X, rect.Y, rect.H), _medals.FreeSkips(left), colour);
		DrawDigits(gui, rect, view.FreeSkipsText, colour);
	}

	/// <summary>
	///     The target medals, the skip medals if there are any, the penalties or the lives left, and behind a hairline the free
	///     skips.
	/// </summary>
	private void DrawScore(ImGui gui, RunHudView view, ImRect rect)
	{
		float row = rect.H * 0.5f;
		int counts = RunBarBand.MedalCounts(view);
		float column = rect.W / counts;
		float penalties = rect.X + column * (view.HasSkipMedal ? 2 : 1);
		float y = rect.Y + row * 0.5f;

		UiWidgets.Medal(gui, Icon(rect.X, y, row), _medals.Of(view.Goal), MedalColours.Of(view.Goal));
		DrawCount(gui, new ImRect(rect.X, y, column, row), view.AuthorMedals, AuthorColour(gui, view.AuthorMedals));

		UiIcons.Draw(gui, Icon(penalties, y, row), view.LossIcon, Tint(gui, view.LossCount, Color.Style.Skip.Penalty));
		DrawCount(gui, new ImRect(penalties, y, column, row), view.LossCount, Color.Style.Skip.Penalty);
		UiSpotlight.Draw(gui, new ImRect(rect.X, rect.Y, column, rect.H), HudSpot.Target);
		UiSpotlight.Draw(gui, rect, HudSpot.Score);

		if (view.FreeSkips != null)
		{
			DrawFreeSkips(gui, new ImRect(penalties + column, y, column, row), view);
		}

		if (!view.HasSkipMedal)
		{
			return;
		}

		UiWidgets.Medal(gui, Icon(rect.X + column, y, row), _medals.Of(view.SkipMedal), MedalColours.Of(view.SkipMedal));
		DrawCount(gui, new ImRect(rect.X + column, y, column, row), view.GoldMedals, MedalColours.Of(view.SkipMedal));
	}

	private void DrawSideArm(ImGui gui, IHuntRun run, RunHudView view, ImRect rect, bool bottom, float drawer, float skips)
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
			float message = MessageDrawer.Height(gui, RunMessage.Out);
			float votes = MessageDrawer.Height(gui, VoteMessage.Out);
			ImRect arm = gui.AddLayoutRect(gui.GetLayoutWidth(), drawer + code + votes + skips + message);
			ImRect content = new(arm.X, bottom ? arm.Y + message : arm.Y + drawer + code, arm.W, skips + votes);

			MessageDrawer.DrawRunMessage(gui, new ImRect(arm.X, bottom ? arm.Y : content.Top, arm.W, message), bottom);
			DrawSkips(gui, view, new ImRect(arm.X, bottom ? content.Y : content.Y + votes, arm.W, skips));
			MessageDrawer.Draw(
				gui,
				new ImRect(arm.X, bottom ? content.Y + skips : content.Y, arm.W, votes),
				VoteMessage.Line,
				VoteMessage.LineColour,
				bottom
			);
			DrawControls(gui, run, view, content, bottom);
			DrawCode(
				gui,
				view,
				new ImRect(content.X, bottom ? content.Top + drawer : content.Y - drawer - code, content.W, code),
				bottom
			);
		}
		finally
		{
			gui.EndWindow();
		}
	}

	/// <summary>Skip, with what it would cost, over Broken.</summary>
	private void DrawSkips(ImGui gui, RunHudView view, ImRect rect)
	{
		ControlPanel.Skips(gui, rect, view, _medals);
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

		RunMessage.Tick(view.DrawerLine, view.DrawerColour);
		VoteMessage.Tick();
		_mouseOverWindow = _mouseOverWindow && layout == HudLayout.Corner;
		_mouseOverArm = _mouseOverArm && layout == HudLayout.Corner;

		bool overPills = (layout == HudLayout.Vertical && _column.MouseOver) ||
		                 (layout == HudLayout.Horizontal && _row.MouseOver);
		bool used = _pointer.Active() || _mouseOverWindow || _mouseOverArm || overPills || view.Over;
		bool compact = config.RunBarWindow.CompactWhileDriving.Value;
		bool previews = compact && Plugin.Instance.Services.HudElements.PreviewsCompact;
		bool wanted = Pose == RunBarPose.Live ? used && !previews : Pose == RunBarPose.Controls;
		bool driving = previews || (compact && !wanted && VoteMessage.Out <= 0f && IsDriving(run, view));
		bool tucks = Pose == RunBarPose.Live ? driving : Pose == RunBarPose.Compact;

		_compact = Mathf.MoveTowards(_compact, tucks ? 1f : 0f, Time.unscaledDeltaTime / _compactSeconds);
		_reveal = Mathf.MoveTowards(_reveal, wanted ? 1f : 0f, Time.unscaledDeltaTime / _revealSeconds);
		Footprint = layout switch
		{
			HudLayout.Vertical => RunBarColumn.Footprint(gui, view, _reveal),
			HudLayout.Corner => CornerFootprint(gui, view),
			_ => RunBarRow.Footprint(gui, view),
		};

		float open = 1f - UiMotion.Ease(_compact);

		switch (layout)
		{
			case HudLayout.Vertical:
				_column.Draw(gui, run, view, vertical, horizontal, _reveal, open, AuthorColour(gui, view.AuthorMedals));
				return;
			case HudLayout.Corner:
				DrawCorner(gui, run, view, vertical, horizontal, open);
				return;
			default:
				_row.Draw(gui, run, view, vertical, horizontal, _reveal, open, AuthorColour(gui, view.AuthorMedals));
				return;
		}
	}

	/// <summary>How much room the controls take right now, growing with how far they are out.</summary>
	private float DrawerRoom(ImGui gui)
	{
		return (ControlPanel.DrawerHeight(gui) + gui.Style.Layout.Spacing) * UiMotion.Ease(_reveal);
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
}
