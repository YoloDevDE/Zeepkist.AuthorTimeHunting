namespace AuthorTimeHunting.Duel;

/// <summary>Why a player hung up on another one. Steam carries the number, and its own reasons are all over 1999.</summary>
public enum DuelEnd
{
	Finished = 1000,

	Declined = 1001,

	/// <summary>The challenged player is in a hunt, in another duel, or has one to resume.</summary>
	Busy = 1002,

	OtherVersion = 1003,

	GaveUp = 1004,

	/// <summary>The challenge no longer stands.</summary>
	TakenBack = 1005,
}
