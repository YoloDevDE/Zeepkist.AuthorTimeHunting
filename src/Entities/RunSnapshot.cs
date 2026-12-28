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

	/// <summary>Something else than ATH added a level to the hunt.</summary>
	public bool Invalid { get; set; }

	/// <summary>The levels the run is done with, in the order they were played.</summary>
	public List<LevelSnapshot> Levels { get; set; } = [];

	/// <summary>The level the run was left on, or null when it was left between two levels.</summary>
	public LevelSnapshot Unfinished { get; set; }

	/// <summary>What the clock showed: the time left, or on a run without a clock the time played.</summary>
	public double ClockMs { get; set; }

	public int TargetMedals { get; set; }
}
