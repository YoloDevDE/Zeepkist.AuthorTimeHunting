using AuthorTimeHunting.QuickEdit;
using AuthorTimeHunting.RunBar;
using AuthorTimeHunting.States.Ath;
using AuthorTimeHunting.UI.Toolkit;
using Imui.Controls;
using Imui.Core;
using UnityEngine;

namespace AuthorTimeHunting.Hud;

/// <summary>A HUD element of rows under a heading, as tall as they came out last frame: it is placed before they are drawn.</summary>
public abstract class HudBlock : HudElement
{
	/// <summary>What the rows are taken to need before they have been drawn once.</summary>
	private const float _fallbackRows = 3f;

	private readonly string _heading;

	/// <summary>How tall it came out last frame.</summary>
	private float _height;

	protected HudBlock(string title, string heading, HudTarget target) : base(title, target)
	{
		_heading = heading;
	}

	protected abstract float RowsWidth(ImGui gui);

	protected abstract void DrawRows(ImGui gui, RunHudView view, AthCtx ctx);

	/// <summary>As wide as its rows, never narrower than its heading.</summary>
	protected override Vector2 Size(ImGui gui, AthCtx ctx)
	{
		float heading = UiText.Width(gui, _heading, gui.Style.Layout.TextSize * UiWidgets.HeadingSize);
		float width = Mathf.Max(RowsWidth(gui), heading) + Pad(gui) * 2f;

		return new Vector2(width, _height > 0f ? _height : gui.GetRowHeight() * _fallbackRows);
	}

	/// <summary>The heading and the rows in a column of their own, cut off at its edges.</summary>
	protected override void DrawContent(ImGui gui, ImRect rect, RunHudView view, AthCtx ctx)
	{
		float pad = Pad(gui);

		gui.Canvas.PushClipRect(rect);
		gui.Layout.Push(ImAxis.Vertical, rect.WithPadding(pad));

		try
		{
			UiWidgets.Heading(gui, UiMetrics.Row(gui, 1f), _heading);
			DrawRows(gui, view, ctx);
			_height = gui.Layout.GetContentRect().H + pad * 2f;
		}
		finally
		{
			gui.Layout.Pop();
			gui.Canvas.PopClipRect();
		}
	}
}
