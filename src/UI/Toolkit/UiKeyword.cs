using UnityEngine;

namespace AuthorTimeHunting.UI.Toolkit;

/// <summary>How a keyword of rich text looks: its color, and the medal in front of it where it names one.</summary>
public class UiKeyword
{
	public UiKeyword(Color32 colour, Texture2D medal)
	{
		Colour = colour;
		Medal = medal;
	}

	public Color32 Colour { get; }

	/// <summary>The medal drawn in front of the keyword. Null for a keyword without one.</summary>
	public Texture2D Medal { get; }

	/// <summary>Whether it is a value like "60s": slanted, and never broken over two lines.</summary>
	public bool IsValue { get; set; }
}
