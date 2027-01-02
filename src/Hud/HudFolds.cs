using System;
using System.Collections.Generic;
using AuthorTimeHunting.UI.Toolkit;
using Imui.Controls;
using Imui.Core;

namespace AuthorTimeHunting.Hud;

/// <summary>The parts of a HUD element that Compact tucks away: each only as tall as it is out, the rest of it cut off.</summary>
public class HudFolds
{
	/// <summary>How tall every part was when it was last drawn, since it is cut off before it is drawn.</summary>
	private readonly Dictionary<string, float> _heights = [];

	/// <summary>How far the parts are out: 1 all of them, 0 tucked away.</summary>
	public float Shown { get; set; } = 1f;

	/// <summary>Draws a part in the column. <paramref name="part" /> is its name, its own within the element.</summary>
	public void Draw(ImGui gui, string part, Action draw)
	{
		if (Shown <= 0f)
		{
			// The row after it keeps its distance, as it has it while the part is still a little out.
			gui.AddLayoutRect(gui.GetLayoutWidth(), 0f);
			return;
		}

		if (Shown >= 1f)
		{
			DrawWhole(gui, part, draw);
			return;
		}

		DrawCut(gui, part, draw);
	}

	private void DrawCut(ImGui gui, string part, Action draw)
	{
		_heights.TryGetValue(part, out float height);
		gui.Canvas.PushClipRect(gui.Layout.GetRect(gui.GetLayoutWidth(), height * Shown));

		try
		{
			DrawWhole(gui, part, draw);
		}
		finally
		{
			gui.Canvas.PopClipRect();
		}

		gui.AddSpacing(-_heights[part] * (1f - Shown));
	}

	private void DrawWhole(ImGui gui, string part, Action draw)
	{
		float above = UiMetrics.ContentHeight(gui);

		draw();
		_heights[part] = UiMetrics.ContentHeight(gui) - above;
	}
}
