namespace AuthorTimeHunting.Enums;

/// <summary>What ATH opens its own lobby for.</summary>
public enum LobbyPurpose
{
	/// <summary>A singleplayer hunt, in a private lobby.</summary>
	Hunt,

	/// <summary>A Community Medal Hunt, in a public lobby unless its rules make it private.</summary>
	Community,

	/// <summary>Setting up the HUD, in a private lobby without a hunt.</summary>
	AdjustUi,

	/// <summary>Waiting for an opponent, in a private lobby without a hunt.</summary>
	DuelMeeting,

	/// <summary>No lobby of its own: back to the one the last duel began in.</summary>
	DuelReturn,

	/// <summary>No lobby of its own: the one the opponent of the duel still hunts in.</summary>
	DuelSpectate,

	/// <summary>No lobby of its own: the one of the multiplayer hunt the player is out of.</summary>
	Reconnect,
}
