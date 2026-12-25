using System;
using System.Linq;
using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.Util;
using Imui.Controls;
using Imui.Core;
using UnityEngine;
using ZeepSDK.Settings;

namespace AuthorTimeHunting.UI.Screens;

/// <summary>
///     The settings' little screen for placing the Run Bar: every place it can take, drawn in the shape it takes
///     there - a lying bar, a standing column, a corner square. One click picks the layout and the place together.
/// </summary>
public static class RunBarPicker
{
	private const string _label = "Run Bar";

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

	private static readonly (RunBarLayout Layout, HudVertical Vertical, HudHorizontal Horizontal)[] _places = (
		from RunBarLayout layout in Enum.GetValues(typeof(RunBarLayout))
		from HudVertical vertical in Enum.GetValues(typeof(HudVertical))
		from HudHorizontal horizontal in Enum.GetValues(typeof(HudHorizontal))
		where RunBarPlacement.Allows(layout, vertical, horizontal)
		select (layout, vertical, horizontal)).ToArray();

	/// <summary>
	///     Puts the little screen into ZeepSDK's mod settings too, in the row of the layout. The two halves of the
	///     place draw nothing there, since the screen already sets them.
	/// </summary>
	public static void Register(Plugin plugin)
	{
		PluginConfig config = plugin.MyConfig;

		SettingsApi.SetConfigEntryDrawer(plugin, config.RunBarLayout, (gui, context, entry) => DrawInSettings(gui, config));
		SettingsApi.SetConfigEntryDrawer(plugin, config.RunBarVertical, (gui, context, entry) => { });
		SettingsApi.SetConfigEntryDrawer(plugin, config.RunBarHorizontal, (gui, context, entry) => { });
	}

	/// <summary>The label, the little screen as wide as a setting's value, and under it the name of the place.</summary>
	public static void Draw(ImGui gui, PluginConfig config)
	{
		float full = gui.GetLayoutWidth();
		float labelWidth = UiMetrics.LabelWidth(full);
		float screenHeight = (full - labelWidth) * 9f / 16f;
		float line = gui.GetRowHeight();

		ImRect row = gui.AddLayoutRectWithSpacing(full, screenHeight + line);
		ImRect labelRect = row.TakeLeft(labelWidth, out ImRect value);
		ImRect screen = new(value.X, value.Top - screenHeight, value.W, screenHeight);

		UiFields.Describe(gui, row, _label, config.RunBarLayout.Description.Description);
		PreviewIfPointed(gui, row);

		UiText.Left(gui, _label, Color.Style.Text.Muted, new ImRect(labelRect.X, labelRect.Top - line, labelRect.W,
			line));

		gui.Canvas.Rect(Grown(screen), Color.Style.Surface.Outline, line * 0.3f);
		gui.Canvas.Rect(screen, Color.Style.Surface.Tile, line * 0.3f);

		ImRect area = Shrunk(screen, screen.H * _padding);

		foreach ((RunBarLayout layout, HudVertical vertical, HudHorizontal horizontal) in _places)
		{
			DrawPlace(gui, Shape(area, layout, vertical, horizontal), config, layout, vertical, horizontal);
		}

		UiText.Centre(gui, Caption(gui, area, config), Color.Style.Text.Default,
			new ImRect(value.X, value.Y, value.W, line), gui.Style.Layout.TextSize);
	}

	/// <summary>While the pointer is on the picker, the Run Bar shows where it would be, made up if no hunt runs.</summary>
	private static void PreviewIfPointed(ImGui gui, ImRect row)
	{
		if (!row.Contains(gui.Input.MousePosition))
		{
			return;
		}

		Plugin.Instance.Services?.RunOverlay.Preview();
	}

	/// <summary>The mod settings window is not one of ATH's, so the theme is read for it first.</summary>
	private static void DrawInSettings(ImGui gui, PluginConfig config)
	{
		UiTheme.Read(gui);
		Draw(gui, config);
	}

	/// <summary>One place as a button: ATH's purple while picked, lighter under the pointer.</summary>
	private static void DrawPlace(ImGui gui, ImRect shape, PluginConfig config, RunBarLayout layout,
		HudVertical vertical, HudHorizontal horizontal)
	{
		uint id = gui.GetNextControlId();
		UiFocus.Register(id, shape);
		bool clicked = gui.InvisibleButton(id, shape) || UiFocus.Accepted(id);
		bool picked = Picked(config, layout, vertical, horizontal);
		float radius = Mathf.Min(shape.W, shape.H) * 0.35f;

		gui.Canvas.Rect(Grown(shape), Color.Style.Surface.Outline, radius);
		gui.Canvas.Rect(shape, Fill(gui, id, picked), radius);

		if (!clicked)
		{
			return;
		}

		config.RunBarLayout.Value = layout;
		config.RunBarVertical.Value = vertical;
		config.RunBarHorizontal.Value = horizontal;
	}

	private static Color32 Fill(ImGui gui, uint id, bool picked)
	{
		if (picked)
		{
			return Color.Zeepkist.Medal.Author;
		}

		return gui.IsControlHovered(id) ? Color.Style.Surface.ButtonHovered : Color.Style.Surface.Button;
	}

	private static bool Picked(PluginConfig config, RunBarLayout layout, HudVertical vertical,
		HudHorizontal horizontal)
	{
		return config.RunBarLayout.Value == layout
		       && RunBarPlacement.Row(layout, config.RunBarVertical.Value) == vertical
		       && RunBarPlacement.Column(layout, config.RunBarHorizontal.Value) == horizontal;
	}

	/// <summary>The name of the place under the pointer, or of the one picked while the pointer is elsewhere.</summary>
	private static string Caption(ImGui gui, ImRect area, PluginConfig config)
	{
		foreach ((RunBarLayout layout, HudVertical vertical, HudHorizontal horizontal) in _places)
		{
			if (!Shape(area, layout, vertical, horizontal).Contains(gui.Input.MousePosition))
			{
				continue;
			}

			return Name(layout, vertical, horizontal);
		}

		RunBarLayout picked = config.RunBarLayout.Value;

		return Name(picked, RunBarPlacement.Row(picked, config.RunBarVertical.Value),
			RunBarPlacement.Column(picked, config.RunBarHorizontal.Value));
	}

	/// <summary>"Corner - Top Right", or "Horizontal - Top" for the middle of an edge.</summary>
	private static string Name(RunBarLayout layout, HudVertical vertical, HudHorizontal horizontal)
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

	private static ImRect Shape(ImRect area, RunBarLayout layout, HudVertical vertical, HudHorizontal horizontal)
	{
		switch (layout)
		{
			case RunBarLayout.Corner:
				return Corner(area, vertical, horizontal);
			case RunBarLayout.Vertical:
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
