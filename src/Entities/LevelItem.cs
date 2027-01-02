using System;
using AuthorTimeHunting.Gamemodes;
using AuthorTimeHunting.Util;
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

	/// <summary>Silver and bronze are 0 for a level from a local playlist.</summary>
	public float ValidationTimeSilver { get; set; }

	public float ValidationTimeBronze { get; set; }
	public ulong AuthorId { get; set; }

	/// <summary>The backend's id of the level, 0 for a level from a local playlist.</summary>
	public int LevelId { get; set; }

	/// <summary>When the level went up on the workshop. Only the GraphQL backend knows it.</summary>
	public DateTime? CreatedAt { get; set; }

	/// <summary>Whether GTR was asked for the level's records, so a 0 means there is none.</summary>
	public bool RecordsKnown { get; set; }

	/// <summary>The fastest time anyone has driven here, 0 when it was not looked up or there is none.</summary>
	public float WorldRecordTime { get; set; }

	/// <summary>The backend's apex medal, 0 when it was not looked up or there is none.</summary>
	public float ApexTime { get; set; }

	/// <summary>The backend's expert medal, 0 when it was not looked up or there is none.</summary>
	public float ExpertTime { get; set; }

	/// <summary>What <paramref name="medal" /> takes on this level, 0 when nobody knows.</summary>
	public float TimeOf(HuntMedal medal)
	{
		return medal switch
		{
			HuntMedal.WorldRecord => WorldRecordTime,
			HuntMedal.Apex => ApexTime,
			HuntMedal.Expert => ExpertTime,
			HuntMedal.Author => ValidationTimeAuthor,
			HuntMedal.Silver => ValidationTimeSilver,
			HuntMedal.Bronze => ValidationTimeBronze,
			HuntMedal.AnyTime => (float)TimeFormatter.NoLimit,
			_ => ValidationTimeGold,
		};
	}

	public OnlineZeeplevel ToOnlineZeepLevel()
	{
		return new OnlineZeeplevel
		{
			UID = FileUid,
			WorkshopID = WorkshopId,
			Name = Name,
			Author = FileAuthor,
			played = false,
		};
	}
}
