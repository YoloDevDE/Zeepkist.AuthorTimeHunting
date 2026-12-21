namespace AuthorTimeHunting.Entities;

/// <summary>One level of a run that is still going, with everything a resume needs to carry it on.</summary>
public class LevelSnapshot
{
	public string Uid { get; set; }
	public ulong WorkshopId { get; set; }
	public string Name { get; set; }
	public string Author { get; set; }

	public double AuthorTime { get; set; }
	public double GoldTime { get; set; }
	public double TargetTime { get; set; }
	public double SkipTime { get; set; }

	/// <summary>What earns the time gain. 0 in a snapshot written before it was kept: the target then.</summary>
	public double BonusTime { get; set; }

	public int Attempts { get; set; }
	public int Crashes { get; set; }
	public int WheelsLost { get; set; }

	public bool Skipped { get; set; }
	public bool FreeSkipped { get; set; }
	public bool Broken { get; set; }
	public bool Stopped { get; set; }

	public float PersonalBest { get; set; }

	/// <summary>What the level had taken off the clock when the snapshot was written.</summary>
	public double PlayedMs { get; set; }

	public int TimeBonusMs { get; set; }
}
