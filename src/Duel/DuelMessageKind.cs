namespace AuthorTimeHunting.Duel;

/// <summary>What one player of a duel tells another.</summary>
public enum DuelMessageKind
{
	Challenge,

	Accept,

	Score,

	/// <summary>Asks the opponent for something both have to agree on.</summary>
	Ask,

	/// <summary>Agrees or not, or takes the own question back.</summary>
	Answer,

	/// <summary>The break both agreed on is over.</summary>
	Resume,

	/// <summary>A card thrown at the opponent.</summary>
	Card,

	/// <summary>The player's whole hunt once it is over, for the recap of both.</summary>
	Report,

	/// <summary>The host of a lobby invites everyone in it to a duel.</summary>
	Invite,

	/// <summary>How far an invited player is.</summary>
	InviteAnswer,

	/// <summary>The invitation no longer stands: the duel is on with someone else, or called off.</summary>
	InviteOver,

	/// <summary>A line the player typed in the chat of their own lobby.</summary>
	Chat,
}
