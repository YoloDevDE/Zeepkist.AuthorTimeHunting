namespace AuthorTimeHunting.Gamemodes;

/// <summary>When a Community Medal Hunt moves the whole lobby on to the next level.</summary>
public enum LevelAdvance
{
	/// <summary>The first medal starts a countdown for everyone else, then the next level comes.</summary>
	SnipeWindow,

	/// <summary>Every level runs the same number of minutes.</summary>
	FixedTimer,

	/// <summary>The next level comes once enough of the lobby has the medal, or when the level's minutes run out.</summary>
	Quota
}
