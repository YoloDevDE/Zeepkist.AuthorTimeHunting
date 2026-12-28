using System;
using System.Collections.Generic;
using System.Linq;
using AuthorTimeHunting.Entities;
using AuthorTimeHunting.Util;
using ZeepkistNetworking;

namespace AuthorTimeHunting.Gamemodes;

/// <summary>
///     The rules of one run, fixed the moment it starts. Each gamemode hands over its own set.
/// </summary>
public class RunSettings
{
	/// <summary>Every medal a hunt can be after, fastest first. A free skip medal is one further down.</summary>
	public static readonly HuntMedal[] Ladder =
	[
		HuntMedal.WorldRecord, HuntMedal.Apex, HuntMedal.Expert, HuntMedal.Author, HuntMedal.Gold, HuntMedal.Silver,
		HuntMedal.Bronze, HuntMedal.AnyTime
	];

	/// <summary>
	///     The medals a level can be unbeaten on, in the order of a rule code's number: only add at the end. GTR works
	///     apex and expert out from the world record, so that is never slower than them.
	/// </summary>
	public static readonly HuntMedal[] UnbeatenMedals =
		[HuntMedal.Author, HuntMedal.Gold, HuntMedal.Silver, HuntMedal.Bronze];

	/// <summary>The medals a level can be beaten on, in the order of a rule code's number: only add at the end.</summary>
	public static readonly HuntMedal[] BeatenMedals =
	[
		HuntMedal.WorldRecord, HuntMedal.Apex, HuntMedal.Expert, HuntMedal.Author, HuntMedal.Gold, HuntMedal.Silver,
		HuntMedal.Bronze
	];

	/// <summary>The medals every level has a time for, in the order of a rule code's number: only add at the end.</summary>
	public static readonly HuntMedal[] PenaltyMedals =
		[HuntMedal.Author, HuntMedal.Gold, HuntMedal.Silver, HuntMedal.Bronze];

	private static readonly Random _random = new();

	public int DurationMs { get; set; }

	/// <summary>The fixed part of what a skip costs. <see cref="PenaltyAt" /> is all of it.</summary>
	public int PenaltyTimeMs { get; set; }

	public PenaltyExtra PenaltyExtra { get; set; } = PenaltyExtra.None;

	/// <summary>Whose time a skip costs with <see cref="PenaltyExtra.MedalTime" />.</summary>
	public HuntMedal PenaltyMedal { get; set; } = HuntMedal.Author;

	/// <summary>How much of the time a skip costs when the extra is a share of it.</summary>
	public int PenaltyPercent { get; set; } = 10;

	/// <summary>What taking <see cref="BonusMedal" /> on a level puts back on the clock, once a level.</summary>
	public int TargetBonusMs { get; set; }

	/// <summary>The medal that earns the time gain. One above the target pays only on the run that takes the target.</summary>
	public HuntMedal BonusMedal { get; set; } = HuntMedal.Author;

	/// <summary>The most the clock can hold after a time gain. 0 is no cap.</summary>
	public int ClockCapMs { get; set; }

	public bool RandomPlaylist { get; set; } = true;

	/// <summary>The levels a run without a random playlist drives, in order.</summary>
	public List<OnlineZeeplevel> Playlist { get; set; } = [];

	/// <summary>The saved playlist's name, for the rules. Null with a random playlist.</summary>
	public string PlaylistName { get; set; }

	/// <summary>Whether each run plays the playlist in a new random order instead of its own.</summary>
	public bool ShufflePlaylist { get; set; }

	public int FreeSkips { get; set; } = 1;

	public bool RejectDuplicateLevels { get; set; } = true;

	public HuntMedal Goal { get; set; } = HuntMedal.Author;

	/// <summary>How far down the <see cref="Ladder" /> from the goal the free skip medal sits. 0 is no free skip medal.</summary>
	public int SkipStep { get; set; } = 1;

	/// <summary>Whether a time equal to the medal takes it, or only a faster one.</summary>
	public bool TiesCount { get; set; } = true;

	/// <summary>How many targets end the hunt. 0 leaves it to the clock and the levels.</summary>
	public int EndTargets { get; set; }

	/// <summary>How many levels end the hunt. 0 leaves it to the clock and the targets.</summary>
	public int EndLevels { get; set; }

	/// <summary>Whether a level reported as broken counts for <see cref="EndLevels" />. An autobroken one never does.</summary>
	public bool EndCountsBroken { get; set; }

	public PlaylistEnd PlaylistEnd { get; set; } = PlaylistEnd.EndHunt;

	public LevelPool Pool { get; set; } = LevelPool.Any;

	/// <summary>The medal nobody has beaten yet on the levels of <see cref="LevelPool.Unbeaten" />.</summary>
	public HuntMedal UnbeatenMedal { get; set; } = HuntMedal.Author;

	/// <summary>The medal somebody already has on the levels of <see cref="LevelPool.Beaten" />.</summary>
	public HuntMedal BeatenMedal { get; set; } = HuntMedal.Apex;

	/// <summary>The medal <see cref="Pool" /> looks at.</summary>
	public HuntMedal PoolMedal => Pool == LevelPool.Beaten ? BeatenMedal : UnbeatenMedal;

	/// <summary>Whether the attempt the clock runs out on may still be finished, or the hunt ends on the spot.</summary>
	public bool Overtime { get; set; } = true;

	/// <summary>How often a hunt on random levels may draw its first level anew. 0 is no reroll.</summary>
	public int Rerolls { get; set; } = 3;

