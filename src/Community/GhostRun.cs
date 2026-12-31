using UnityEngine;

namespace AuthorTimeHunting.Community;

/// <summary>The attempt another player is on, as it was last seen.</summary>
public class GhostRun
{
	/// <summary>Where the driver's head was, which is what the game's finish reacts to.</summary>
	public Vector3 Head { get; set; }

	public float RunTime { get; set; }

	/// <summary>The player's best time on the level, or 0 for none. A new one means a finish.</summary>
	public float Best { get; set; }

	public bool Finished { get; set; }

	/// <summary>Whether the driver was seen outside the finish: a new attempt can begin where the last one ended.</summary>
	public bool Started { get; set; }
}
