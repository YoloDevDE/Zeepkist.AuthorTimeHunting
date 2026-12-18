namespace AuthorTimeHunting.Gamemodes;

/// <summary>Which workshop levels a hunt draws from.</summary>
public enum LevelPool
{
	Any,

	/// <summary>Levels nobody has a record on yet.</summary>
	NoRecords,

	/// <summary>Levels whose world record is still slower than the author time.</summary>
	UnbeatenAuthor,

	/// <summary>Levels the backend has calculated apex and expert medals for, and that have a world record.</summary>
	WithMedals
}
