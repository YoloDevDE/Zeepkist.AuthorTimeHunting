namespace AuthorTimeHunting.Duel;

/// <summary>A control of the hunt a duel's players only have together: one asks for it, the other has to agree.</summary>
public enum DuelAsk
{
	/// <summary>Both hunts take a break.</summary>
	Pause,

	/// <summary>Both start over, on new levels.</summary>
	Restart,

	/// <summary>Both hunts end, and the duel is decided as it stands.</summary>
	End,

	/// <summary>The level of whoever asks is written off, with its time back on their clock.</summary>
	Broken,
}
