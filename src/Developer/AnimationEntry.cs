using System;
using AuthorTimeHunting.UI.Toolkit;

namespace AuthorTimeHunting.Developer;

/// <summary>One button of the Animation Test, and what it plays.</summary>
public class AnimationEntry(AnimationGroup group, UiIcon icon, string label, Action play)
{
	public AnimationGroup Group { get; } = group;

	public UiIcon Icon { get; } = icon;

	public string Label { get; } = label;

	public Action Play { get; } = play;
}
