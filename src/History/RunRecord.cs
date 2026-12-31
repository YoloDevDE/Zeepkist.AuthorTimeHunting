using System;
using System.Collections.Generic;
using AuthorTimeHunting.Entities;

namespace AuthorTimeHunting.History;

/// <summary>
///     One finished run, as it is written to disk. Flat and primitive on purpose, so an old
///     record stays readable whatever the rest of the mod becomes.
/// </summary>
public class RunRecord
{
	public DateTime EndedAt { get; set; }

	public string PlayerName { get; set; }

	public string Gamemode { get; set; }

	public int LevelsPlayed { get; set; }
	public int AuthorMedals { get; set; }
	public int GoldMedals { get; set; }
	public int Penalties { get; set; }
	public int TotalAttempts { get; set; }

	public double DurationMs { get; set; }

	public double DrivenMs { get; set; }

	public bool RanOutOfTime { get; set; }

	/// <summary>The run was left without an end and later stopped instead of resumed.</summary>
	public bool Aborted { get; set; }

	/// <summary>Something else than ATH added a level to the hunt: no trophies, and no best to beat.</summary>
	public bool Invalid { get; set; }

	public List<RunLevelRecord> Levels { get; set; }

	/// <summary>The highlights the recap turned over. Null for a run saved before they were kept.</summary>
	public List<RunAwardRecord> Awards { get; set; }

	/// <summary>What the hunt's target was called, like "Author Time" or "World Record".</summary>
	public string TargetName { get; set; }

	/// <summary>The <c>HuntMedal</c> the hunt went for, by name.</summary>
	public string Goal { get; set; }

	/// <summary>The <c>HuntMedal</c> that made a skip free, by name.</summary>
	public string SkipMedal { get; set; }

	/// <summary>The rules as their word code. Null for runs saved before codes.</summary>
	public string RuleCode { get; set; }

	/// <summary>The cards picked in the hunt, in order. Null for runs saved before they were kept.</summary>
	public List<PickedCard> Cards { get; set; }
}
