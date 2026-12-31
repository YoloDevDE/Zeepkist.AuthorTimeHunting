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
	Report
}
