using System.Collections.Generic;
using AuthorTimeHunting.UI.Toolkit;
using Imui.Core;
using Imui.Style;

namespace AuthorTimeHunting.QuickEdit;

/// <summary>
///     The theme a HUD window is drawn in: its own while it overrides, else the HUD's while that overrides
///     ZeepSDK's, else ZeepSDK's own. Each theme is built once and kept.
/// </summary>
public static class HudTheme
{
	private static readonly Dictionary<ZeepStyle, ImStyleSheet> _sheets = new();

	/// <summary>Puts the window's theme on and hands back the style it replaced, for <see cref="Pop" />.</summary>
	public static ImStyleSheet Push(ImGui gui, HudWindow window)
	{
		ImStyleSheet previous = gui.Style;
		PluginConfig config = Plugin.Instance.MyConfig;

		if (window.ThemeOverride.Value)
		{
			gui.Style = Sheet(gui, window.Theme.Value);
			UiTheme.Read(gui);
			return previous;
		}

		if (config.HudThemeOverride.Value)
		{
			gui.Style = Sheet(gui, config.HudTheme.Value);
		}

		UiTheme.Read(gui);

		return previous;
	}

	public static void Pop(ImGui gui, ImStyleSheet previous)
	{
		gui.Style = previous;
		UiTheme.Read(gui);
	}

	/// <summary>"Light Touch" for ZeepSDK's LightTough, every other theme by its own name.</summary>
	public static string Name(ZeepStyle style)
	{
		return style switch
		{
			ZeepStyle.LightTough => "Light Touch",
			ZeepStyle.DarkTouch => "Dark Touch",
			_ => style.ToString()
		};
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
			_ => ImThemeBuiltin.Light()
		};
	}
}
