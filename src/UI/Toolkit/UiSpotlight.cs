using Imui.Core;
using UnityEngine;

namespace AuthorTimeHunting.UI.Toolkit;

/// <summary>
///     A soft light that swells and fades over the part of the HUD the tutorial is talking about. It goes out by
///     itself once nothing asks for it anymore.
/// </summary>
public static class UiSpotlight
{
	private const float _swellsPerSecond = 0.5f;

	private const float _faceAlpha = 80f;

	private const float _edgeAlpha = 230f;

	private const float _edge = 2f;

	private const float _radiusShare = 0.15f;

	private static HudSpot _spot;

	private static Color32 _colour;

	private static float _since;

	/// <summary>The frame that asked for the light last.</summary>
	private static int _frame = -1;

	/// <summary>The HUD may draw before or after the tutorial, so the light holds for the next frame too.</summary>
	private static bool On => Time.frameCount - _frame <= 1;

	/// <summary>Lights <paramref name="spot" /> for this frame. A new spot starts dark.</summary>
	public static void Shine(HudSpot spot, Color32 colour)
	{
		if (spot != _spot || !On)
		{
			_since = Time.unscaledTime;
		}

		_spot = spot;
		_colour = colour;
		_frame = Time.frameCount;
	}

	/// <summary>The light over <paramref name="rect" />, while it is on <paramref name="spot" />.</summary>
	public static void Draw(ImGui gui, ImRect rect, HudSpot spot)
	{
		if (spot != _spot || !On)
		{
			return;
		}

		float light = (1f - Mathf.Cos((Time.unscaledTime - _since) * _swellsPerSecond * 2f * Mathf.PI)) * 0.5f;
		float radius = Mathf.Min(rect.W, rect.H) * _radiusShare;

		gui.Canvas.Rect(rect, Faded(_faceAlpha * light), radius);
		gui.Canvas.RectOutline(rect, Faded(_edgeAlpha * light), _edge, radius);
	}

	private static Color32 Faded(float alpha)
	{
		return new Color32(_colour.r, _colour.g, _colour.b, (byte)alpha);
	}
}
