using System;
using System.Linq;
using AuthorTimeHunting.QuickEdit;
using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.Util;
using Imui.Controls;
using Imui.Core;
using UnityEngine;
using ZeepSDK.Settings;

namespace AuthorTimeHunting.RunBar;

/// <summary>
///     The little screen for placing a HUD window: every place it can take, drawn in the shape it takes there - a
///     lying bar, a standing column, a corner square. One click picks the layout and the place together; a right
///     click picks it too and steps the window's priority, which the picked place shows.
/// </summary>
public static class HudPicker
{
	/// <summary>How tall the little screen may get, in rows, whatever its width.</summary>
	private const float _screenRows = 6f;

	/// <summary>How much of the little screen's height its edge keeps free around the places.</summary>
	private const float _padding = 0.06f;

	/// <summary>
	///     How thick a place is and the gap between a corner square and its neighbors, as shares of the screen's
	///     height; how long a bar is, as a share of its width; how long a column is, as a share of its height.
	/// </summary>
	private const float _thickness = 0.11f;

	private const float _gap = 0.04f;

	private const float _barLength = 0.24f;

	private const float _columnLength = 0.22f;

	private const string _priorityHint = "Right click to set priority: windows in the same place line up by it, "
	                                     + "1 first.";

	/// <summary>How big the priority hint is, against the theme's text, and how many rows it may take.</summary>
	private const float _hintSize = 0.8f;

	private const float _hintRows = 2f;

	private static readonly (HudLayout Layout, HudVertical Vertical, HudHorizontal Horizontal)[] _places = (
		from HudLayout layout in Enum.GetValues(typeof(HudLayout))
		from HudVertical vertical in Enum.GetValues(typeof(HudVertical))
		from HudHorizontal horizontal in Enum.GetValues(typeof(HudHorizontal))
		where RunBarPlacement.Allows(layout, vertical, horizontal)
		select (layout, vertical, horizontal)).ToArray();

	/// <summary>Puts the little screen of every HUD window into ZeepSDK's mod settings too.</summary>
	public static void Register(Plugin plugin)
	{
		PluginConfig config = plugin.MyConfig;

		Register(plugin, config.RunBarWindow, () => Plugin.Instance.Services?.RunOverlay.Preview());
		Register(plugin, config.LevelCardWindow, () => { });
		Register(plugin, config.MedalsWindow, () => { });
		Register(plugin, config.SplitsWindow, () => { });
	}

	/// <summary>
	///     The label, the little screen as wide as a setting's value and at most a few rows tall, under it the name of
	///     the place, and for a window with a priority how to set it. <paramref name="pointed" /> runs while the
	///     pointer is on it.
	/// </summary>
	public static void Draw(ImGui gui, HudWindow window, Action pointed)
	{
		float full = gui.GetLayoutWidth();
		float labelWidth = UiMetrics.LabelWidth(full);
		float line = gui.GetRowHeight();
		float screenHeight = Mathf.Min((full - labelWidth) * 9f / 16f, line * _screenRows);
		float screenWidth = screenHeight * 16f / 9f;
		float hint = window.Priority == null ? 0f : line * _hintRows;

		ImRect row = gui.AddLayoutRectWithSpacing(full, screenHeight + line + hint);
		DrawPriorityHint(gui, new ImRect(row.X + labelWidth, row.Y, row.W - labelWidth, hint));
		row = new ImRect(row.X, row.Y + hint, row.W, row.H - hint);
		ImRect labelRect = row.TakeLeft(labelWidth, out ImRect value);
		ImRect screen = new(value.X, value.Top - screenHeight, screenWidth, screenHeight);

		UiFields.Describe(gui, row, window.Name, window.Layout.Description.Description);
		RunIfPointed(gui, row, pointed);

		UiText.Left(gui, window.Name, Color.Style.Text.Muted, new ImRect(labelRect.X, labelRect.Top - line, labelRect.W,
			line));

		gui.Canvas.Rect(Grown(screen), Color.Style.Surface.Outline, line * 0.3f);
		gui.Canvas.Rect(screen, Color.Style.Surface.Tile, line * 0.3f);

		ImRect area = Shrunk(screen, screen.H * _padding);

		foreach ((HudLayout layout, HudVertical vertical, HudHorizontal horizontal) in _places)
		{
			DrawPlace(gui, Shape(area, layout, vertical, horizontal), window, layout, vertical, horizontal);
		}

		UiText.Centre(gui, Caption(gui, area, window), Color.Style.Text.Default,
			new ImRect(value.X, value.Y, screenWidth, line), gui.Style.Layout.TextSize);
	}

