using System;
using Imui.Core;
using UnityEngine;

namespace AuthorTimeHunting.UI.Toolkit;

/// <summary>
///     Rows under each other on the canvas: as tall as they may get while all of them fit, else the wheel and the right
///     stick scroll them.
/// </summary>
public class UiRowList
{
	/// <summary>How far the rows are scrolled down, in pixels.</summary>
	private float _scroll;

	/// <summary>Draws <paramref name="count" /> rows, each between <paramref name="least" /> and <paramref name="most" /> tall.</summary>
	public void Draw(ImGui gui, ImRect area, int count, float least, float most, Action<ImRect, int> row)
	{
		if (count == 0 || area.H <= 0f)
		{
			return;
		}

		float height = Mathf.Clamp(area.H / count, least, most);
		float hidden = Mathf.Max(0f, height * count - area.H);

		_scroll = Mathf.Clamp(_scroll + UiScroll.Pull(gui), 0f, hidden);
		gui.Canvas.PushClipRect(area);

		try
		{
			for (int i = 0; i < count; i++)
			{
				row(new ImRect(area.X, area.Top + _scroll - height * (i + 1), area.W, height), i);
			}
		}
		finally
		{
			gui.Canvas.PopClipRect();
		}
	}
}
