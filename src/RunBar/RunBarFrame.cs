using AuthorTimeHunting.States;
using UnityEngine;

namespace AuthorTimeHunting.RunBar;

/// <summary>What the Hunt Bar shows in this frame, and how: the same for each of its shapes.</summary>
public class RunBarFrame
{
	public IHuntRun Run { get; set; }

	public RunHudView View { get; set; }

	public HudVertical Vertical { get; set; }

	public HudHorizontal Horizontal { get; set; }

	/// <summary>How far the Hunt Controls are out, eased: 0 in, 1 all the way out.</summary>
	public float Reveal { get; set; }

	/// <summary>How far what Compact tucks away is out, eased: 0 tucked away, 1 all of it there.</summary>
	public float Open { get; set; }

	/// <summary>The author count's color, green after a new one.</summary>
	public Color32 AuthorColour { get; set; }

	/// <summary>Whether what is on the left and on the right of the clock change sides, in the Horizontal layout.</summary>
	public bool Mirrored { get; set; }

	/// <summary>Whether what is over and under the clock change sides, in the Vertical layout.</summary>
	public bool Flipped { get; set; }

	public bool AtBottom => Vertical == HudVertical.Bottom;

	public bool AtLeft => Horizontal == HudHorizontal.Left;
}
