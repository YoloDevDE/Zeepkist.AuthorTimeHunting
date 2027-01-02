using System.Collections.Generic;

namespace AuthorTimeHunting.Entities;

/// <summary>What the player's zeepkist does in one frame, as far as the trophies care.</summary>
public class DrivingSample
{
	/// <summary>How fast a zeepkist turns around itself before ZeepStyle plays its "oiia", in degrees a second.</summary>
	public const double OiiaDegreesPerSecond = 600d;

	public DrivingSample(
		double speedKmh,
		bool armsUp,
		int groundedWheels,
		double spinDegrees,
		IReadOnlyList<string> surfaces,
		bool touched,
		int steerDirection,
		double catMeters
	)
	{
		GroundedWheels = groundedWheels;
		Surfaces = surfaces;
		SpeedKmh = speedKmh;
		ArmsUp = armsUp;
		SpinDegrees = spinDegrees;
		Touched = touched;
		SteerDirection = steerDirection;
		CatMeters = catMeters;
	}

	public double SpeedKmh { get; }

	public bool ArmsUp { get; }

	/// <summary>How many wheels touch the ground, 0 to 4.</summary>
	public int GroundedWheels { get; }

	/// <summary>Every wheel off the ground.</summary>
	public bool Airborne => GroundedWheels == 0;

	/// <summary>How fast the zeepkist turns around itself, in degrees a second.</summary>
	public double SpinDegrees { get; }

	/// <summary>Turning at least as fast as ZeepStyle plays its "oiia", in the air or sliding on the ground.</summary>
	public bool Spinning => SpinDegrees >= OiiaDegreesPerSecond;

	/// <summary>The surfaces under the wheels, by the names GameSurfaces gives them.</summary>
	public IReadOnlyList<string> Surfaces { get; }

	/// <summary>Whether the player turns the wheels more than a hair, brakes or holds the arms up.</summary>
	public bool Touched { get; }

	/// <summary>-1 while the player steers left, 1 while right, 0 while neither. In the air it is the roll.</summary>
	public int SteerDirection { get; }

	/// <summary>How far the nearest cat is, infinity without one on the level.</summary>
	public double CatMeters { get; }
}
