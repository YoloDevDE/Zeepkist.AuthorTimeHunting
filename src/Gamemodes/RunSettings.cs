using System.Collections.Generic;
using AuthorTimeHunting.Entities;
using ZeepkistNetworking;

namespace AuthorTimeHunting.Gamemodes;

/// <summary>
///     The rules of one run, fixed the moment it starts. Each gamemode hands over its own set.
/// </summary>
public class RunSettings
{
	public int DurationMs { get; set; }

	public int PenaltyTimeMs { get; set; }

	/// <summary>What a taken target puts back on the clock. The clock never holds more than it started with.</summary>
	public int TargetBonusMs { get; set; }

	public bool RandomPlaylist { get; set; } = true;

	/// <summary>The levels a run without a random playlist drives, in order.</summary>
	public List<OnlineZeeplevel> Playlist { get; set; } = [];

	public int FreeSkips { get; set; } = 1;

	public bool RejectDuplicateLevels { get; set; } = true;

	public HuntMedal Goal { get; set; } = HuntMedal.Author;

	public LevelPool Pool { get; set; } = LevelPool.Any;

	/// <summary>Whether the attempt the clock runs out on may still be finished, or the hunt ends on the spot.</summary>
	public bool Overtime { get; set; } = true;

	/// <summary>Whether the run has a clock at all. Without one it only ends when the playlist does, or by hand.</summary>
	public bool Timed => DurationMs > 0;

	/// <summary>The medal one below the goal. Taking it lets the level be skipped for free, like gold does.</summary>
	public HuntMedal SkipMedal => Goal switch
	{
		HuntMedal.WorldRecord => HuntMedal.Apex,
		HuntMedal.Apex => HuntMedal.Expert,
		HuntMedal.Expert => HuntMedal.Author,
		_ => HuntMedal.Gold
	};

	public string GoalName => NameOf(Goal);

	public string GoalLabel => LabelOf(Goal);

	public string SkipName => NameOf(SkipMedal);

	public string SkipLabel => LabelOf(SkipMedal);

	/// <summary>A medal in a word or two, for headings and rows: "Author Time", "World Record".</summary>
	public static string NameOf(HuntMedal medal)
	{
		return medal switch
		{
			HuntMedal.WorldRecord => "World Record",
			HuntMedal.Apex => "Apex",
			HuntMedal.Expert => "Expert",
			HuntMedal.Author => "Author Time",
			HuntMedal.Silver => "Silver",
			HuntMedal.Bronze => "Bronze",
			_ => "Gold"
		};
	}

	/// <summary>A medal as the race timer labels it, next to a time: "AT", "WR".</summary>
	public static string LabelOf(HuntMedal medal)
	{
		return medal switch
		{
			HuntMedal.WorldRecord => "WR",
			HuntMedal.Apex => "APEX",
			HuntMedal.Expert => "EXP",
			HuntMedal.Author => "AT",
			HuntMedal.Silver => "S",
			HuntMedal.Bronze => "B",
			_ => "G"
		};
	}

	/// <summary>
	///     What a medal takes on this level. Only the level pool knows the world record and the medals past the author;
	///     a medal it does not know is 0.
	/// </summary>
	public static double TimeOf(HuntMedal medal, LevelScriptableObject level, LevelItem drawn)
	{
		return medal switch
		{
			HuntMedal.WorldRecord => drawn?.WorldRecordTime ?? 0f,
			HuntMedal.Apex => drawn?.ApexTime ?? 0f,
			HuntMedal.Expert => drawn?.ExpertTime ?? 0f,
			HuntMedal.Author => level.TimeAuthor,
			HuntMedal.Silver => level.TimeSilver,
			HuntMedal.Bronze => level.TimeBronze,
			_ => level.TimeGold
		};
	}
}
