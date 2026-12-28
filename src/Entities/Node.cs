using System;

namespace AuthorTimeHunting.Entities;

/// <summary>
///     One level as the GraphQL backend returns it. Concrete on purpose: Newtonsoft has to construct it.
/// </summary>
public class Node
{
	public string Name { get; set; }
	public float ValidationTimeAuthor { get; set; }
	public string FileAuthor { get; set; }
	public string FileUid { get; set; }
	public string WorkshopId { get; set; }

	public string AuthorId { get; set; }

	/// <summary>The backend's id of the level behind this workshop item, shared by all its versions.</summary>
	public int LevelId { get; set; }

	public float ValidationTimeGold { get; set; }
	public float ValidationTimeSilver { get; set; }
	public float ValidationTimeBronze { get; set; }

	/// <summary>When the level went up on the workshop.</summary>
	public DateTime? CreatedAt { get; set; }
}
