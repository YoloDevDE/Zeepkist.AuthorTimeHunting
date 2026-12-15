using System;
using AuthorTimeHunting.States.Ath.StateMachine;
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
///     The Run Bar: the hunt as a slim bar pinned to the top center. The score on the left, the time left in the
///     middle, what a skip costs on the right, the timeline under all three. Moving the mouse slides the Run
///     Controls out underneath; the level itself is the <see cref="LevelCard" />'s.
/// </summary>
public class RunOverlay : IZeepGUIDrawer
{
	private const string _windowTitle = "ATH Run Bar";

	private const ImWindowFlag _windowFlags =
		ImWindowFlag.NoTitleBar | ImWindowFlag.NoCloseButton | ImWindowFlag.NoMovingAndResizing;

	private const float _widthFraction = 0.34f;
	private const float _minWidth = 520f;
	private const float _maxWidth = 760f;

	/// <summary>How much of the bar's width the score and the skip take. The clock gets the middle.</summary>
	private const float _scoreShare = 0.32f;

	private const float _skipShare = 0.3f;

	/// <summary>How tall the timeline under the bar is, in rows.</summary>
	private const float _timelineRows = 0.22f;

	/// <summary>How tall the hour's digits are, as a share of the bar's two rows.</summary>
	private const float _digitHeight = 0.62f;

	/// <summary>How often a paused clock blinks, per second.</summary>
	private const float _pauseBlinks = 1.5f;

	/// <summary>How big the medal counts are, as a multiple of the theme's text.</summary>
	private const float _countSize = 1.15f;

	/// <summary>How big the skip inventory's text is, as a multiple of the theme's text.</summary>
	private const float _smallSize = 0.85f;

	/// <summary>How strongly the next skip's color shows through behind it.</summary>
	private const byte _pillAlpha = 46;

	private const string _nextSkipLabel = "Next skip";

	/// <summary>How long the controls take to slide all the way out, or back in.</summary>
	private const float _revealSeconds = 0.18f;

	/// <summary>Pixels the pointer has to travel in a frame before it counts as having been moved.</summary>
	private const float _motionThreshold = 1.5f;

	/// <summary>How long a still pointer keeps the controls out. Over the bar they stay out regardless.</summary>
	private const float _restSeconds = 2.5f;

	/// <summary>How long a new author medal shows its old count in green before it rolls over.</summary>
	private const float _flashSeconds = 0.5f;

	private const float _rollSeconds = 0.35f;

	/// <summary>How long the count takes to go from green back to its own color once it has rolled.</summary>
	private const float _settleSeconds = 0.8f;

	/// <summary>One blink a second, lit for most of it. A recording light, not a turn signal.</summary>
	private const float _blinkOnFraction = 0.6f;

	/// <summary>First of the three to come in when a level starts.</summary>
	private readonly UiFadeIn _fade = new(0f);

	private readonly MedalArt _medals;

	/// <summary>The author medal count last seen, or -1 before the first; a rise is what flashes and rolls.</summary>
	private int _authorMedals = -1;

	private int _authorMedalsBefore;

	/// <summary>When the author medal count last went up.</summary>
	private float _authorGained = float.NegativeInfinity;

	private bool _mouseOverWindow;

	private Vector3 _pointer;

	/// <summary>How far the controls are out: 0 hidden under the bar, 1 all the way out.</summary>
	private float _reveal;

	/// <summary>When the pointer last moved.</summary>
	private float _stirred;

	public RunOverlay(MedalArt medals)
	{
		_medals = medals;
	}

	/// <summary>Starting a hunt arms the bar; the first level is what puts it on screen.</summary>
	public AthController ActiveRun
	{
		get;
		set
		{
			field = value;

			if (value != null)
			{
				Visible = true;
			}
		}
	}

	public bool Visible { get; set; }

	public void OnZeepGUI(ImGui gui)
	{
		if (!Visible)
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

	/// <summary>Fades the bar in whenever a level puts it back on screen.</summary>
	private void Draw(ImGui gui)
	{
		AthController run = ActiveRun;
		RunHudView view = RunHudView.ForFrame(run);

		if (view == null)
		{
			return;
		}

		_fade.Begin(gui);

		try
		{
			DrawWindow(gui, run, view);
		}
		finally
		{
			_fade.End(gui);
		}
	}

	/// <summary>
	///     One window that grows downwards while the mouse is in use. The controls sit under the bar inside it, so
	///     growing the window is what slides them into view.
	/// </summary>
	private void DrawWindow(ImGui gui, AthController run, RunHudView view)
	{
		bool wanted = PointerActive() || _mouseOverWindow;

		_reveal = Mathf.MoveTowards(_reveal, wanted ? 1f : 0f, Time.unscaledDeltaTime / _revealSeconds);

		ImRect screen = gui.Canvas.SafeScreenRect;
		float width = UiMetrics.Width(gui, _widthFraction, _minWidth, _maxWidth);
		float drawer = (ControlPanel.DrawerHeight(gui) + gui.Style.Layout.Spacing) * UiMotion.Ease(_reveal);
		float height = BarHeight(gui) + drawer + UiMetrics.ContentPadding(gui) + 1f;
		float top = screen.Top - UiMetrics.Margin(gui) * 0.5f;
		ImRect rect = new(screen.X + (screen.W - width) * 0.5f, top - height, width, height);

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
			ImRect bar = gui.AddLayoutRect(gui.GetLayoutWidth(), BarHeight(gui));

			DrawBar(gui, view, bar);
			DrawControls(gui, run, view, bar);
		}
		finally
		{
			gui.EndWindow();
		}
	}

