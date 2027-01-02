namespace AuthorTimeHunting.Gamemodes;

/// <summary>
///     Which finish stops the run clock until the next attempt. Saved runs store it as a number, so a new choice goes at the
///     end.
/// </summary>
public enum FinishPause
{
	/// <summary>Any crossing of the finish line, checkpoints or not.</summary>
	FinishLine,

	/// <summary>Only a finish with every checkpoint passed.</summary>
	AllCheckpoints,

	/// <summary>No finish: only ATH Pause stops the clock.</summary>
	Never,
}
