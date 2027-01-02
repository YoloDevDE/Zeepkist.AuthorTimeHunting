namespace AuthorTimeHunting.Enums;

/// <summary>
///     Where the player is in the game. Any online lobby counts as <see cref="Lobby" />, whatever scene it shows.
/// </summary>
public enum GameLocation
{
	MainMenu,

	OnlineMenu,

	Editor,

	Offline,

	Lobby,
}
