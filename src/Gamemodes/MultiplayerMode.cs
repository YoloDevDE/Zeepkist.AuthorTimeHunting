namespace AuthorTimeHunting.Gamemodes;

/// <summary>How a multiplayer hunt scores the lobby: as one team, or every player for themselves.</summary>
public enum MultiplayerMode
{
	/// <summary>The whole lobby is one team: one medal takes the level for everyone, and nobody wins alone.</summary>
	LobbyHunt,

	/// <summary>Every player for themselves: the medals of a level score by their times, and the most points win.</summary>
	Free4All
}