	/// <summary>
	///     The controls, placed under the bar whether or not the window is tall enough yet to show them. Not drawn
	///     at all while fully hidden, so a button cannot be clicked through the bar's edge.
	/// </summary>
	private void DrawControls(ImGui gui, AthController run, RunHudView view, ImRect bar)
	{
		if (_reveal <= 0f)
		{
			return;
		}

		float height = ControlPanel.DrawerHeight(gui);

		ControlPanel.Drawer(gui, new ImRect(bar.X, bar.Y - gui.Style.Layout.Spacing - height, bar.W, height), run,
			view);
	}

	/// <summary>The three columns with a hairline between them, and the timeline under all three.</summary>
	private void DrawBar(ImGui gui, RunHudView view, ImRect content)
	{
		float row = gui.GetRowHeight();
		float gap = gui.Style.Layout.Spacing;
		float timeline = row * _timelineRows;
		float y = content.Y + timeline + gap;

		float scoreWidth = content.W * _scoreShare;
		float skipWidth = content.W * _skipShare;
		float clockWidth = content.W - scoreWidth - skipWidth - gap * 4f;

		float clockX = content.X + scoreWidth + gap * 2f;
		float skipX = clockX + clockWidth + gap * 2f;

		DrawScore(gui, view, new ImRect(content.X, y, scoreWidth, row * 2f));
		Divider(gui, clockX - gap, y, row);
		DrawClock(gui, view, new ImRect(clockX, y, clockWidth, row * 2f));
		Divider(gui, skipX - gap, y, row);
		DrawSkips(gui, view, new ImRect(skipX, y, skipWidth, row * 2f));

		UiWidgets.Timeline(gui, new ImRect(content.X, content.Y, content.W, timeline), view.Timeline);
	}

	/// <summary>
	///     The hour, big and centered as a digital display, with the light that says it is running in front of it.
	/// </summary>
	private static void DrawClock(ImGui gui, RunHudView view, ImRect rect)
	{
		float light = rect.H * 0.3f;
		float gap = gui.Style.Layout.InnerSpacing;
		float digits = rect.H * _digitHeight;
		float text = Mathf.Min(UiSegments.Width(view.TimeLeft, digits), rect.W - light - gap);
		float x = rect.X + (rect.W - light - gap - text) * 0.5f;

		DrawLive(gui, new ImRect(x, rect.Y, light, rect.H), view);
		UiSegments.Draw(gui, new ImRect(x + light + gap, rect.Y + (rect.H - digits) * 0.5f, text, digits),
			view.TimeLeft, ClockColour(view), Color.Style.Surface.Track);
	}

	/// <summary>A paused clock blinks yellow, so a stopped hour cannot be mistaken for a running one.</summary>
	private static Color32 ClockColour(RunHudView view)
	{
		if (!view.Paused)
		{
			return view.TimeColour;
		}

		return Color32.Lerp(Color.Style.Status.Close, Color.Style.Surface.Track, PauseBlink());
	}

	/// <summary>0 lit, 1 dark, swinging between them <see cref="_pauseBlinks" /> times a second.</summary>
	private static float PauseBlink()
	{
		return (Mathf.Sin(Time.unscaledTime * _pauseBlinks * 2f * Mathf.PI) + 1f) * 0.35f;
	}

