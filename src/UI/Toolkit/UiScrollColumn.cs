using System;
using Imui.Controls;
using Imui.Core;
using UnityEngine;

namespace AuthorTimeHunting.UI.Toolkit;

/// <summary>
///     A column of rows that scrolls under a fixed header, its scrollbar right beside it, while the rest of the page
///     stays.
/// </summary>
public class UiScrollColumn
{
	/// <summary>How tall the rows were last frame, so they scroll as far as they reach.</summary>
	private float _contentHeight;

	/// <summary>The rows changed: they scroll back to the top.</summary>
	private bool _toTop;

	/// <summary>How much room the page has to leave right of the column: for the bar, and a gap on both sides of it.</summary>
	public static float Aside(ImGui gui)
	{
		return UiMetrics.Gap(gui) * 2f + UiScroll.BarWidth(gui);
	}

	/// <summary>Scrolls back to the top, for other rows than before.</summary>
	public void ToTop()
	{
		_toTop = true;
	}

	/// <summary>Draws the header and under it the rows. The wheel scrolls them anywhere in <paramref name="wheelArea" />.</summary>
	/// <returns>What the rows returned.</returns>
	public T Draw<T>(ImGui gui, ImRect column, ImRect wheelArea, Action header, Func<T> rows)
	{
		float height = DrawHeader(gui, column, header);
		float gap = UiMetrics.Gap(gui);
		ImRect body = new(column.X, column.Y, column.W + gap + UiScroll.BarWidth(gui), column.H - height);

		gui.Canvas.PushClipRect(new ImRect(body.X - gap, body.Y - gap, body.W + gap, body.H + gap));
		gui.Layout.Push(ImAxis.Vertical, body);

		try
		{
			return DrawBody(gui, column.W, wheelArea, rows);
		}
		finally
		{
			gui.Layout.Pop();
			gui.Canvas.PopClipRect();
		}
	}

	/// <returns>How tall the header is.</returns>
	private static float DrawHeader(ImGui gui, ImRect column, Action header)
	{
		gui.Layout.Push(ImAxis.Vertical, column);

		try
		{
			header();

			return gui.Layout.GetContentRect().H;
		}
		finally
		{
			gui.Layout.Pop();
		}
	}

	private T DrawBody<T>(ImGui gui, float width, ImRect wheelArea, Func<T> rows)
	{
		gui.BeginScrollable();

		try
		{
			ScrollToTop(gui);

			T result = DrawRows(gui, gui.AddLayoutRect(width, _contentHeight), rows);

			UiScroll.Area(gui, wheelArea);

			return result;
		}
		finally
		{
			gui.EndScrollable();
		}
	}

	private void ScrollToTop(ImGui gui)
	{
		if (!_toTop)
		{
			return;
		}

		_toTop = false;
		gui.SetScrollOffset(Vector2.zero);
	}

	private T DrawRows<T>(ImGui gui, ImRect column, Func<T> rows)
	{
		gui.Layout.Push(ImAxis.Vertical, column);

		try
		{
			T result = rows();

			_contentHeight = gui.Layout.GetContentRect().H;

			return result;
		}
		finally
		{
			gui.Layout.Pop();
		}
	}
}
