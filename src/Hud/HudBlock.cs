using AuthorTimeHunting.QuickEdit;
using AuthorTimeHunting.RunBar;
using AuthorTimeHunting.States.Ath;
using AuthorTimeHunting.UI.Toolkit;
using Imui.Controls;
using Imui.Core;
using UnityEngine;

namespace AuthorTimeHunting.Hud;

/// <summary>A HUD element of rows, as tall as they came out last frame: it is placed before they are drawn.</summary>
public abstract class HudBlock : HudElement
{
	/// <summary>What the rows are taken to need before they have been drawn once.</summary>
	private const float _fallbackRows = 3f;

	/// <summary>How tall it came out last frame.</summary>
	private float _height;

	protected HudBlock(string title, HudTarget target)
		: base(title, target)
	{
	}

	/// <summary>What Compact tucks away goes through here, everything else stays.</summary>
	protected HudFolds Folds { get; } = new();

	protected static void DrawHeading(ImGui gui, string heading)
	{
		UiWidgets.Heading(gui, UiMetrics.Row(gui, 1f), heading);
	}

	protected static float HeadingWidth(ImGui gui, string heading)
	{
		return UiText.Width(gui, heading, gui.Style.Layout.TextSize * UiWidgets.HeadingSize);
	}

	/// <summary>The rows in a column of their own, cut off at its edges.</summary>
	protected override void DrawContent(ImGui gui, ImRect rect, RunHudView view, AthCtx ctx)
	{
		float pad = Pad(gui);

		Folds.Shown = 1f - Compact;
		gui.Canvas.PushClipRect(rect);
		gui.Layout.Push(ImAxis.Vertical, rect.WithPadding(pad));

		try
		{
			DrawRows(gui, view, ctx);
			_height = gui.Layout.GetContentRect().H + pad * 2f;
		}
		finally
		{
			gui.Layout.Pop();
			gui.Canvas.PopClipRect();
		}
	}

	protected abstract void DrawRows(ImGui gui, RunHudView view, AthCtx ctx);

	protected abstract float RowsWidth(ImGui gui);

	protected override Vector2 Size(ImGui gui, RunHudView view, AthCtx ctx)
	{
		float height = _height > 0f ? _height : gui.GetRowHeight() * _fallbackRows;

		return new Vector2(RowsWidth(gui) + Pad(gui) * 2f, height);
	}
}
