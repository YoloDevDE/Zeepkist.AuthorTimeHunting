using System.Collections.Generic;
using AuthorTimeHunting.Gamemodes;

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

	/// <summary>0 in a snapshot written before it was kept: no silver then.</summary>
	public double SilverTime { get; set; }

	/// <summary>0 in a snapshot written before it was kept: no bronze then.</summary>
	public double BronzeTime { get; set; }

	public double TargetTime { get; set; }
	public double SkipTime { get; set; }

	/// <summary>The medal the target time belongs to. The author time in a snapshot written before it was kept.</summary>
	public HuntMedal Goal { get; set; } = HuntMedal.Author;

	/// <summary>What earns the time gain. 0 in a snapshot written before it was kept: the target then.</summary>
	public double BonusTime { get; set; }

	public int Attempts { get; set; }

	/// <summary>Null in a snapshot written before it was kept.</summary>
	public List<LevelAttempt> AttemptLog { get; set; }

	public int LaterFinishes { get; set; }
	public int Crashes { get; set; }
	public int WheelsLost { get; set; }
	public double TopSpeedKmh { get; set; }
	public double ArmsUpSeconds { get; set; }
	public double SpinSeconds { get; set; }
	public double LongestAirSeconds { get; set; }
	public List<string> Surfaces { get; set; } = [];
	public bool FinishedWithoutWheels { get; set; }
	public bool RioluFinish { get; set; }
	public bool HandsFreeFinish { get; set; }
	public bool DejaVuFinish { get; set; }
	public bool FastestFinishByHand { get; set; }

	public bool FirstAttemptFinish { get; set; }
	public int Checkpoints { get; set; } = -1;
	public bool InvalidFinish { get; set; }
	public bool CatMet { get; set; }
	public bool CatHit { get; set; }
	public double AirSeconds { get; set; }
	public double LongestTwoWheelSeconds { get; set; }
	public double DistanceMeters { get; set; }
	public Dictionary<string, double> SurfaceSeconds { get; set; }
	public double[] WheelSeconds { get; set; }

	/// <summary>-1 for none, and in a snapshot written before it was kept.</summary>
	public int ClockAtTargetMs { get; set; } = -1;

	public bool Skipped { get; set; }
	public bool FreeSkipped { get; set; }
	public bool Broken { get; set; }
	public bool AutoBroken { get; set; }

	/// <summary>Null for a level that is not broken, and in a snapshot written before it was kept.</summary>
	public string BrokenReason { get; set; }

	public bool Stopped { get; set; }

	public float PersonalBest { get; set; }

	/// <summary>What the level had taken off the clock when the snapshot was written.</summary>
	public double PlayedMs { get; set; }

	public int TimeBonusMs { get; set; }

	public double PenaltyTime { get; set; }

	/// <summary>-1 for a level not skipped, and in a snapshot written before it was kept.</summary>
	public int PenaltyMs { get; set; } = -1;

	/// <summary>What the lobby did on the level, in a multiplayer hunt.</summary>
	public bool Shared { get; set; }

	public bool TakenByTeam { get; set; }

	public bool TakenByAll { get; set; }

	public int LobbySize { get; set; }

	public int MedalPlace { get; set; }

	/// <summary>Null in a snapshot written before it was kept, or when GTR did not know the level.</summary>
	public LevelBoard Board { get; set; }
}
