namespace AuthorTimeHunting.History;

/// <summary>
///     One level inside a stored run. Flat and primitive for the same reason as
///     <see cref="RunRecord" />: it has to stay readable long after the code that wrote it.
/// </summary>
public class RunLevelRecord
{
	public string Uid { get; set; }
	public string Name { get; set; }
	public string Author { get; set; }

	public string Status { get; set; }

	/// <summary>Why the level counts as broken, or null. Also null for a run saved before it was kept.</summary>
	public string BrokenReason { get; set; }

	public int Attempts { get; set; }
	public int Crashes { get; set; }
	public int WheelsLost { get; set; }

	public double DurationMs { get; set; }

	public double AuthorTime { get; set; }
	public double GoldTime { get; set; }

	/// <summary>The time the hunt asked for on this level. 0 for a run saved before it was kept.</summary>
	public double TargetTime { get; set; }

	/// <summary>The time that earned the free skip on this level. 0 for a run saved before it was kept.</summary>
	public double SkipTime { get; set; }

	public double PersonalBest { get; set; }

	/// <summary>
	///     The best medal the personal best earned, a <c>HuntMedal</c> by name, or null for none. Also null for a run
	///     saved before it was kept: <c>MedalTally</c> then works it out from the times there are.
	/// </summary>
	public string Medal { get; set; }
}
