using System;
using Imui.Controls;
using Imui.Core;

namespace AuthorTimeHunting.UI.Toolkit;

/// <summary>
///     Rows laid out in a column of a set width at the layout's cursor, measured from the first to past the last, so
///     a window can be sized to them exactly and the layout goes on under them.
/// </summary>
public static class UiBlock
{
	/// <summary>Lays <paramref name="draw" /> out <paramref name="width" /> wide; says how tall it came out.</summary>
	public static float Draw(ImGui gui, float width, Action draw)
	{
		float room = gui.Canvas.SafeScreenRect.H * 2f;
		ImRect first = gui.AddLayoutRect(width, 0f);
		float height;

		gui.Layout.Push(ImAxis.Vertical, new ImRect(first.X, first.Top - room, width, room));

		try
		{
			draw();
			height = first.Top - gui.AddLayoutRect(width, 0f).Y;
		}
		finally
		{
			gui.Layout.Pop();
		}

		gui.AddLayoutRect(gui.GetLayoutWidth(), height);

		return height;
	}
}
