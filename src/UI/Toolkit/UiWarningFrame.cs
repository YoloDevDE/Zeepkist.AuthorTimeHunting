using System;
using AuthorTimeHunting.RunBar;
using AuthorTimeHunting.Util;
using Imui.Controls;
using Imui.Core;
using UnityEngine;

namespace AuthorTimeHunting.UI.Toolkit;

/// <summary>
///     The Warning Frame: a glow along the inside of a HUD element's edge, colored by how close the run is to its
///     end - yellow when time gets short, red once a penalty skip would end the run or while a snipe window is
///     open, blinking red through the last seconds of either, orange in overtime. Drawn inward, so a window's clipping cannot cut it
///     off.
/// </summary>
public static class UiWarningFrame
{
	/// <summary>How many lines the glow is made of, each one further in and fainter.</summary>
	private const int _rings = 3;

	/// <summary>How thick one line is, in rows.</summary>
	private const float _ringRows = 0.07f;

	private const float _blinksPerSecond = 1f;

	/// <summary>How faint the glow gets at the low point of a blink.</summary>
	private const float _dimmest = 0.25f;

	public static void Draw(ImGui gui, ImRect rect, ImRectRadius radius, RunHudView view)
	{
		Draw(
			gui,
			view,
			(inset, thickness, colour) => gui.Canvas.RectOutline(rect.WithPadding(inset), colour, thickness, radius - inset)
		);
	}

	/// <summary>The same around another shape: <paramref name="outline" /> draws it at an inset, in a thickness and a color.</summary>
	public static void Draw(ImGui gui, RunHudView view, Action<float, float, Color32> outline)
	{
		if (view.Warning == RunWarning.None)
		{
			return;
		}

		float thickness = gui.GetRowHeight() * _ringRows;
		float strength = Strength(view.Warning);
		Color32 colour = Colour(view.Warning);

		for (int ring = 0; ring < _rings; ring++)
		{
			byte alpha = (byte)(colour.a * strength / (ring + 1));

			outline(thickness * ring, thickness, new Color32(colour.r, colour.g, colour.b, alpha));
		}
	}

	private static Color32 Colour(RunWarning warning)
	{
		return warning switch
		{
			RunWarning.ShortTime => Color.Style.Clock.Low,
			RunWarning.Overtime => Color.Style.Clock.Overtime,
			_ => Color.Style.Status.Alert,
		};
	}

	/// <summary>Full, except through the last seconds, where it blinks.</summary>
	private static float Strength(RunWarning warning)
	{
		if (warning != RunWarning.FinalSeconds)
		{
			return 1f;
		}

		float wave = (Mathf.Sin(Time.unscaledTime * _blinksPerSecond * 2f * Mathf.PI) + 1f) * 0.5f;

		return Mathf.Lerp(_dimmest, 1f, wave);
	}
}
