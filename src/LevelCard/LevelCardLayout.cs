namespace AuthorTimeHunting.LevelCard;

/// <summary>
///     How much a Level Card window shows: all of it, the narrow window, or for the Level Card itself the narrow window
///     only while driving.
/// </summary>
public enum LevelCardLayout
{
	/// <summary>Everything while no attempt is being driven, the narrow window while one is.</summary>
	Auto,

	/// <summary>The Level Card's picture, the Medals' differences.</summary>
	Full,

	/// <summary>The Level Card's picture tucked away, the Medals without their differences.</summary>
	Compact,
}
