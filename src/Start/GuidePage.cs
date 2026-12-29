using AuthorTimeHunting.UI.Toolkit;
using UnityEngine;

namespace AuthorTimeHunting.Start;

/// <summary>One page of the Start Window's tutorial: a title with its symbol and color, and the blocks under it.</summary>
public class GuidePage
{
	public GuidePage(string title, UiIcon icon, Color32 colour, GuideBlock[] blocks,
		HudSpot spot = HudSpot.None)
	{
		Title = title;
		Icon = icon;
		Colour = colour;
		Blocks = blocks;
		Spot = spot;
	}

	public string Title { get; }

	public UiIcon Icon { get; }

	public Color32 Colour { get; }

	public GuideBlock[] Blocks { get; }

	/// <summary>The part of the HUD the page is about, which lights up while it shows.</summary>
	public HudSpot Spot { get; }
}
