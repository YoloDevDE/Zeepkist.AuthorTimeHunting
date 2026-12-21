using System;
using System.Collections.Generic;

namespace AuthorTimeHunting.Entities;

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

	public List<RunLevelRecord> Levels { get; set; }

	/// <summary>The highlights the recap turned over. Null for a run saved before they were kept.</summary>
	public List<RunAwardRecord> Awards { get; set; }

	/// <summary>The lines of the recap's RECORDS card. Null for a run saved before they were kept.</summary>
	public List<ReportRowRecord> Records { get; set; }

	/// <summary>What the hunt's target was called, like "Author Time" or "World Record".</summary>
	public string TargetName { get; set; }

	/// <summary>The <c>HuntMedal</c> the hunt went for, by name.</summary>
	public string Goal { get; set; }

	/// <summary>The <c>HuntMedal</c> that made a skip free, by name.</summary>
	public string SkipMedal { get; set; }

	/// <summary>The rules as their word code. Null for runs saved before codes.</summary>
	public string RuleCode { get; set; }
}
