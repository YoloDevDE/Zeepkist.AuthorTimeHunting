using AuthorTimeHunting.Util;
using Imui.Controls;
using Imui.Core;
using Imui.Style;
using UnityEngine;

namespace AuthorTimeHunting.UI.Toolkit;

/// <summary>The small button a window folds into: it can be dragged anywhere, and a click opens the window again.</summary>
public class UiFoldedWindow(string title, UiIcon icon, float rows)
{
	private const ImWindowFlag _flags =
		ImWindowFlag.NoTitleBar | ImWindowFlag.NoCloseButton | ImWindowFlag.NoMovingAndResizing;

	/// <summary>How far the button has to be pulled before it is dragged and not clicked, in pixels.</summary>
	private const float _dragStart = 6f;

	/// <summary>The button's upper left corner. Null until the window was folded or the button dragged.</summary>
	private Vector2? _corner;

	private bool _dragged;

	/// <summary>Where on the button the pointer holds it, or null while it does not.</summary>
	private Vector2? _grip;

	private bool _mouseOver;

	private Vector2 _pressedAt;

	/// <summary>Whether the button was dragged to a place of its own, which folding then keeps.</summary>
	private bool _settled;

	/// <summary>The button takes the window's upper left corner, unless it was dragged somewhere before.</summary>
	public void TakeCorner(ImRect window)
	{
		if (_settled)
		{
			return;
		}

		_corner = new Vector2(window.X, window.Top);
	}

	/// <summary>Draws the button and says whether it was clicked to open the window.</summary>
	public bool Clicked(ImGui gui, string label)
	{
		ImRect screen = gui.Canvas.SafeScreenRect;
		float width = gui.GetRowHeight() * rows + gui.Style.Window.ContentPadding.Horizontal;
		float height = UiMetrics.ButtonHeight(gui) + gui.Style.Window.ContentPadding.Vertical + 1f;
		Vector2 corner = _corner ?? new Vector2(screen.X + UiMetrics.Margin(gui), screen.Center.y);

		corner.x = Mathf.Clamp(corner.x, screen.X, screen.Right - width);
		corner.y = Mathf.Clamp(corner.y, screen.Y + height, screen.Top);

		ImRect rect = new(corner.x, corner.y - height, width, height);

		Drag(gui.Input.MousePosition, rect, corner);

		bool open = true;
		ImStyleWindow style = UiWindow.Translucent(gui);
		bool began = gui.BeginWindow(title, ref open, ref _mouseOver, rect, _flags);

		gui.Style.Window = style;

		if (!began)
		{
			return false;
		}

		try
		{
			return UiWidgets.IconButton(gui, UiMetrics.ButtonRow(gui), icon, label, Color.Style.Action.Skip) && !_dragged;
		}
		finally
		{
			gui.EndWindow();
		}
	}

	/// <summary>The button follows the pointer that holds it. A press let go without pulling stays a click.</summary>
	private void Drag(Vector2 pointer, ImRect rect, Vector2 corner)
	{
		if (Input.GetMouseButtonDown(0) && rect.Contains(pointer))
		{
			_grip = corner - pointer;
			_pressedAt = pointer;
			_dragged = false;
			return;
		}

		if (_grip == null)
		{
			return;
		}

		_dragged = _dragged || Vector2.Distance(pointer, _pressedAt) >= _dragStart;

		if (_dragged)
		{
			_corner = pointer + _grip.Value;
			_settled = true;
		}

		if (Input.GetMouseButton(0))
		{
			return;
		}

		_grip = null;
	}
}
