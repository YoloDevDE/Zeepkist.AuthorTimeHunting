namespace AuthorTimeHunting.Duel;

/// <summary>How far a duel is, from the choice of an opponent to its result.</summary>
public enum DuelPhase
{
	Idle,

	/// <summary>The player picks whom to challenge.</summary>
	Choosing,

	/// <summary>The challenge is out, or its levels are still being drawn.</summary>
	Waiting,

	/// <summary>Someone challenged the player, who has not answered yet.</summary>
	Asked,

	/// <summary>The player said yes, and that is on its way.</summary>
	Accepted,

	/// <summary>Both said yes. The host of a lobby of two waits for the other one to leave it.</summary>
	Splitting,

	/// <summary>The player's own hunt is starting.</summary>
	Starting,

	Racing,

	/// <summary>The result is in. The hunt may still be on.</summary>
	Decided,

	/// <summary>The duel is over, and the player goes back to the lobby it began in unless they say no.</summary>
	Returning
}
