using Newtonsoft.Json;

namespace AuthorTimeHunting.Entities;

/// <summary>One attempt on a level: how long it was driven and how far it got.</summary>
public class LevelAttempt
{
	public int Number { get; set; }

	/// <summary>How long it was driven.</summary>
	public double Seconds { get; set; }

	/// <summary>The time it finished in, or -1 without a finish.</summary>
	public float Time { get; set; } = -1f;

	public int Checkpoints { get; set; }

	public bool Crashed { get; set; }

	/// <summary>Whether there is nothing left to drive in it.</summary>
	[JsonIgnore]
	public bool IsOver => Time >= 0f || Crashed;
}