	/// <summary>How a right click sets the priority and what it does, under the caption.</summary>
	private static void DrawPriorityHint(ImGui gui, ImRect rect)
	{
		if (rect.H <= 0f)
		{
			return;
		}

		UiText.Wrapped(gui, _priorityHint, Color.Style.Text.Muted, rect, gui.Style.Layout.TextSize * _hintSize);
	}

	/// <summary>
	///     The window's little screen in its layout's row of ZeepSDK's mod settings. The two halves of the place draw
	///     nothing there, since the screen already sets them.
	/// </summary>
	private static void Register(Plugin plugin, HudWindow window, Action pointed)
	{
		SettingsApi.SetConfigEntryDrawer(plugin, window.Layout, (gui, context, entry) => DrawInSettings(gui, window,
			pointed));
		SettingsApi.SetConfigEntryDrawer(plugin, window.Vertical, (gui, context, entry) => { });
		SettingsApi.SetConfigEntryDrawer(plugin, window.Horizontal, (gui, context, entry) => { });
	}

	private static void RunIfPointed(ImGui gui, ImRect row, Action pointed)
	{
		if (!row.Contains(gui.Input.MousePosition))
		{
			return;
		}

		pointed();
	}

	/// <summary>The mod settings window is not one of ATH's, so the theme is read for it first.</summary>
	private static void DrawInSettings(ImGui gui, HudWindow window, Action pointed)
	{
		UiTheme.Read(gui);
		Draw(gui, window, pointed);
	}

	/// <summary>One place as a button: ATH's purple while picked, lighter under the pointer.</summary>
	private static void DrawPlace(ImGui gui, ImRect shape, HudWindow window, HudLayout layout,
		HudVertical vertical, HudHorizontal horizontal)
	{
		uint id = gui.GetNextControlId();
		UiFocus.Register(id, shape);
		bool clicked = gui.InvisibleButton(id, shape) || UiFocus.Accepted(id);
		bool picked = Picked(window, layout, vertical, horizontal);
		float radius = Mathf.Min(shape.W, shape.H) * 0.35f;

		bool pointed = shape.Contains(gui.Input.MousePosition);
		bool stepped = window.Priority != null && pointed && Input.GetMouseButtonDown(1);

		gui.Canvas.Rect(Grown(shape), Color.Style.Surface.Outline, radius);
		gui.Canvas.Rect(shape, Fill(gui, id, picked), radius);
		DrawPriority(gui, shape, window, picked);

		if (!clicked && !stepped)
		{
			return;
		}

		window.Layout.Value = layout;
		window.Vertical.Value = vertical;
		window.Horizontal.Value = horizontal;
		StepPriority(window, stepped);
	}

	/// <summary>The picked place's priority on it, for a window that has one.</summary>
	private static void DrawPriority(ImGui gui, ImRect shape, HudWindow window, bool picked)
	{
		if (!picked || window.Priority == null)
		{
			return;
		}

		UiText.Centre(gui, UiNumbers.Text(window.Priority.Value), Color.Style.Surface.White, shape,
			Mathf.Min(shape.W, shape.H) * 0.8f);
	}

	/// <summary>A right click steps the priority on, from the lowest back to the top.</summary>
	private static void StepPriority(HudWindow window, bool stepped)
	{
		if (!stepped)
		{
			return;
		}

		int next = window.Priority.Value + 1;

		window.Priority.Value = next > HudWindow.LowestPriority ? HudWindow.TopPriority : next;
	}

	private static Color32 Fill(ImGui gui, uint id, bool picked)
	{
		if (picked)
		{
			return Color.Zeepkist.Medal.Author;
		}

		return gui.IsControlHovered(id) ? Color.Style.Surface.ButtonHovered : Color.Style.Surface.Button;
	}

