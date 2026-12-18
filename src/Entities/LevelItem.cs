using System;
using ZeepkistNetworking;

namespace AuthorTimeHunting.Entities;

public class LevelItem
{
	public string Name { get; set; }
	public ulong WorkshopId { get; set; }
	public string FileUid { get; set; }
	public string FileAuthor { get; set; }
	public float ValidationTimeAuthor { get; set; }
	public float ValidationTimeGold { get; set; }
	public ulong AuthorId { get; set; }

	/// <summary>When the level went up on the workshop. Only the GraphQL backend knows it.</summary>
	public DateTime? CreatedAt { get; set; }

	public OnlineZeeplevel ToOnlineZeepLevel()
	{
		return new OnlineZeeplevel
		{
			UID = FileUid,
			WorkshopID = WorkshopId,
			Name = Name,
			Author = FileAuthor,
			played = false
		};
	}
}
