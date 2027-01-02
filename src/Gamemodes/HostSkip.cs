namespace AuthorTimeHunting.Gamemodes;

/// <summary>
///     When the host of a multiplayer hunt can skip a level alone. Rule codes store it as a number, so a new choice goes at the
///     end.
/// </summary>
public enum HostSkip
{
	/// <summary>Any time but while the lobby snipes.</summary>
	OutsideSnipe,

	Always,

	/// <summary>Never: the host has one vote like everyone else.</summary>
	ByVote,
}
