using AuthorTimeHunting.UI.Views;
using AuthorTimeHunting.Util;
using Imui.Controls;
using Imui.Core;
using UnityEngine;

namespace AuthorTimeHunting.UI.Toolkit;

/// <summary>
///     The Overtime Frame: a yellow glow along the inside of a HUD element's edge, pulsing while the run is in
///     overtime. Drawn inward, so a window's clipping cannot cut it off.
/// </summary>
public static class UiWarningFrame
{
	/// <summary>How many lines the glow is made of, each one further in and fainter.</summary>
	private const int _rings = 3;

	/// <summary>How thick one line is, in rows.</summary>
	private const float _ringRows = 0.07f;

	private const float _pulsesPerSecond = 0.8f;

	/// <summary>How faint the glow gets at the low point of a pulse.</summary>
	private const float _dimmest = 0.45f;

	public static void Draw(ImGui gui, ImRect rect, float radius, RunHudView view)
	{
		if (!view.Overtime || view.Over)
		{
			return;
		}

		float thickness = gui.GetRowHeight() * _ringRows;
		float wave = (Mathf.Sin(Time.unscaledTime * _pulsesPerSecond * 2f * Mathf.PI) + 1f) * 0.5f;
		float pulse = Mathf.Lerp(_dimmest, 1f, wave);

		for (int ring = 0; ring < _rings; ring++)
		{
			Ring(gui, rect, radius, thickness, ring, pulse);
		}
	}

	private static void Ring(ImGui gui, ImRect rect, float radius, float thickness, int ring, float pulse)
	{
		float inset = thickness * ring;
		Color32 colour = Color.Style.Status.Warning;

		colour.a = (byte)(colour.a * pulse / (ring + 1));

		gui.Canvas.RectOutline(new ImRect(rect.X + inset, rect.Y + inset, rect.W - inset * 2f, rect.H - inset * 2f),
			colour, thickness, Mathf.Max(0f, radius - inset));
	}
}
