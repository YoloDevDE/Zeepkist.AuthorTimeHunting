using System;
using AuthorTimeHunting.Util;
using Imui.Core;
using UnityEngine;

namespace AuthorTimeHunting.QuickEdit;

/// <summary>
///     The white frame around the HUD window Quick Edit sets up, or the one under the pointer while it is choosing,
///     so it is clear which one changes. Drawing it also tells the picker where the window is.
/// </summary>
public static class QuickEditFrame
{
	private const float _thickness = 2f;

	public static void Draw(ImGui gui, ImRect rect, ImRectRadius radius, HudTarget target)
	{
		Draw(rect, target, (thickness, colour) => gui.Canvas.RectOutline(rect, colour, thickness, radius));
	}

	/// <summary>
	///     The same around another shape in <paramref name="rect" />: <paramref name="outline" /> draws it, in a thickness and a
	///     color.
	/// </summary>
	public static void Draw(ImRect rect, HudTarget target, Action<float, Color32> outline)
	{
		QuickEditPicker picker = Plugin.Instance.Services.QuickEditPicker;

		picker.Offer(target, rect);

		if (!Plugin.Instance.Services.QuickEdit.Edits(target) && picker.Hovered != target)
		{
			return;
		}

		outline(_thickness, Color.Style.Surface.White);
	}
}
