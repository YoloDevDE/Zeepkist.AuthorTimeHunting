using System.Collections.Generic;

namespace AuthorTimeHunting.Service;

/// <summary>
///     The surfaces a zeepkist can drive on, told apart the way GTR tells them: by the number the game gives each
///     surface's physics, with every wheel counting as soap while the zeepkist is in its soap state.
/// </summary>
public static class GameSurfaces
{
	/// <summary>What the three kinds of ice are called once they are counted as one.</summary>
	private const string _ice = "Ice";

	/// <summary>The zeepkist state in which GTR counts every grounded wheel as on soap.</summary>
	private const int _soapState = 1;

	/// <summary>Every surface by the physics' logic output, in its order: 0 is tarmac, 8 the slipperiest ice.</summary>
	private static readonly string[] _names = ["Tarmac", "Grass", "Sand", "Mud", "Soap", "Wood", "Ice 1", "Ice 2", "Ice 3"];

	/// <summary>The surfaces under the wheels this frame, filled anew on every call.</summary>
	private static readonly List<string> _underWheels = [];

	/// <summary>Every surface there is.</summary>
	public static IReadOnlyList<string> All => _names;

	/// <summary>The surface with every kind of ice counted as one.</summary>
	public static string Merged(string surface)
	{
		return surface.StartsWith(_ice) ? _ice : surface;
	}

	/// <summary>The surfaces the grounded wheels stand on this frame. The list is reused: read it before the next call.</summary>
	public static IReadOnlyList<string> UnderWheels(New_ControlCar car)
	{
		_underWheels.Clear();

		foreach (New_CustomWheel wheel in car.GetWheels())
		{
			string surface = wheel != null && wheel.enabled && wheel.IsGrounded() ? NameOf(car, wheel) : null;

			if (surface == null || _underWheels.Contains(surface))
			{
				continue;
			}

			_underWheels.Add(surface);
		}

		return _underWheels;
	}

	/// <summary>The wheel's surface, or null for one GTR does not know either.</summary>
	private static string NameOf(New_ControlCar car, New_CustomWheel wheel)
	{
		if (car.currentZeepkistState == _soapState)
		{
			return _names[4];
		}

		MaterialHolder surface = wheel.GetCurrentSurface();

		if (surface == null || surface.physics == null)
		{
			return null;
		}

		int output = surface.physics.logicOutput;

		return output >= 0 && output < _names.Length ? _names[output] : null;
	}
}
