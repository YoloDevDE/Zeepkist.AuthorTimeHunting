using System;
using System.Collections.Generic;
using AuthorTimeHunting.Gamemodes;

namespace AuthorTimeHunting.Entities;

/// <summary>A run that is still going, as it is written to disk so a quit or a lost connection does not end it.</summary>
public class RunSnapshot
{
	public DateTime SavedAt { get; set; }

	public string PlayerName { get; set; }

	public string GamemodeId { get; set; }

	public RunSettings Settings { get; set; }

	public int FreeSkips { get; set; }

	/// <summary>How many more levels could be lost, in a hunt with lives.</summary>
	public int LivesLeft { get; set; }

	/// <summary>The lives cards gave the hunt, how many of the next cards are doubled, and the cards still in play.</summary>
	public int ExtraLives { get; set; }

	public int DoublesLeft { get; set; }

	public List<CardSnapshot> Cards { get; set; } = [];

	/// <summary>The levels since the last deal, true for one taken.</summary>
	public List<bool> CollectedLevels { get; set; } = [];

	/// <summary>Every card picked so far, for the recap.</summary>
	public List<PickedCard> PickedCards { get; set; } = [];

	/// <summary>Something else than ATH added a level to the hunt.</summary>
	public bool Invalid { get; set; }

	/// <summary>How far Devmode moved the clock.</summary>
	public int ClockShiftMs { get; set; }

	/// <summary>Devmode touched the hunt, so it stays out of the history.</summary>
	public bool Cheated { get; set; }

	/// <summary>The levels the run is done with, in the order they were played.</summary>
	public List<LevelSnapshot> Levels { get; set; } = [];

	/// <summary>The level the run was left on, or null when it was left between two levels.</summary>
	public LevelSnapshot Unfinished { get; set; }

	/// <summary>What the clock showed: the time left, or on a run without a clock the time played.</summary>
	public double ClockMs { get; set; }

	/// <summary>The hunt was on its last chance, even if a time gain has put time back on the clock since.</summary>
	public bool Overtime { get; set; }

	public int TargetMedals { get; set; }
}
