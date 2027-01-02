using System.Collections.Generic;
using AuthorTimeHunting.UI.Toolkit;
using Imui.Core;
using Imui.Style;
using UnityEngine;

namespace AuthorTimeHunting.QuickEdit;

/// <summary>
///     The theme all of ATH is drawn in: the one that overrides ZeepSDK's, or ZeepSDK's own, with more room around
///     everything than Imui leaves. Each theme is built once and kept.
/// </summary>
public static class HudTheme
{
	/// <summary>The room between rows, between things in a row and inside a window's edge, against the text size.</summary>
	private const float _spacing = 0.3f;

	private const float _innerSpacing = 0.4f;

	private const float _padding = 0.8f;

	private static readonly Dictionary<ZeepStyle, ImStyleSheet> _sheets = new();

	/// <summary>"Light Touch" for ZeepSDK's LightTough, every other theme by its own name.</summary>
	public static string Name(ZeepStyle style)
	{
		return style switch
		{
			ZeepStyle.LightTough => "Light Touch",
			ZeepStyle.DarkTouch => "Dark Touch",
			_ => style.ToString(),
		};
	}

	public static void Pop(ImGui gui, ImStyleSheet previous)
	{
		gui.Style = previous;
		UiTheme.Read(gui);
	}

	/// <summary>Puts ATH's theme on and hands back the style it replaced, for <see cref="Pop" />.</summary>
	public static ImStyleSheet Push(ImGui gui)
	{
		PluginConfig config = Plugin.Instance.MyConfig;
		ImStyleSheet previous = gui.Style;

		if (config.ThemeOverride.Value)
		{
			gui.Style = Sheet(gui, config.Theme.Value);
		}

		Widen(gui);
		UiTheme.Read(gui);

		return previous;
	}

	/// <summary>The theme's style, built the first time it is asked for.</summary>
	private static ImStyleSheet Sheet(ImGui gui, ZeepStyle style)
	{
		if (_sheets.TryGetValue(style, out ImStyleSheet sheet))
		{
			return sheet;
		}

		ImStyleSheet current = gui.Style;

		gui.SetTheme(Theme(style));
		_sheets[style] = gui.Style;
		gui.Style = current;

		return _sheets[style];
	}

	/// <summary>The Imui theme ZeepSDK builds for the style.</summary>
	private static ImTheme Theme(ZeepStyle style)
	{
		return style switch
		{
			ZeepStyle.LightTough => ImThemeBuiltin.LightTouch(),
			ZeepStyle.Dark => ImThemeBuiltin.Dark(),
			ZeepStyle.DarkTouch => ImThemeBuiltin.DarkTouch(),
			ZeepStyle.Dear => ImThemeBuiltin.Dear(),
			ZeepStyle.Orange => ImThemeBuiltin.Orange(),
			ZeepStyle.Terminal => ImThemeBuiltin.Terminal(),
			ZeepStyle.Wire => ImThemeBuiltin.Wire(),
			_ => ImThemeBuiltin.Light(),
		};
	}

	/// <summary>Never less room than the theme itself leaves.</summary>
	private static void Widen(ImGui gui)
	{
		float text = gui.Style.Layout.TextSize;

		gui.Style.Layout.Spacing = Mathf.Max(gui.Style.Layout.Spacing, text * _spacing);
		gui.Style.Layout.InnerSpacing = Mathf.Max(gui.Style.Layout.InnerSpacing, text * _innerSpacing);
		gui.Style.Window.ContentPadding = text * _padding;
	}
}
