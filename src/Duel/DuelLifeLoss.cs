using AuthorTimeHunting.RunBar;
using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.Util;
using Imui.Controls;
using Imui.Core;
using UnityEngine;

namespace AuthorTimeHunting.Duel;

/// <summary>
///     A heart just lost on the Duel Progress: the window turns red, the red flows away from the heart like a drop's wave in
///     water, and the heart blinks and swells before it goes faint.
/// </summary>
public class DuelLifeLoss
{
	private const float _seconds = 2.5f;

	/// <summary>How long the window takes to turn red, and when the red has flowed away.</summary>
	private const float _floodSeconds = 0.25f;

	private const float _driedSeconds = 1.7f;

	private const byte _floodAlpha = 215;

	/// <summary>The ripples behind the wave's edge: how many, how far apart against the wave, how thick and how strong.</summary>
	private const int _ripples = 2;

	private const float _rippleStep = 0.22f;

	private const float _rippleThickness = 0.02f;

	private const float _rippleAlpha = 0.6f;

	private const int _corners = 64;

	private const float _blinksPerSecond = 3f;

	/// <summary>How much bigger the heart gets.</summary>
	private const float _growth = 0.7f;

	private readonly float _since = Time.unscaledTime;

	/// <summary>Where the heart was drawn last, or null before the first time.</summary>
	private Vector2? _heart;

	public bool IsOver => Age >= _seconds;

	private float Age => Time.unscaledTime - _since;

	/// <summary>Draws the red under everything in the <paramref name="window" />.</summary>
	public void DrawWave(ImGui gui, ImRect window)
	{
		if (Age >= _driedSeconds)
		{
			return;
		}

		gui.Canvas.PushRectMask(window, RunBarBand.Radius(gui));

		try
		{
			DrawFlood(gui, window);
		}
		finally
		{
			gui.Canvas.PopRectMask();
		}
	}

	/// <summary>The lost heart in <paramref name="rect" />, blinking, and faint like any lost one in the end.</summary>
	public void DrawHeart(ImGui gui, ImRect rect, Color32 faint)
	{
		_heart = rect.Center;

		float progress = Mathf.Clamp01(Age / _seconds);
		float swell = Mathf.Sin(progress * Mathf.PI) * _growth * rect.H * 0.5f;
		bool white = Mathf.Repeat(Age * _blinksPerSecond, 1f) < 0.5f;
		Color32 blink = white ? Color.Style.Surface.White : Color.Style.Status.Bad;

		UiIcons.Draw(gui, rect.WithPadding(-swell), UiIcon.Heart, Color32.Lerp(blink, faint, progress * progress * progress));
	}

	private void DrawFlood(ImGui gui, ImRect window)
	{
		if (_heart == null || Age < _floodSeconds)
		{
			gui.Canvas.Rect(window, Red(Mathf.Clamp01(Age / _floodSeconds)));
			return;
		}

		float progress = (Age - _floodSeconds) / (_driedSeconds - _floodSeconds);
		float reach = Reach(window, _heart.Value);
		float edge = reach * UiMotion.Ease(progress);

		DrawRing(gui, _heart.Value, edge, reach, Red(1f));

		for (int ripple = 1; ripple <= _ripples; ripple++)
		{
			float radius = edge - reach * _rippleStep * ripple;

			DrawRing(gui, _heart.Value, radius, radius + reach * _rippleThickness, Red((1f - progress) * _rippleAlpha));
		}
	}

	/// <summary>How far the farthest corner of the window is from the heart.</summary>
	private static float Reach(ImRect window, Vector2 heart)
	{
		float x = Mathf.Max(heart.x - window.Left, window.Right - heart.x);
		float y = Mathf.Max(heart.y - window.Bottom, window.Top - heart.y);

		return new Vector2(x, y).magnitude;
	}

	private static void DrawRing(ImGui gui, Vector2 center, float inner, float outer, Color32 color)
	{
		if (inner < 0f || outer <= inner)
		{
			return;
		}

		Vector2[] ring = new Vector2[_corners];
		float radius = (inner + outer) * 0.5f;

		for (int i = 0; i < _corners; i++)
		{
			float angle = 2f * Mathf.PI * i / _corners;

			ring[i] = center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
		}

		gui.Canvas.Line(ring, color, true, outer - inner);
	}

	private static Color32 Red(float share)
	{
		Color32 red = Color.Style.Status.Bad;

		return new Color32(red.r, red.g, red.b, (byte)(_floodAlpha * share));
	}
}
