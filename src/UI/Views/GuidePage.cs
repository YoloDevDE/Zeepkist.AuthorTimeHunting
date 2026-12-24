using AuthorTimeHunting.UI.Toolkit;
using UnityEngine;

namespace AuthorTimeHunting.UI.Views;

/// <summary>One page of the Start Window's tutorial: a title with its symbol and color, and the blocks under it.</summary>
public class GuidePage
{
	public GuidePage(string title, UiIcon icon, Color32 colour, GuideBlock[] blocks)
	{
		Title = title;
		Icon = icon;
		Colour = colour;
		Blocks = blocks;
	}

	public string Title { get; }

	public UiIcon Icon { get; }

	public Color32 Colour { get; }

	public GuideBlock[] Blocks { get; }
}
