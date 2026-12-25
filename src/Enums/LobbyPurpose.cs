namespace AuthorTimeHunting.Enums;

/// <summary>What ATH opens its own lobby for.</summary>
public enum LobbyPurpose
{
	/// <summary>A singleplayer hunt, in a private lobby.</summary>
	Hunt,

	/// <summary>A Community Medal Hunt, in a public lobby unless its rules make it private.</summary>
	Community,

	/// <summary>Setting up the HUD, in a private lobby without a hunt.</summary>
	AdjustUi
}
