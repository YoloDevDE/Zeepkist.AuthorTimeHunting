namespace AuthorTimeHunting.Gamemodes;

/// <summary>What a skip costs on top of the fixed penalty.</summary>
public enum PenaltyExtra
{
	None,

	/// <summary>A medal's time on the level that is skipped.</summary>
	MedalTime,

	/// <summary>A share of what the clock has left.</summary>
	TimeLeft,

	/// <summary>A share of the time the hunt has run so far, time gained or not.</summary>
	TimePassed,
}