	private static bool Picked(HudWindow window, HudLayout layout, HudVertical vertical, HudHorizontal horizontal)
	{
		return window.Layout.Value == layout
		       && RunBarPlacement.Row(layout, window.Vertical.Value) == vertical
		       && RunBarPlacement.Column(layout, window.Horizontal.Value) == horizontal;
	}

	/// <summary>The name of the place under the pointer, or of the one picked while the pointer is elsewhere.</summary>
	private static string Caption(ImGui gui, ImRect area, HudWindow window)
	{
		foreach ((HudLayout layout, HudVertical vertical, HudHorizontal horizontal) in _places)
		{
			if (!Shape(area, layout, vertical, horizontal).Contains(gui.Input.MousePosition))
			{
				continue;
			}

			return Name(layout, vertical, horizontal);
		}

		HudLayout picked = window.Layout.Value;

		return Name(picked, RunBarPlacement.Row(picked, window.Vertical.Value),
			RunBarPlacement.Column(picked, window.Horizontal.Value));
	}

	/// <summary>"Corner - Top Right", or "Horizontal - Top" for the middle of an edge.</summary>
	private static string Name(HudLayout layout, HudVertical vertical, HudHorizontal horizontal)
	{
		if (vertical == HudVertical.Middle)
		{
			return layout + " - " + horizontal;
		}

		if (horizontal == HudHorizontal.Center)
		{
			return layout + " - " + vertical;
		}

		return layout + " - " + vertical + " " + horizontal;
	}

	private static ImRect Shape(ImRect area, HudLayout layout, HudVertical vertical, HudHorizontal horizontal)
	{
		switch (layout)
		{
			case HudLayout.Corner:
				return Corner(area, vertical, horizontal);
			case HudLayout.Vertical:
				return Column(area, vertical, horizontal);
			default:
				return Bar(area, vertical, horizontal);
		}
	}

	/// <summary>The square in the corner itself.</summary>
	private static ImRect Corner(ImRect area, HudVertical vertical, HudHorizontal horizontal)
	{
		float size = area.H * _thickness;
		float x = horizontal == HudHorizontal.Left ? area.X : area.Right - size;
		float y = vertical == HudVertical.Top ? area.Top - size : area.Y;

		return new ImRect(x, y, size, size);
	}

	/// <summary>A lying bar along the top or bottom edge: next to a corner's square, or in the middle.</summary>
	private static ImRect Bar(ImRect area, HudVertical vertical, HudHorizontal horizontal)
	{
		float thickness = area.H * _thickness;
		float inset = thickness + area.H * _gap;
		float length = area.W * _barLength;

		float x = horizontal switch
		{
			HudHorizontal.Left => area.X + inset,
			HudHorizontal.Right => area.Right - inset - length,
			_ => area.X + (area.W - length) * 0.5f
		};

		float y = vertical == HudVertical.Top ? area.Top - thickness : area.Y;

		return new ImRect(x, y, length, thickness);
	}

	/// <summary>A standing column down the left or right side: next to a corner's square, or in the middle.</summary>
	private static ImRect Column(ImRect area, HudVertical vertical, HudHorizontal horizontal)
	{
		float thickness = area.H * _thickness;
		float inset = thickness + area.H * _gap;
		float length = area.H * _columnLength;

		float x = horizontal == HudHorizontal.Left ? area.X : area.Right - thickness;

		float y = vertical switch
		{
			HudVertical.Top => area.Top - inset - length,
			HudVertical.Bottom => area.Y + inset,
			_ => area.Y + (area.H - length) * 0.5f
		};

		return new ImRect(x, y, thickness, length);
	}

	/// <summary>A hairline's worth bigger on every side, for the outline drawn behind a fill.</summary>
	private static ImRect Grown(ImRect rect)
	{
		return Shrunk(rect, -1f);
	}

	private static ImRect Shrunk(ImRect rect, float by)
	{
		return new ImRect(rect.X + by, rect.Y + by, rect.W - by * 2f, rect.H - by * 2f);
	}
}
