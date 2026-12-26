using AuthorTimeHunting.RunBar;
using BepInEx.Configuration;

namespace AuthorTimeHunting.QuickEdit;

/// <summary>
///     One HUD window's settings: its shape and place on the screen, its priority among the windows sharing it, how
///     far it is moved from there, and how big and solid it is.
/// </summary>
public class HudWindow
{
	/// <summary>The highest priority, which goes first among the windows sharing a place.</summary>
	public const int TopPriority = 1;

	public const int LowestPriority = 5;

	public HudWindow(string name, ConfigEntry<HudLayout> layout, ConfigEntry<HudVertical> vertical,
		ConfigEntry<HudHorizontal> horizontal, ConfigEntry<int> offsetX, ConfigEntry<int> offsetY,
		ConfigEntry<int> scale, ConfigEntry<int> font, ConfigEntry<int> opacity, ConfigEntry<int> priority,
		ConfigEntry<bool> themeOverride, ConfigEntry<ZeepStyle> theme)
	{
		Name = name;
		Layout = layout;
		Vertical = vertical;
		Horizontal = horizontal;
		OffsetX = offsetX;
		OffsetY = offsetY;
		Scale = scale;
		Font = font;
		Opacity = opacity;
		Priority = priority;
		ThemeOverride = themeOverride;
		Theme = theme;
	}

	/// <summary>The window's name as its settings start: "Run Bar", "Medals".</summary>
	public string Name { get; }

	public ConfigEntry<HudLayout> Layout { get; }

	public ConfigEntry<HudVertical> Vertical { get; }

	public ConfigEntry<HudHorizontal> Horizontal { get; }

	public ConfigEntry<int> OffsetX { get; }

	public ConfigEntry<int> OffsetY { get; }

	public ConfigEntry<int> Scale { get; }

	public ConfigEntry<int> Font { get; }

	public ConfigEntry<int> Opacity { get; }

	/// <summary>Where the window goes among the others in its place, 1 first; null for one that never shares a place.</summary>
	public ConfigEntry<int> Priority { get; }

	/// <summary>Whether the window is drawn in <see cref="Theme" /> rather than the HUD's or ZeepSDK's.</summary>
	public ConfigEntry<bool> ThemeOverride { get; }

	public ConfigEntry<ZeepStyle> Theme { get; }

	/// <summary>Whether the window reads right to left: as <paramref name="mode" /> says, or on Auto while it stands on the left.</summary>
	public bool Mirrored(ConfigEntry<MirrorMode> mode)
	{
		return mode.Value switch
		{
			MirrorMode.On => true,
			MirrorMode.Off => false,
			_ => RunBarPlacement.Column(Layout.Value, Horizontal.Value) == HudHorizontal.Left
		};
	}

	/// <summary>Whether the window reads bottom to top: as <paramref name="mode" /> says, or on Auto while it stands at the bottom.</summary>
	public bool Flipped(ConfigEntry<MirrorMode> mode)
	{
		return mode.Value switch
		{
			MirrorMode.On => true,
			MirrorMode.Off => false,
			_ => RunBarPlacement.Row(Layout.Value, Vertical.Value) == HudVertical.Bottom
		};
	}

	/// <summary>Every one of its settings, for a button that puts them back.</summary>
	public ConfigEntryBase[] Entries
	{
		get
		{
			ConfigEntryBase[] placed =
				[Layout, Vertical, Horizontal, OffsetX, OffsetY, Scale, Font, Opacity, ThemeOverride, Theme];

			if (Priority == null)
			{
				return placed;
			}

			return [.. placed, Priority];
		}
	}
}
