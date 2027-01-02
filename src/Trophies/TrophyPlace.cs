namespace AuthorTimeHunting.Trophies;

/// <summary>In which hunts a trophy can be earned.</summary>
public enum TrophyPlace
{
	Everywhere,
	Multiplayer,

	/// <summary>For what the lobby decides in a multiplayer hunt: when a level is skipped, and who gets to finish it.</summary>
	Singleplayer,
}