	/// <summary>Which finish stops the clock until the next attempt.</summary>
	public FinishPause FinishPause { get; set; } = FinishPause.FinishLine;

	/// <summary>The setup's <see cref="AttemptLimit" />, which a switch to multiplayer leaves alone.</summary>
	public int AttemptsPerLevel { get; set; }

	/// <summary>Whether ATH Pause may stop the clock. Off for a hunt without any break.</summary>
	public bool PauseAllowed { get; set; } = true;

	/// <summary>A Community Medal Hunt for the whole lobby, not a hunt of the player's own.</summary>
	public bool Multiplayer { get; set; }

	/// <summary>Multiplayer only: whether the lobby hunts as one team or every player for themselves.</summary>
	public MultiplayerMode Mode { get; set; } = MultiplayerMode.LobbyHunt;

	/// <summary>Free4All only: what each place among a level's medals scores.</summary>
	public PointTable Points { get; set; } = PointTable.Fixed;

	/// <summary>Multiplayer only: whether a lobby the hunt opens shows on the room list.</summary>
	public LobbyKind Lobby { get; set; } = LobbyKind.Public;

	/// <summary>Multiplayer only: when the lobby moves on to the next level.</summary>
	public LevelAdvance Advance { get; set; } = LevelAdvance.SnipeWindow;

	public int SnipeSeconds { get; set; } = 30;

	/// <summary>Multiplayer only: how long a level runs on a fixed timer, and at most on a quota, where 0 is no limit.</summary>
	public int LevelMinutes { get; set; } = 5;

	public int QuotaPercent { get; set; } = 50;

	/// <summary>Multiplayer only: how many players with the medal make the quota. 0 counts <see cref="QuotaPercent" /> instead.</summary>
	public int QuotaPlayers { get; set; }

	/// <summary>Whether the run has a clock at all. Without one it only ends when the playlist does, or by hand.</summary>
	public bool Timed => DurationMs > 0;

	/// <summary>How many attempts a level gives before it is lost and skipped. 0 is no limit, as always in multiplayer.</summary>
	public int AttemptLimit => Multiplayer ? 0 : AttemptsPerLevel;

	/// <summary>Whether a skip can take time off the clock. Without a clock or a penalty every skip is free.</summary>
	public bool SkipsCost => Timed && (PenaltyTimeMs > 0 || PenaltyExtra != PenaltyExtra.None);

	/// <summary>A multiplayer hunt where every player plays for themselves.</summary>
	public bool IsFree4All => Multiplayer && Mode == MultiplayerMode.Free4All;

	/// <summary>
	///     The medal <see cref="SkipStep" /> below the goal. Taking it lets the level be skipped for free, like gold
	///     does. With no free skip medal, or nothing below the goal, it is the goal itself.
	/// </summary>
	public HuntMedal SkipMedal => Ladder[Math.Min(LadderIndex(Goal) + SkipStep, Ladder.Length - 1)];

	/// <summary>Whether a medal under the goal lets a level be skipped for free.</summary>
	public bool HasSkipMedal => SkipMedal != Goal;

	public string GoalName => NameOf(Goal);

	public string GoalLabel => LabelOf(Goal);

	public string SkipName => NameOf(SkipMedal);

	public string SkipLabel => LabelOf(SkipMedal);

	public RunSettings Copy()
	{
		RunSettings copy = (RunSettings)MemberwiseClone();
		copy.Playlist = [.. Playlist];

		return copy;
	}

	/// <summary>A copy for a run about to start: a shuffled playlist gets its order for this run here.</summary>
	public RunSettings ForNewRun()
	{
		RunSettings copy = Copy();

		if (!ShufflePlaylist)
		{
			return copy;
		}

		copy.Playlist = Playlist.OrderBy(_ => _random.Next()).ToList();

		return copy;
	}

	/// <summary>
	///     What a skip costs, in whole seconds as milliseconds, on a level whose <see cref="PenaltyMedal" /> takes
	///     <paramref name="medalSeconds" /> and with <paramref name="leftMs" /> on the clock.
	/// </summary>
	public int PenaltyAt(double medalSeconds, double leftMs)
	{
		if (!SkipsCost)
		{
			return 0;
		}

		double extraMs = PenaltyExtra switch
		{
			PenaltyExtra.MedalTime => medalSeconds * 1000d,
			PenaltyExtra.TimeLeft => Math.Max(0d, leftMs) * PenaltyPercent / 100d,
			PenaltyExtra.HuntTime => DurationMs * PenaltyPercent / 100d,
			_ => 0d
		};

		return PenaltyTimeMs + (int)Math.Round(extraMs / 1000d) * 1000;
	}

	/// <summary>The time <see cref="PenaltyMedal" /> takes on the level, or its author time when it has none.</summary>
	public double PenaltyMedalTime(LevelScriptableObject level)
	{
		double time = TimeOf(PenaltyMedal, level, null);

		return time > 0d ? time : level.TimeAuthor;
	}

	/// <summary>Whether a run on these settings plays by the same rules as one on <paramref name="other" />.</summary>
	public bool SameRules(RunSettings other)
	{
		return RuleCode.Of(this) == RuleCode.Of(other);
	}

	public static int LadderIndex(HuntMedal medal)
	{
		return Array.IndexOf(Ladder, medal);
	}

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
			HuntMedal.AnyTime => "Any Time",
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
			HuntMedal.AnyTime => "ANY",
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
			HuntMedal.AnyTime => TimeFormatter.NoLimit,
			_ => level.TimeGold
		};
	}
}
