using Imui.Core;
using UnityEngine;

namespace AuthorTimeHunting.GameUi;

/// <summary>Where parts of the game's own UI stand among ATH's windows.</summary>
public static class GameRects
{
	/// <summary>
	///     The box from <paramref name="min" /> to <paramref name="max" />, in the local space of a part of the game's own
	///     UI, on ATH's canvas; empty outside a canvas.
	/// </summary>
	public static ImRect OnScreen(ImGui gui, Transform transform, Vector3 min, Vector3 max)
	{
		Canvas canvas = transform.GetComponentInParent<Canvas>();

		if (canvas == null)
		{
			return default;
		}

		Camera camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
		Vector2 low = RectTransformUtility.WorldToScreenPoint(camera, transform.TransformPoint(min));
		Vector2 high = RectTransformUtility.WorldToScreenPoint(camera, transform.TransformPoint(max));
		float scale = gui.Canvas.ScreenScale;

		return new ImRect(low.x / scale, low.y / scale, (high.x - low.x) / scale, (high.y - low.y) / scale);
	}
}
