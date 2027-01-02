namespace AuthorTimeHunting.Duel;

/// <summary>What a player of a duel is doing right now.</summary>
public enum DuelActivity
{
	/// <summary>Their next level is loading, or their hunt has not begun.</summary>
	Loading,

	Driving,

	/// <summary>Through the finish, before the next attempt.</summary>
	Finished,

	/// <summary>In a menu of the game, with their clock running on.</summary>
	InMenu,

	/// <summary>On an ATH Pause, which stops their clock.</summary>
	Paused,

	/// <summary>Their hunt is over.</summary>
	Done,
}
