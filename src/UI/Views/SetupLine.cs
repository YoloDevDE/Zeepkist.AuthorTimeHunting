using UnityEngine;

namespace AuthorTimeHunting.UI.Views;

/// <summary>One rule of the run about to start, as the Start Window prints it.</summary>
public readonly struct SetupLine
{
	public SetupLine(string label, string value, Color32 colour)
	{
		Label = label;
		Value = value;
		Colour = colour;
	}

	public string Label { get; }

	public string Value { get; }

	public Color32 Colour { get; }
}
