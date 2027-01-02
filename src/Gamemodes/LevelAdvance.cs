namespace AuthorTimeHunting.Gamemodes;

/// <summary>When a Community Medal Hunt moves the whole lobby on to the next level.</summary>
public enum LevelAdvance
{
	/// <summary>The first medal starts a countdown for everyone else, then the next level comes.</summary>
	SnipeWindow,

	/// <summary>Every level runs the same number of minutes.</summary>
	FixedTimer,

	/// <summary>
	///     The next level comes once enough of the lobby has the medal - a share of it or a number of players - or when
	///     the level's minutes run out, if it has any.
	/// </summary>
	Quota,

	/// <summary>Only a skip moves the lobby on, the host's or a vote.</summary>
	Manual,

	/// <summary>The first medal starts the countdown, and enough medals end the level before it runs out.</summary>
	SnipeOrQuota,
}
