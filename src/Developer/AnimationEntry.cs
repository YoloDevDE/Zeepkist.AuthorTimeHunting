using System;
using AuthorTimeHunting.UI.Toolkit;

namespace AuthorTimeHunting.Developer;

/// <summary>One button of the Animation Test, and what it plays.</summary>
public class AnimationEntry(AnimationGroup group, UiIcon icon, string label, Action play, float seconds = 1.5f)
{
	public AnimationGroup Group { get; } = group;

	public UiIcon Icon { get; } = icon;

	public string Label { get; } = label;

	public Action Play { get; } = play;

	/// <summary>How long it takes until all of it shows, for the Screenshot Tour.</summary>
	public float Seconds { get; } = seconds;
}
