namespace AuthorTimeHunting.Gamemodes;

/// <summary>Which workshop levels a hunt draws from.</summary>
public enum LevelPool
{
	Any,

	/// <summary>Levels nobody has a record on yet.</summary>
	NoRecords,

	/// <summary>Levels whose world record is still slower than <see cref="RunSettings.UnbeatenMedal" />.</summary>
	Unbeaten,

	/// <summary>Levels somebody has <see cref="RunSettings.BeatenMedal" /> on.</summary>
	Beaten,
}
