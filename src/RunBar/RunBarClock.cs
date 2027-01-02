using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.Util;
using Imui.Core;
using UnityEngine;

namespace AuthorTimeHunting.RunBar;

/// <summary>
///     The Hunt Bar's clock: the hour, big and centered as a digital display, with the light that says it is running in front of
///     it. An overtime without a clock is a word.
/// </summary>
public static class RunBarClock
{
	/// <summary>What the clock says once it has run out mid-attempt. Seven segments cannot write it.</summary>
	private const string _overtimeWord = "OVERTIME";

	/// <summary>How tall the hour's digits are, as a share of the clock's place.</summary>
	private const float _digitHeight = 0.62f;

	/// <summary>How big the light in front of the clock is, as a share of its digits.</summary>
	private const float _lightShare = 0.48f;

	/// <summary>How often the clock switches between yellow and green at half time, per second.</summary>
	private const float _halfTimeBlinks = 2f;

	/// <summary>How often a paused clock blinks, per second.</summary>
	private const float _pauseBlinks = 1.5f;

	/// <summary>One blink a second, lit for most of it. A recording light, not a turn signal.</summary>
	private const float _blinkOnFraction = 0.6f;

	public static void Draw(ImGui gui, RunHudView view, ImRect rect)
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
}
