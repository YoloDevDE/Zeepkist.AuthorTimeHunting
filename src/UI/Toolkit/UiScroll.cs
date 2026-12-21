using Imui.Controls;
using Imui.Core;
using Imui.IO.Events;
using UnityEngine;

namespace AuthorTimeHunting.UI.Toolkit;

/// <summary>
///     A faster mouse wheel for the menus' scroll areas. Imui moves half a text line per notch, which takes a lot of
///     wheel to cross a page; this puts a few lines on top.
/// </summary>
public static class UiScroll
{
	/// <summary>The text lines a notch adds to Imui's own half line.</summary>
	private const float _extraLines = 3f;

	/// <summary>Call inside the scroll area, before it ends. Only a wheel turned over <paramref name="area" /> counts.</summary>
	public static void Wheel(ImGui gui, ImRect area)
	{
		ImMouseEvent wheel = gui.Input.MouseEvent;

		if (wheel.Type != ImMouseEventType.Scroll || !area.Contains(gui.Input.MousePosition))
		{
			return;
		}

		float line = gui.TextDrawer.GetLineHeightFromFontSize(gui.Style.Layout.TextSize);
		Vector2 offset = gui.GetScrollOffset();

		gui.SetScrollOffset(new Vector2(offset.x, offset.y + wheel.Delta.y * line * _extraLines));
	}
}
