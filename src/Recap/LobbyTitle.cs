using AuthorTimeHunting.UI.Toolkit;
using UnityEngine;

namespace AuthorTimeHunting.Recap;

/// <summary>What a player stood out with on a level, as a small badge behind their name on the lobby's Level Summary.</summary>
public class LobbyTitle
{
	public LobbyTitle(UiIcon icon, string text, Color32 colour)
	{
		Icon = icon;
		Text = text;
		Colour = colour;
	}

	public UiIcon Icon { get; }

	public string Text { get; }

	public Color32 Colour { get; }
}
