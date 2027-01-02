using System;
using System.Collections.Generic;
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
	BottomRight,
}

/// <summary>
///     Places an Imui window the first time it appears and then only sizes it, so a window the player dragged
///     somewhere stays where they put it while it grows and shrinks with what it holds. A window the screen's edge
///     pushed aside - the ZeepSDK menu bar sliding in - goes back once there is room again.
/// </summary>
public static class ImWindowPlacement
{
	/// <summary>Where each window would be with the whole screen to itself, before it is kept on the screen.</summary>
	private static readonly Dictionary<uint, ImRect> _wanted = new();

	/// <summary>Where each window was put last, so a rect that differs from it was dragged there.</summary>
	private static readonly Dictionary<uint, ImRect> _placed = new();

	public static ImRect PlaceAutoSized(ImGui gui, ReadOnlySpan<char> title, float width, float height, ImWindowAnchor anchor)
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
			ImWindowAnchor.TopCenter => new ImRect(
				screen.X + (screen.W - width) * 0.5f,
				screen.Top - height - margin,
				width,
				height
			),
			ImWindowAnchor.TopRight => new ImRect(screen.Right - width - margin, screen.Top - height - margin, width, height),
			ImWindowAnchor.BottomLeft => new ImRect(screen.Left + margin, screen.Bottom + margin, width, height),
			ImWindowAnchor.BottomRight => new ImRect(screen.Right - width - margin, screen.Bottom + margin, width, height),
			ImWindowAnchor.MiddleLeft => new ImRect(
				screen.Left + margin,
				screen.Bottom + (screen.H - height) * 0.5f,
				width,
				height
			),
			ImWindowAnchor.MiddleRight => new ImRect(
				screen.Right - width - margin,
				screen.Bottom + (screen.H - height) * 0.5f,
				width,
				height
			),
			_ => new ImRect(screen.Left + margin, screen.Bottom + margin, width, height),
		};

		return Clamp(placed, screen, margin);
	}

	private static ImRect Clamp(ImRect rect, ImRect screen, float margin)
	{
		rect.W = Mathf.Min(rect.W, screen.W);
		rect.H = Mathf.Min(rect.H, screen.H);

		rect.X = Mathf.Clamp(rect.X, screen.Left + margin - rect.W, screen.Right - margin);
		rect.Y = Mathf.Clamp(rect.Y, screen.Bottom, screen.Top - rect.H);

		return rect;
	}

	private static bool KeepsRight(ImWindowAnchor anchor)
	{
		return anchor is ImWindowAnchor.TopRight or ImWindowAnchor.MiddleRight or ImWindowAnchor.BottomRight;
	}

	/// <summary>
	///     Imui only takes a movable window's rect the frame it is created, so the new size is written into the
	///     window's own state. The top edge stays put and the window grows downward, and toward the side it is not
	///     anchored to: a window anchored right keeps its right edge. It is sized from where it wants to be, not from
	///     where the screen's edge last pushed it.
	/// </summary>
	private static ImRect Resize(ImGui gui, uint windowId, float width, float height, ImRect screen, float margin, bool keepRight)
	{
		ImRect wanted = Wanted(windowId, gui.WindowManager.GetWindowState(windowId).Rect);
		float x = keepRight ? wanted.Right - width : wanted.X;
		ImRect sized = new(x, wanted.Top - height, width, height);
		ImRect resized = Clamp(sized, screen, margin);

		_wanted[windowId] = sized;
		_placed[windowId] = resized;
		gui.WindowManager.GetWindowState(windowId).Rect = resized;

		return resized;
	}

	/// <summary>Where the window wants to be: where it was dragged, or else where it was before it was pushed.</summary>
	private static ImRect Wanted(uint windowId, ImRect existing)
	{
		bool moved = !_placed.TryGetValue(windowId, out ImRect placed) || placed != existing;

		if (moved || !_wanted.TryGetValue(windowId, out ImRect wanted))
		{
			return existing;
		}

		return wanted;
	}
}
