namespace AuthorTimeHunting.Gamemodes;

/// <summary>
///     What a hunt on a playlist does once its last level is through. Saved runs store it as a number, so a new choice
///     goes at the end.
/// </summary>
public enum PlaylistEnd
{
	EndHunt,

	/// <summary>The lobby goes back to the first level, and the hunt plays the playlist again.</summary>
	StartOver,

	/// <summary>Like <see cref="StartOver" />, but levels already taken are skipped; the hunt ends once all are taken.</summary>
	Missed,

	/// <summary>Random workshop levels come after the playlist.</summary>
	RandomLevels,

	/// <summary>The game's own adventure levels come after the playlist, in random order.</summary>
	AdventureLevels,
}
