using System.Collections.Generic;
using System.Linq;
using AuthorTimeHunting.QuickEdit;
using AuthorTimeHunting.RunBar;
using AuthorTimeHunting.UI.Toolkit;
using Imui.Core;
using UnityEngine;

namespace AuthorTimeHunting.Hud;

/// <summary>
///     Where the HUD elements go, each against the edges its place picks, those in the same place one after the other by their
///     priority, equal ones as listed. The Hunt Bar, which has no priority, places itself and is only counted, always first. An
///     element 0 in size takes no room.
/// </summary>
public static class HudStack
{
	/// <summary>Moved back in where its offsets would take it off the screen.</summary>
	public static ImRect OnScreen(ImGui gui, ImRect rect)
	{
		ImRect screen = gui.Canvas.SafeScreenRect;
		float x = Mathf.Clamp(rect.X, screen.Left, Mathf.Max(screen.Left, screen.Right - rect.W));
		float y = Mathf.Clamp(rect.Y, Mathf.Min(screen.Bottom, screen.Top - rect.H), screen.Top - rect.H);

		return new ImRect(x, y, rect.W, rect.H);
	}

	public static ImRect Place(ImGui gui, List<(HudWindow Window, Vector2 Size)> stack, int index, float gap)
	{
		HudWindow window = stack[index].Window;
		HudLayout layout = Shape(window);
		HudVertical vertical = RunBarPlacement.Row(window.Layout.Value, window.Vertical.Value);
		HudHorizontal horizontal = RunBarPlacement.Column(window.Layout.Value, window.Horizontal.Value);
		List<int> order = Group(stack, layout, vertical, horizontal);
		List<Vector2> group = Sizes(stack, order);
		List<Vector2> before = Sizes(stack, order.TakeWhile(other => other != index).ToList());
		Vector2 centered = Centered(stack, order, group, gap);
		Vector2 size = stack[index].Size;

		ImRect placed = layout switch
		{
			HudLayout.Horizontal => InRow(gui, stack, vertical, horizontal, size, before, centered.x, gap),
			HudLayout.Vertical => InColumn(gui, stack, vertical, horizontal, size, before, centered.y, gap),
			_ => InCorner(gui, vertical, horizontal, size, before, gap),
		};

		return new ImRect(placed.X + window.OffsetX.Value, placed.Y - window.OffsetY.Value, size.x, size.y);
	}

	/// <summary>
	///     How long the part of a group is that the screen centers: all of it, or only the Hunt Bar when it leads the
	///     group, since it centers itself and the others go on after it.
	/// </summary>
	private static Vector2 Centered(List<(HudWindow Window, Vector2 Size)> stack, List<int> order, List<Vector2> group, float gap)
	{
		if (order.Count > 0 && stack[order[0]].Window.Priority == null)
		{
			return group[0];
		}

		return new Vector2(Length(group.Select(other => other.x), gap), Length(group.Select(other => other.y), gap));
	}

	/// <summary>Standing on the bottom edge, or hanging from the top one.</summary>
	private static float EdgeY(ImGui gui, HudVertical vertical, float height)
	{
		ImRect screen = gui.Canvas.SafeScreenRect;
		float margin = UiMetrics.Margin(gui);

		if (vertical == HudVertical.Bottom)
		{
			return screen.Bottom + margin * 0.5f;
		}

		return screen.Top - margin * 0.5f - height;
	}

	/// <summary>The shown windows in the place, by where they stand: top priority first, equal ones as listed.</summary>
	private static List<int> Group(
		List<(HudWindow Window, Vector2 Size)> stack,
		HudLayout layout,
		HudVertical vertical,
		HudHorizontal horizontal
	)
	{
		return Enumerable.Range(0, stack.Count)
			.Where(index => stack[index].Size.y > 0f && In(stack[index].Window, layout, vertical, horizontal))
			.OrderBy(index => Rank(stack[index].Window))
			.ThenBy(index => index)
			.ToList();
	}

	private static bool In(HudWindow window, HudLayout layout, HudVertical vertical, HudHorizontal horizontal)
	{
		return Shape(window) == layout && RunBarPlacement.Row(window.Layout.Value, window.Vertical.Value) == vertical &&
		       RunBarPlacement.Column(window.Layout.Value, window.Horizontal.Value) == horizontal;
	}

