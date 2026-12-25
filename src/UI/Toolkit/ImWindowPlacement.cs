using System;
using Imui.Core;
using UnityEngine;

namespace AuthorTimeHunting.UI.Toolkit;

public enum ImWindowAnchor
{
	TopLeft,
	TopCenter,
	TopRight,
	MiddleLeft,
	MiddleRight,
	BottomLeft,
	BottomRight
}

/// <summary>
///     Places an Imui window the first time it appears and then only sizes it, so a window the player dragged
///     somewhere stays where they put it while it grows and shrinks with what it holds.
/// </summary>
public static class ImWindowPlacement
{
	public static ImRect PlaceAutoSized(ImGui gui, ReadOnlySpan<char> title, float width, float height,
		ImWindowAnchor anchor)
	{
		uint windowId = gui.GetControlId(title);
		ImRect screen = gui.Canvas.SafeScreenRect;
		float margin = UiMetrics.Margin(gui);

		if (gui.WindowManager.TryFindWindow(windowId) >= 0)
		{
			return Resize(gui, windowId, width, height, screen, margin, KeepsRight(anchor));
		}

		ImRect placed = anchor switch
		{
			ImWindowAnchor.TopLeft => new ImRect(screen.Left + margin, screen.Top - height - margin, width, height),
			ImWindowAnchor.TopCenter => new ImRect(screen.X + (screen.W - width) * 0.5f, screen.Top - height - margin,
				width, height),
			ImWindowAnchor.TopRight => new ImRect(screen.Right - width - margin, screen.Top - height - margin, width,
				height),
			ImWindowAnchor.BottomLeft => new ImRect(screen.Left + margin, screen.Bottom + margin, width, height),
			ImWindowAnchor.BottomRight => new ImRect(screen.Right - width - margin, screen.Bottom + margin, width,
				height),
			ImWindowAnchor.MiddleLeft => new ImRect(screen.Left + margin, screen.Bottom + (screen.H - height) * 0.5f,
				width, height),
			ImWindowAnchor.MiddleRight => new ImRect(screen.Right - width - margin,
				screen.Bottom + (screen.H - height) * 0.5f, width, height),
			_ => new ImRect(screen.Left + margin, screen.Bottom + margin, width, height)
		};

		return Clamp(placed, screen, margin);
	}

	/// <summary>
	///     Imui only takes a movable window's rect the frame it is created, so the new size is written into the
	///     window's own state. The top edge stays put and the window grows downward, and toward the side it is not
	///     anchored to: a window anchored right keeps its right edge.
	/// </summary>
	private static ImRect Resize(ImGui gui, uint windowId, float width, float height, ImRect screen, float margin,
		bool keepRight)
	{
		ImRect existing = gui.WindowManager.GetWindowState(windowId).Rect;
		float x = keepRight ? existing.Right - width : existing.X;
		ImRect resized = Clamp(new ImRect(x, existing.Top - height, width, height), screen, margin);

		gui.WindowManager.GetWindowState(windowId).Rect = resized;

		return resized;
	}

	private static bool KeepsRight(ImWindowAnchor anchor)
	{
		return anchor is ImWindowAnchor.TopRight or ImWindowAnchor.MiddleRight or ImWindowAnchor.BottomRight;
	}

	private static ImRect Clamp(ImRect rect, ImRect screen, float margin)
	{
		rect.W = Mathf.Min(rect.W, screen.W);
		rect.H = Mathf.Min(rect.H, screen.H);

		rect.X = Mathf.Clamp(rect.X, screen.Left + margin - rect.W, screen.Right - margin);
		rect.Y = Mathf.Clamp(rect.Y, screen.Bottom, screen.Top - rect.H);

		return rect;
	}
}
