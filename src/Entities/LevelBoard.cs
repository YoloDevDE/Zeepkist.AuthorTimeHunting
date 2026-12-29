using System.Collections.Generic;

namespace AuthorTimeHunting.Entities;

/// <summary>
///     What GTR knew of a level when the hunt arrived on it, before any of the player's own runs went up: the world
///     record and who held it, the apex and expert medals, and the times of The Big 3. Kept in the snapshot, so a resume still knows
///     it.
/// </summary>
public class LevelBoard
{
	/// <summary>0 when nobody has a record on the level.</summary>
	public float WorldRecordTime { get; set; }

	public string WorldRecordHolder { get; set; }

	public string WorldRecordHolderId { get; set; }

	/// <summary>The Steam id of the level's author.</summary>
	public string AuthorId { get; set; }

	/// <summary>The player made the level.</summary>
	public bool MadeByYou { get; set; }

	/// <summary>The player had no record on the level yet, and did not make it.</summary>
	public bool NewToYou { get; set; }

	/// <summary>The record is the player's own: beating it takes nothing from anybody.</summary>
	public bool HeldByYou { get; set; }

	/// <summary>0 when GTR has not calculated it.</summary>
	public float ApexTime { get; set; }

	/// <summary>0 when GTR has not calculated it.</summary>
	public float ExpertTime { get; set; }

	/// <summary>
	///     The Big 3's times on the level by Steam id, the player's own left out. Empty unless all three had one.
	/// </summary>
	public Dictionary<string, float> BigThree { get; set; } = new();

	/// <summary>Somebody's best time on the level was driven with next to no steering.</summary>
	public bool DrivesItself { get; set; }

	public bool Uncharted => WorldRecordTime <= 0f;
}
