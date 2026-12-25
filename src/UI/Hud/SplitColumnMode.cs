namespace AuthorTimeHunting.UI.Hud;

/// <summary>Which numbers the splits show for a checkpoint, as the second button beside them steps through them.</summary>
public enum SplitColumnMode
{
	/// <summary>The time over the one to beat, the difference, the speed over the one to beat.</summary>
	Full,

	/// <summary>The time over the one to beat and the difference, no speed.</summary>
	Time,

	/// <summary>Only the difference: the narrowest.</summary>
	Delta,

	/// <summary>The speed over the one to beat and how far off it is, no times.</summary>
	Speed,

	/// <summary>The time over its difference, the speed over its difference: two columns.</summary>
	Compact
}
