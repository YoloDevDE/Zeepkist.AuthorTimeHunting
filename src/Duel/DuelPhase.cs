namespace AuthorTimeHunting.Duel;

/// <summary>How far a duel is, from the choice of an opponent to its result.</summary>
public enum DuelPhase
{
	Idle,

	/// <summary>The player hosts a duel lobby and waits for someone to pick as the opponent.</summary>
	Hosting,

	/// <summary>The host picked an opponent and the challenge is out, or its levels are still being drawn.</summary>
	Waiting,

	/// <summary>The lobby's host invites to a duel, and the player reads it or is ready.</summary>
	Invited,

	/// <summary>The host picked the player, and the answer is on its way.</summary>
	Accepted,

	/// <summary>Both said yes. The host of a lobby of two waits for the other one to leave it.</summary>
	Splitting,

	/// <summary>The player's own hunt is starting.</summary>
	Starting,

	Racing,

	/// <summary>The result is in. The hunt may still be on.</summary>
	Decided,

	/// <summary>The duel is over, and the player goes back to the lobby it began in unless they say no.</summary>
	Returning,
}