	/// <summary>One under the other down the side: past the corner's windows, or centered in the middle.</summary>
	private static ImRect InColumn(
		ImGui gui,
		List<(HudWindow Window, Vector2 Size)> stack,
		HudVertical vertical,
		HudHorizontal horizontal,
		Vector2 size,
		List<Vector2> before,
		float centered,
		float gap
	)
	{
		List<Vector2> corner = Sizes(stack, Group(stack, HudLayout.Corner, vertical, horizontal));
		float inset = Length(corner.Select(other => other.y), gap) + (corner.Count > 0 ? gap : 0f);

		return new ImRect(
			SideX(gui, horizontal, size.x),
			StackY(gui, vertical, inset, centered, before, size.y, gap),
			size.x,
			size.y
		);
	}

	/// <summary>One after the other away from the corner.</summary>
	private static ImRect InCorner(
		ImGui gui,
		HudVertical vertical,
		HudHorizontal horizontal,
		Vector2 size,
		List<Vector2> before,
		float gap
	)
	{
		return new ImRect(SideX(gui, horizontal, size.x), StackY(gui, vertical, 0f, 0f, before, size.y, gap), size.x, size.y);
	}

	/// <summary>Side by side along the edge: inward from the corner's windows, or centered in the middle.</summary>
	private static ImRect InRow(
		ImGui gui,
		List<(HudWindow Window, Vector2 Size)> stack,
		HudVertical vertical,
		HudHorizontal horizontal,
		Vector2 size,
		List<Vector2> before,
		float centered,
		float gap
	)
	{
		ImRect screen = gui.Canvas.SafeScreenRect;
		float margin = UiMetrics.Margin(gui);
		List<Vector2> corner = Sizes(stack, Group(stack, HudLayout.Corner, vertical, horizontal));
		float inset = corner.Count > 0 ? corner.Max(other => other.x) + gap : 0f;
		float along = before.Sum(other => other.x + gap);

		float x = horizontal switch
		{
			HudHorizontal.Left => screen.Left + margin + inset + along,
			HudHorizontal.Right => screen.Right - margin - inset - along - size.x,
			_ => screen.X + (screen.W - centered) * 0.5f + along,
		};

		return new ImRect(x, EdgeY(gui, vertical, size.y), size.x, size.y);
	}

	/// <summary>Lengths one after the other with a gap between each two.</summary>
	private static float Length(IEnumerable<float> lengths, float gap)
	{
		List<float> all = lengths.ToList();

		return all.Sum() + gap * Mathf.Max(0, all.Count - 1);
	}

	/// <summary>Where the window goes in its place: its priority, or before every other one for the Hunt Bar.</summary>
	private static int Rank(HudWindow window)
	{
		if (window.Priority == null)
		{
			return 0;
		}

		return window.Priority.Value;
	}

	/// <summary>The window's layout, except that the Hunt Bar against a corner counts as standing in it.</summary>
	private static HudLayout Shape(HudWindow window)
	{
		HudLayout layout = window.Layout.Value;
		HudVertical vertical = RunBarPlacement.Row(layout, window.Vertical.Value);
		HudHorizontal horizontal = RunBarPlacement.Column(layout, window.Horizontal.Value);

		if (window.Priority != null || vertical == HudVertical.Middle || horizontal == HudHorizontal.Center)
		{
			return layout;
		}

		return HudLayout.Corner;
	}

	/// <summary>Against the left or the right side, or centered between them.</summary>
	private static float SideX(ImGui gui, HudHorizontal horizontal, float width)
	{
		ImRect screen = gui.Canvas.SafeScreenRect;
		float margin = UiMetrics.Margin(gui);

		return horizontal switch
		{
			HudHorizontal.Left => screen.Left + margin,
			HudHorizontal.Right => screen.Right - width - margin,
			_ => screen.X + (screen.W - width) * 0.5f,
		};
	}

	private static List<Vector2> Sizes(List<(HudWindow Window, Vector2 Size)> stack, List<int> order)
	{
		return order.Select(index => stack[index].Size).ToList();
	}

	/// <summary>
	///     Where a window in a column stands, past the ones before it: down from the top edge
	///     <paramref name="inset" /> in, up from the bottom edge <paramref name="inset" /> in, or down from where
	///     <paramref name="length" /> of the column would be centered.
	/// </summary>
	private static float StackY(
		ImGui gui,
		HudVertical vertical,
		float inset,
		float length,
		List<Vector2> before,
		float height,
		float gap
	)
	{
		ImRect screen = gui.Canvas.SafeScreenRect;
		float margin = UiMetrics.Margin(gui);
		float past = before.Sum(other => other.y + gap);

		return vertical switch
		{
			HudVertical.Bottom => screen.Bottom + margin * 0.5f + inset + past,
			HudVertical.Middle => screen.Y + (screen.H + length) * 0.5f - past - height,
			_ => screen.Top - margin * 0.5f - inset - past - height,
		};
	}
}
