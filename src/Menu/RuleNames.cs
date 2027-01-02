using AuthorTimeHunting.Gamemodes;
using UnityEngine;

namespace AuthorTimeHunting.Menu;

/// <summary>What a rule's values are called and what they do, the same wherever a rule is shown or changed.</summary>
public static class RuleNames
{
	public const string FreeSkipsNote = "The skips the hunt starts with that cost no time.";

	public const string ConsolationNote = "The medal under the target that lets you skip for free, as a consolation.";

	public const string TimeLimitNote = "How long the hunt runs until the clock hits zero.";

	public const string OvertimeNote =
		"Enabled: when the clock hits zero mid-attempt, finish under the target to still take it. " +
		"Disabled: the hunt is over the moment the clock hits zero.";

	public const string PenaltyNote = "What a skip costs off the clock.";

	public static string AccessNote(LobbyKind kind)
	{
		return kind switch
		{
			LobbyKind.Private => "Private: a lobby the hunt opens stays off the room list, players join by its room ID. " +
			                     "Once the hunt starts, the teams are fixed: whoever comes later can drive along, but " +
			                     "their times do not count.",
			_ => "Public: a lobby the hunt opens shows on the room list. Players come and go as they like, and who joins " +
			     "later gets a team too.",
		};
	}

	public static string AdvanceName(LevelAdvance advance)
	{
		return advance switch
		{
			LevelAdvance.SnipeWindow => "Snipe",
			LevelAdvance.FixedTimer => "Timer",
			LevelAdvance.Quota => "Quota",
			LevelAdvance.SnipeOrQuota => "Snipe or Quota",
			_ => "Manual",
		};
	}

	/// <summary>When the lobby moves on to the next level. Manual leaves it to the skips.</summary>
	public static string AdvanceNote(LevelAdvance advance)
	{
		return advance switch
		{
			LevelAdvance.SnipeWindow => "Snipe: the first medal on a level starts a countdown. When it runs out, the " +
			                            "lobby moves on.",
			LevelAdvance.FixedTimer =>
				"Timer: every level runs as long, medal or not. Then the lobby moves on. Leaving a level " +
				"nobody took costs what a skip costs.",
			LevelAdvance.Quota => "Quota: the lobby moves on once enough of it has the medal.",
			LevelAdvance.SnipeOrQuota =>
				"Snipe or Quota: the first medal on a level starts a countdown. The lobby moves on when " +
				"it runs out, or sooner once enough of the lobby has the medal.",
			_ => "Manual: the lobby only moves on by a skip - the host's, or a vote.",
		};
	}

	public static string ExtraName(PenaltyExtra extra)
	{
		return extra switch
		{
			PenaltyExtra.MedalTime => "Medal time",
			PenaltyExtra.TimeLeft => "% of time left",
			PenaltyExtra.TimePassed => "% of time passed",
			_ => "None",
		};
	}

	public static string FinishPauseName(FinishPause pause)
	{
		return pause switch
		{
			FinishPause.AllCheckpoints => "Finish + All CPs",
			FinishPause.Never => "Never",
			_ => "Finish (Any%)",
		};
	}

	/// <summary>"Not in a Snipe", or "Always" where there is no snipe to wait for.</summary>
	public static string HostSkipName(RunSettings settings, HostSkip skip)
	{
		return skip switch
		{
			HostSkip.ByVote => "Never",
			HostSkip.OutsideSnipe when settings.HasSnipe => "Not in a Snipe",
			_ => "Always",
		};
	}

	public static string MedalChoiceName(HuntMedal medal)
	{
		return medal switch
		{
			HuntMedal.WorldRecord => "WR",
			HuntMedal.Author => "AT",
			HuntMedal.AnyTime => "Any",
			_ => RunSettings.NameOf(medal),
		};
	}

	public static Texture2D MedalPicture(HuntMedal medal)
	{
		return Plugin.Instance.Services.Medals.Of(medal);
	}

	/// <summary>"45 min", "1 h 30 min", "24 h".</summary>
	public static string MinutesName(int minutes)
	{
		if (minutes < 60)
		{
			return $"{minutes} min";
		}

		return minutes % 60 == 0 ? $"{minutes / 60} h" : $"{minutes / 60} h {minutes % 60} min";
	}

	public static string PlaylistEndName(PlaylistEnd end)
	{
		return end switch
		{
			PlaylistEnd.StartOver => "Repeat playlist",
			PlaylistEnd.Missed => "Missed ones again",
			PlaylistEnd.RandomLevels => "Random levels",
			PlaylistEnd.AdventureLevels => "Adventure levels",
			_ => "Hunt ends",
		};
	}

	public static string PointTableName(PointTable table)
	{
		return table switch
		{
			PointTable.ByCount => "By Count",
			_ => "Fixed",
		};
	}

	public static string PointTableNote(PointTable table)
	{
		return table switch
		{
			PointTable.ByCount => "The fastest medal scores as many points as the level has medals, each place after " +
			                      "one less: a win in a full lobby is worth more.",
			_ => "10, 8, 6, 5, 4, 3, 2 for the fastest seven medals, then 1 each: a win is always worth the same.",
		};
	}

	public static string PoolName(LevelPool pool)
	{
		return pool switch
		{
			LevelPool.NoRecords => "No records",
			LevelPool.Unbeaten => "Unbeaten Medal",
			LevelPool.Beaten => "Beaten Medal",
			_ => "Any",
		};
	}

	public static string RecordsName(int records)
	{
		return records == 0 ? "Any" : records.ToString();
	}

	/// <summary>Whole minutes as minutes, anything else as seconds: "5 min", "90 s".</summary>
	public static string SecondsName(int seconds)
	{
		if (seconds < 60 || seconds % 60 != 0)
		{
			return $"{seconds} s";
		}

		return MinutesName(seconds / 60);
	}

	public static string TeamSizeName(int size)
	{
		return size switch
		{
			0 => "Any size",
			1 => "Solo",
			_ => $"{size} players",
		};
	}

	public static string TeamsName(int teams)
	{
		return teams switch
		{
			0 => "Any number",
			1 => "1 Team",
			_ => $"{teams} Teams",
		};
	}

	public static string WithoutRecordName(WithoutRecord choice)
	{
		return choice switch
		{
			WithoutRecord.SkipLevel => "Skip Level",
			WithoutRecord.AnyTime => "Set Any Time",
			_ => "Next Medal",
		};
	}
}
