using Imui.Controls;
using Imui.Core;
using Imui.Style;
using UnityEngine;

namespace AuthorTimeHunting.UI.Toolkit;

/// <summary>A dash in a window's title bar left of its close button, styled like it, to fold the window.</summary>
public static class UiTitleDash
{
	/// <summary>
	///     Imui draws a window's title bar at its order times 128 plus 64, over its content; one more puts Minimize
	///     over the title bar.
	/// </summary>
	private const int _ordersPerWindow = 128;

	private const int _overTitleBar = 65;

	/// <summary>How long the minimize dash is, and how thick, as parts of its button.</summary>
	private const float _dashShare = 0.5f;

	private const float _dashThickness = 0.08f;

	/// <summary>Draws it in the title bar of <paramref name="window" />, the one being drawn, and says whether it was clicked.</summary>
	public static bool Clicked(ImGui gui, ImRect window)
	{
		if (!gui.WindowManager.TryGetDrawingWindowId(out uint id))
		{
			return false;
		}

		float spacing = gui.Style.Layout.InnerSpacing;
		ImRect close = ImWindow.GetTitleBarRect(gui, window)
			.WithPadding(spacing)
			.TakeRight(gui.GetRowHeight() - spacing)
			.WithAspect(1f);
		ImRect button = new(close.X - close.W - spacing, close.Y, close.W, close.H);

		gui.Canvas.PushOrder((gui.WindowManager.GetWindowState(id).Order + 1) * _ordersPerWindow + _overTitleBar);
		gui.Canvas.PushNoClipRect();

		try
		{
			return Button(gui, button);
		}
		finally
		{
			gui.Canvas.PopClipRect();
			gui.Canvas.PopOrder();
		}
	}

	private static bool Button(ImGui gui, ImRect rect)
	{
		ImStyleButton style = gui.Style.Window.TitleBar.CloseButton;
		bool clicked = gui.Button(gui.GetNextControlId(), rect, style, out ImButtonState state);
		float half = rect.W * _dashShare * 0.5f;
		Vector2[] dash = [rect.Center + Vector2.left * half, rect.Center + Vector2.right * half];

		gui.Canvas.Line(dash, ImButton.GetStateFrontColor(style, state), false, rect.W * _dashThickness);

		return clicked;
	}
}
