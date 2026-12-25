using System.Collections.Generic;

namespace AuthorTimeHunting.Entities;

/// <summary>What the player's zeepkist does in one frame, as far as the trophies care.</summary>
public class DrivingSample
{
	public DrivingSample(double speedKmh, bool armsUp, int groundedWheels, bool spinning, IReadOnlyList<string> surfaces)
	{
		GroundedWheels = groundedWheels;
		Surfaces = surfaces;
		SpeedKmh = speedKmh;
		ArmsUp = armsUp;
		Spinning = spinning;
	}

	public double SpeedKmh { get; }

	public bool ArmsUp { get; }

	/// <summary>How many wheels touch the ground, 0 to 4.</summary>
	public int GroundedWheels { get; }

	/// <summary>Every wheel off the ground.</summary>
	public bool Airborne => GroundedWheels == 0;

	/// <summary>In the air, turning around itself at least as fast as ZeepStyle plays its "oiia".</summary>
	public bool Spinning { get; }

	/// <summary>The surfaces under the wheels, by the names GameSurfaces gives them.</summary>
	public IReadOnlyList<string> Surfaces { get; }
}
