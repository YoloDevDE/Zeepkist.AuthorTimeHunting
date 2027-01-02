using System.Linq;
using AuthorTimeHunting.RunBar;
using BepInEx.Configuration;

namespace AuthorTimeHunting.QuickEdit;

/// <summary>
///     One HUD window's settings: its shape and place on the screen, its priority among the windows sharing it, how
///     far it is moved from there, and how big and solid it is. What an element cannot do is null.
/// </summary>
public class HudWindow(string name)
{
	/// <summary>The highest priority, which goes first among the windows sharing a place.</summary>
	public const int TopPriority = 1;

	public const int LowestPriority = 5;

	/// <summary>The window's name as its settings start: "Hunt Bar", "Medals".</summary>
	public string Name { get; } = name;

	/// <summary>The shape and the place; null for the Finish Panel, whose place is fixed.</summary>
	public ConfigEntry<HudLayout> Layout { get; set; }

	public ConfigEntry<HudVertical> Vertical { get; set; }

	public ConfigEntry<HudHorizontal> Horizontal { get; set; }

	public ConfigEntry<int> OffsetX { get; set; }

	public ConfigEntry<int> OffsetY { get; set; }

	public ConfigEntry<int> Scale { get; set; }

	/// <summary>How big the text is in rows that keep their size; null where the text is what the rows are made of.</summary>
	public ConfigEntry<int> Font { get; set; }

	public ConfigEntry<int> Opacity { get; set; }

	/// <summary>What the window does while an attempt is being driven; null for one not there then.</summary>
	public ConfigEntry<DrivingMode> WhileDriving { get; set; }

	/// <summary>Where the window goes among the others in its place, 1 first; null for one that never shares a place.</summary>
	public ConfigEntry<int> Priority { get; set; }

	/// <summary>How far the window is stretched sideways and up and down; null for one that keeps its shape.</summary>
	public ConfigEntry<int> Width { get; set; }

	public ConfigEntry<int> Height { get; set; }

	/// <summary>Every one of its settings, for a button that puts them back.</summary>
	public ConfigEntryBase[] Entries
	{
		get
		{
			ConfigEntryBase[] all =
			[
				Layout, Vertical, Horizontal, OffsetX, OffsetY, Scale, Font, Opacity, WhileDriving, Priority, Width, Height,
			];

			return all.Where(entry => entry != null).ToArray();
		}
	}

	/// <summary>Whether the window reads bottom to top: as <paramref name="mode" /> says, or on Auto while it stands at the bottom.</summary>
	public bool Flipped(ConfigEntry<MirrorMode> mode)
	{
		return mode.Value switch
		{
			MirrorMode.On => true,
			MirrorMode.Off => false,
			_ => RunBarPlacement.Row(Layout.Value, Vertical.Value) == HudVertical.Bottom,
		};
	}

	/// <summary>Whether the window reads right to left: as <paramref name="mode" /> says, or on Auto while it stands on the left.</summary>
	public bool Mirrored(ConfigEntry<MirrorMode> mode)
	{
		return mode.Value switch
		{
			MirrorMode.On => true,
			MirrorMode.Off => false,
			_ => RunBarPlacement.Column(Layout.Value, Horizontal.Value) == HudHorizontal.Left,
		};
	}
}