	/// <summary>
	///     The dot a live broadcast puts in the corner: on for most of every second, hard edges both ways.
	///     Unscaled time, so the game slowing down cannot stretch the second. Paused, it is a pause sign.
	/// </summary>
	private static void DrawLive(ImGui gui, ImRect rect, RunHudView view)
	{
		ImRect dot = new(rect.X, rect.Center.y - rect.W * 0.5f, rect.W, rect.W);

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

	/// <summary>The author medals, gold medals and penalties so far, side by side.</summary>
	private void DrawScore(ImGui gui, RunHudView view, ImRect rect)
	{
		float row = rect.H * 0.5f;
		float third = rect.W / 3f;
		float y = rect.Y + row * 0.5f;

		UiWidgets.Medal(gui, Icon(rect.X, y, row), _medals.Author, Color.Zeepkist.Medal.Author);
		DrawAuthorCount(gui, new ImRect(rect.X, y, third, row), view.AuthorMedals);

		UiWidgets.Medal(gui, Icon(rect.X + third, y, row), _medals.Gold, Color.Zeepkist.Medal.Gold);
		DrawCount(gui, new ImRect(rect.X + third, y, third, row), view.GoldMedals, Color.Zeepkist.Medal.Gold);

		UiIcons.Draw(gui, Icon(rect.X + third * 2f, y, row), UiIcon.Skull, Tint(gui, view.Penalties,
			Color.Style.Status.Penalty));
		DrawCount(gui, new ImRect(rect.X + third * 2f, y, third, row), view.Penalties, Color.Style.Status.Penalty);
	}

	/// <summary>What the next skip does, centered in its column.</summary>
	private static void DrawSkips(ImGui gui, RunHudView view, ImRect rect)
	{
		float row = rect.H * 0.5f;

		DrawNextSkip(gui, view, new ImRect(rect.X, rect.Y + row * 0.5f, rect.W, row));
	}

	/// <summary>A pill tinted in the next skip's color, saying what it would do.</summary>
	private static void DrawNextSkip(ImGui gui, RunHudView view, ImRect row)
	{
		float size = gui.Style.Layout.TextSize * _smallSize;
		float pad = row.H * 0.4f;
		Color32 tint = view.SkipCostColour;
		ImRect inner = new(row.X + pad, row.Y, row.W - pad * 2f, row.H);

		tint.a = _pillAlpha;
		gui.Canvas.Rect(row, tint, row.H * 0.5f);

		UiText.Draw(gui, _nextSkipLabel, UiText.Muted(gui), inner, size, 0f);
		UiText.Draw(gui, view.NextSkip, view.SkipCostColour, inner, size, 1f);
	}

	/// <summary>The square an icon of a count sits in, at the left of its third.</summary>
	private static ImRect Icon(float x, float y, float row)
	{
		float size = row * 0.85f;

		return new ImRect(x, y + (row - size) * 0.5f, size, size);
	}

	/// <summary>
	///     The author medals, which greet a new one: the old count turns green, rolls over to the new one like the
	///     attempt number does, and settles back into its own color.
	/// </summary>
	private void DrawAuthorCount(ImGui gui, ImRect rect, int count)
	{
		Track(count);

		float since = Time.unscaledTime - _authorGained;
		float roll = Mathf.Clamp01((since - _flashSeconds) / _rollSeconds);
		float green = 1f - Mathf.Clamp01((since - _flashSeconds - _rollSeconds) / _settleSeconds);
		Color32 own = Tint(gui, count, Color.Zeepkist.Medal.AuthorText);
		float offset = rect.H * 0.85f + gui.Style.Layout.InnerSpacing;

		UiRoll.Draw(gui, new ImRect(rect.X + offset, rect.Y, rect.W - offset, rect.H), _authorMedalsBefore, count,
			roll, Color32.Lerp(own, Color.Style.Status.Positive, green), gui.Style.Layout.TextSize * _countSize);
	}

	/// <summary>Notes a rise in the author medals. The first count of a run, or a lower one, is just taken.</summary>
	private void Track(int count)
	{
		if (count == _authorMedals)
		{
			return;
		}

		bool gained = _authorMedals >= 0 && count > _authorMedals;

		_authorMedalsBefore = gained ? _authorMedals : count;
		_authorMedals = count;

		if (!gained)
		{
			return;
		}

		_authorGained = Time.unscaledTime;
	}

	/// <summary>The number to the right of a count's icon. A zero is drawn muted.</summary>
	private static void DrawCount(ImGui gui, ImRect rect, int count, Color32 colour)
	{
		float offset = rect.H * 0.85f + gui.Style.Layout.InnerSpacing;

		UiText.Draw(gui, UiNumbers.Text(count), Tint(gui, count, colour),
			new ImRect(rect.X + offset, rect.Y, rect.W - offset, rect.H), gui.Style.Layout.TextSize * _countSize, 0f);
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

	/// <summary>Whether the pointer has moved lately - the controls' signal.</summary>
	private bool PointerActive()
	{
		Vector3 now = Input.mousePosition;
		bool moved = (now - _pointer).sqrMagnitude > _motionThreshold * _motionThreshold;

		_pointer = now;

		if (moved)
		{
			_stirred = Time.unscaledTime;
		}

		return Time.unscaledTime - _stirred < _restSeconds;
	}

	/// <summary>Two rows of text and the timeline, which is all the bar ever is.</summary>
	private static float BarHeight(ImGui gui)
	{
		float row = gui.GetRowHeight();

		return row * 2f + gui.Style.Layout.Spacing + row * _timelineRows;
	}
}
