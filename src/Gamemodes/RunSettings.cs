using System;
using System.Collections.Generic;
using System.Linq;
using AuthorTimeHunting.Entities;
using AuthorTimeHunting.Enums;
using AuthorTimeHunting.Util;
using ZeepkistNetworking;

namespace AuthorTimeHunting.Gamemodes;

/// <summary>
///     The rules of one run, fixed the moment it starts. Each gamemode hands over its own set.
/// </summary>
public class RunSettings
{
	private const string _randomTarget = "Random Medal";

	private const string _randomTargetLabel = "Targets";

	/// <summary>Every medal a hunt can be after, fastest first. A free skip medal is one further down.</summary>
	public static readonly HuntMedal[] Ladder =
	[
		HuntMedal.WorldRecord, HuntMedal.Apex, HuntMedal.Expert, HuntMedal.Author, HuntMedal.Gold, HuntMedal.Silver,
		HuntMedal.Bronze, HuntMedal.AnyTime,
	];

	/// <summary>
	///     The medals a level can be unbeaten on, in the order of a rule code's number: only add at the end. GTR works
	///     apex and expert out from the world record, so that is never slower than them.
	/// </summary>
	public static readonly HuntMedal[] UnbeatenMedals = [HuntMedal.Author, HuntMedal.Gold, HuntMedal.Silver, HuntMedal.Bronze];

	/// <summary>
	///     The medals a level can be beaten on, in the order of a rule code's number: only add at the end. Not the world
	///     record, which every level with a record has.
	/// </summary>
	public static readonly HuntMedal[] BeatenMedals =
	[
		HuntMedal.Apex, HuntMedal.Expert, HuntMedal.Author, HuntMedal.Gold, HuntMedal.Silver, HuntMedal.Bronze,
	];

	/// <summary>The medals every level has a time for, in the order of a rule code's number: only add at the end.</summary>
	public static readonly HuntMedal[] PenaltyMedals = [HuntMedal.Author, HuntMedal.Gold, HuntMedal.Silver, HuntMedal.Bronze];

	/// <summary>What the first places among a level's medals score on the fixed point table. Every place after scores 1.</summary>
	private static readonly int[] _fixedPoints = [10, 8, 6, 5, 4, 3, 2];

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

	/// <summary>What a level nobody has the goal on is played for, when the goal is a <see cref="IsRecordMedal" />.</summary>
	public WithoutRecord WithoutRecord { get; set; } = WithoutRecord.NextMedal;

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

	/// <summary>Whether a pool of random levels has the game's own adventure levels in it too.</summary>
	public bool AdventureLevels { get; set; }

	/// <summary>The fewest records a random level may have on GTR, where one player can have several. 0 is any number.</summary>
	public int LeastRecords { get; set; }

	/// <summary>The most records a random level may have on GTR. 0 is any number.</summary>
	public int MostRecords { get; set; }

	/// <summary>The setup's <see cref="LeavesOutDriven" />, which a switch to multiplayer leaves alone.</summary>
	public bool NewLevelsOnly { get; set; }

	/// <summary>The shortest and the longest author time of a random level, in seconds. 0 is no bound. Only cards set them.</summary>
	public int LeastAuthorSeconds { get; set; }

	public int MostAuthorSeconds { get; set; }

	/// <summary>Whether the attempt the clock runs out on may still be finished, or the hunt ends on the spot.</summary>
	public bool Overtime { get; set; } = true;

	/// <summary>How often a hunt on random levels may draw its first level anew. 0 is no reroll.</summary>
	public int Rerolls { get; set; } = 3;

	/// <summary>Which finish stops the clock until the next attempt.</summary>
	public FinishPause FinishPause { get; set; } = FinishPause.FinishLine;

	/// <summary>
	///     The <see cref="FinishPause" /> the hunt plays by. Never in a duel: whoever rests at the finish would keep the
	///     opponent waiting.
	/// </summary>
	public FinishPause ClockStop => Duel ? FinishPause.Never : FinishPause;

	/// <summary>The setup's <see cref="AttemptLimit" />, which a switch to multiplayer leaves alone.</summary>
	public int AttemptsPerLevel { get; set; }

	/// <summary>The setup's <see cref="LevelLimitMinutes" />, which a switch to multiplayer leaves alone.</summary>
	public int MinutesPerLevel { get; set; }

	/// <summary>The setup's <see cref="LifeCount" />, which a switch to multiplayer leaves alone.</summary>
	public int Lives { get; set; }

	/// <summary>The setup's <see cref="HuntsRandomTargets" />, which a switch to multiplayer leaves alone.</summary>
	public bool RandomTargets { get; set; }

	/// <summary>The setup's <see cref="DealsCards" />, which a switch to multiplayer leaves alone.</summary>
	public bool Cards { get; set; }

	/// <summary>Whether ATH Pause may stop the clock. Off for a hunt without any break.</summary>
	public bool PauseAllowed { get; set; } = true;

	/// <summary>A Community Medal Hunt for the whole lobby, not a hunt of the player's own.</summary>
	public bool Multiplayer { get; set; }

	/// <summary>A hunt of your own against someone who hunts the same levels in another lobby. Never with <see cref="Multiplayer" />.</summary>
	public bool Duel { get; set; }

	/// <summary>Whether anyone else plays along, in the same lobby or in another one.</summary>
	public bool HasOthers => Multiplayer || Duel;

	/// <summary>Multiplayer only: how many teams there are. 1 is the whole lobby together, 0 as many as the players fill.</summary>
	public int Teams { get; set; } = 1;

	/// <summary>Multiplayer only: how many players a team takes. 0 is any number, 1 every player for themselves.</summary>
	public int TeamSize { get; set; }

	/// <summary>More than one team only: what each place among a level's medals scores.</summary>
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

	/// <summary>Multiplayer only: the fewest players a quota by share needs, so a small lobby waits for more than its share.</summary>
	public int QuotaLeast { get; set; }

	/// <summary>Multiplayer only: when the host can skip a level alone.</summary>
	public HostSkip HostSkip { get; set; }

	/// <summary>Multiplayer only: whether the lobby can vote a level away.</summary>
	public bool VoteSkip { get; set; } = true;

	/// <summary>Whether a vote skip still works once the first medal has started the snipe window.</summary>
	public bool VoteSkipInSnipe { get; set; }

	/// <summary>Whether a vote skip works while leaving the level costs time.</summary>
	public bool VoteSkipForPenalty { get; set; } = true;

	/// <summary>How many minutes a level runs before a vote skip works. 0 is at once.</summary>
	public int VoteSkipMinutes { get; set; }

	/// <summary>Whether the first medal on a level starts a countdown.</summary>
	public bool HasSnipe => Advance is LevelAdvance.SnipeWindow or LevelAdvance.SnipeOrQuota;

	/// <summary>Whether enough medals on a level move the lobby on.</summary>
	public bool HasQuota => Advance is LevelAdvance.Quota or LevelAdvance.SnipeOrQuota;

	/// <summary>The pool of the levels ATH draws. What it draws behind a playlist can be any level.</summary>
	public LevelPool DrawPool => RandomPlaylist ? Pool : LevelPool.Any;

	/// <summary>Whether the random levels can have records at all, so their number says something.</summary>
	public bool HasRecordRange => RandomPlaylist && Pool != LevelPool.NoRecords;

	/// <summary>Whether the random levels leave out the ones the player has a record on. Never in multiplayer.</summary>
	public bool LeavesOutDriven => HasRecordRange && !Multiplayer && NewLevelsOnly;

	/// <summary>Whether only GTR's records tell which random levels fit.</summary>
	public bool FiltersByRecords => LeavesOutDriven || (HasRecordRange && (LeastRecords > 0 || MostRecords > 0));

	/// <summary>Whether the adventure levels are mixed into the random ones. All of them have more records than any limit.</summary>
	public bool MixesAdventure => HasRecordRange && AdventureLevels && MostRecords == 0;

	/// <summary>Whether the hunt goes on with drawn levels once its playlist is through.</summary>
	public bool DrawsAfterPlaylist => !RandomPlaylist && PlaylistEnd is PlaylistEnd.RandomLevels or PlaylistEnd.AdventureLevels;

	/// <summary>Whether levels of the playlist come up again once it is through, which no hunt without repeats can do.</summary>
	public bool RepeatsPlaylist => !RandomPlaylist && PlaylistEnd is PlaylistEnd.StartOver or PlaylistEnd.Missed;

	/// <summary>Whether every level ATH draws is an adventure level.</summary>
	public bool DrawsOnlyAdventure => !RandomPlaylist && PlaylistEnd == PlaylistEnd.AdventureLevels;

	/// <summary>Whether the goal depends on the records GTR has, and a level can be without it.</summary>
	public bool HuntsRecord => IsRecordMedal(Goal);

	/// <summary>Whether a level can be without the goal. In a pool of beaten or unbeaten medals each has a world record.</summary>
	public bool MayLackRecord =>
		HuntsRecord && !(RandomPlaylist && Goal == HuntMedal.WorldRecord && Pool is LevelPool.Unbeaten or LevelPool.Beaten);

	/// <summary>Whether a level without the goal is left out. A pool of levels without records has no other ones.</summary>
	public bool LeavesOutUnrecorded =>
		WithoutRecord == WithoutRecord.SkipLevel && MayLackRecord && !(RandomPlaylist && Pool == LevelPool.NoRecords);

	/// <summary>
	///     Whether only levels with the goal are drawn: where the rules say so, and from the pool of beaten medals, as somebody
	///     has to have driven those.
	/// </summary>
	public bool DrawsOnlyWithGoal => LeavesOutUnrecorded || (MayLackRecord && RandomPlaylist && Pool == LevelPool.Beaten);

	/// <summary>Whether any finish takes a level nobody has a record on: it sets the world record the hunt is after.</summary>
	public bool AnyTimeSetsRecord => WithoutRecord == WithoutRecord.AnyTime && Goal == HuntMedal.WorldRecord && MayLackRecord;

	/// <summary>Whether every level has a medal of its own as its target, drawn from its times. Never in multiplayer.</summary>
	public bool HuntsRandomTargets => !Multiplayer && RandomTargets;

	/// <summary>Whether every level ends with a pick of cards that change the next ones. Never in multiplayer.</summary>
	public bool DealsCards => !Multiplayer && Cards;

	/// <summary>The slowest medal that can take a level of the hunt. Cards can bring it down.</summary>
	public HuntMedal EasiestGoal
	{
		get
		{
			if (HuntsRandomTargets || DealsCards)
			{
				return HuntMedal.Bronze;
			}

			return AnyTimeSetsRecord ? HuntMedal.AnyTime : Goal;
		}
	}

	/// <summary>Whether the rules need a time only GTR's records give.</summary>
	public bool NeedsRecordTimes =>
		HuntsRandomTargets || HuntsRecord || (Timed && TargetBonusMs > 0 && IsRecordMedal(BonusMedal));

	/// <summary>Whether the run has a clock at all. Without one it only ends when the playlist does, or by hand.</summary>
	public bool Timed => DurationMs > 0;

	/// <summary>How many attempts a level gives before it is lost and skipped. 0 is no limit, as always in multiplayer.</summary>
	public int AttemptLimit => Multiplayer ? 0 : AttemptsPerLevel;

	/// <summary>How many minutes a level gives before it is lost and skipped. 0 is no limit, as always in multiplayer.</summary>
	public int LevelLimitMinutes => Multiplayer ? 0 : MinutesPerLevel;

	/// <summary>How many levels can be lost before the hunt ends. 0 is no limit, as always in multiplayer.</summary>
	public int LifeCount => Multiplayer ? 0 : Lives;

	/// <summary>
	///     Whether a skip can take time off the clock. Without a clock or a penalty every skip is free. Never in a duel:
	///     both hunts have to end at the same time, so a skip can only cost a life there.
	/// </summary>
	public bool SkipsCost => Timed && !Duel && (PenaltyTimeMs > 0 || PenaltyExtra != PenaltyExtra.None);

	/// <summary>A multiplayer hunt of teams or players against each other, which the points decide.</summary>
	public bool ScoresPoints => Multiplayer && Teams != 1;

	/// <summary>The same with teams that can have more than one player.</summary>
	public bool HasTeams => ScoresPoints && TeamSize != 1;

	/// <summary>
	///     The medal <see cref="SkipStep" /> below the goal. Taking it lets the level be skipped for free, like gold
	///     does. With no free skip medal, or nothing below the goal, it is the goal itself.
	/// </summary>
	public HuntMedal SkipMedal => Ladder[Math.Min(LadderIndex(Goal) + SkipStep, Ladder.Length - 1)];

	/// <summary>Whether a medal under the goal lets a level be skipped for free.</summary>
	public bool HasSkipMedal => SkipMedal != Goal;

	public string GoalName => HuntsRandomTargets ? _randomTarget : NameOf(Goal);

	public string GoalLabel => HuntsRandomTargets ? _randomTargetLabel : LabelOf(Goal);

	public string SkipName => NameOf(SkipMedal);

	public string SkipLabel => LabelOf(SkipMedal);

	/// <summary>The record medal every level of the pool has, or null when none is asked for.</summary>
	private HuntMedal? NeededRecord => DrawsOnlyWithGoal ? Goal : null;

	/// <summary>GTR works these out from the records on a level, so a level without records has none of them.</summary>
	public static bool IsRecordMedal(HuntMedal medal)
	{
		return medal is HuntMedal.WorldRecord or HuntMedal.Apex or HuntMedal.Expert;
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
			_ => "G",
		};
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
			_ => "Gold",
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
			_ => level.TimeGold,
		};
	}

	/// <summary>A level's attempts so far: "2 of 3" under a limit, else "2".</summary>
	public string AttemptsText(int attempts)
	{
		return AttemptLimit > 0 ? $"{attempts} of {AttemptLimit}" : attempts.ToString();
	}

	/// <summary>The Autoskip the hunt plays by: the player's own, but always at once in a duel.</summary>
	public AutoskipMode AutoskipFor(AutoskipMode chosen)
	{
		return Duel ? AutoskipMode.OnSuccess : chosen;
	}

	public RunSettings Copy()
	{
		RunSettings copy = (RunSettings)MemberwiseClone();
		copy.Playlist = [.. Playlist];

		return copy;
	}

	/// <summary>Whether both rules draw their random levels from the same pool, so a level drawn under one fits the other.</summary>
	public bool DrawsLike(RunSettings other)
	{
		return LeastRecords == other.LeastRecords && MostRecords == other.MostRecords &&
		       LeastAuthorSeconds == other.LeastAuthorSeconds && MostAuthorSeconds == other.MostAuthorSeconds &&
		       NeedsRecordTimes == other.NeedsRecordTimes && NeededRecord == other.NeededRecord;
	}

	/// <summary>
	///     A copy for a run about to start: a shuffled playlist gets its order for this run here, and without repeats each
	///     level stays in it once.
	/// </summary>
	public RunSettings ForNewRun()
	{
		RunSettings copy = Copy();

		if (RejectDuplicateLevels && !RepeatsPlaylist)
		{
			copy.Playlist = Playlist.GroupBy(level => level.UID).Select(copies => copies.First()).ToList();
		}

		if (!ShufflePlaylist)
		{
			return copy;
		}

		copy.Playlist = copy.Playlist.OrderBy(_ => _random.Next()).ToList();

		return copy;
	}

	/// <summary>What <paramref name="medal" /> takes on the level in this hunt: any time for a world record nobody has set yet.</summary>
	public double HuntTimeOf(HuntMedal medal, LevelScriptableObject level, LevelItem drawn)
	{
		return IsOpenRecord(medal, drawn) ? TimeFormatter.NoLimit : TimeOf(medal, level, drawn);
	}

	/// <summary>The same for a level that has not loaded yet, 0 when nobody knows.</summary>
	public float HuntTimeOf(HuntMedal medal, LevelItem drawn)
	{
		return IsOpenRecord(medal, drawn) ? (float)TimeFormatter.NoLimit : drawn?.TimeOf(medal) ?? 0f;
	}

	/// <summary>
	///     The rules as they are on one level: a hunt for random targets gets the level's own there, always the same one.
	///     <paramref name="drawn" /> is what the level pool knows of the level, or null.
	/// </summary>
	public RunSettings On(string levelUid, LevelItem drawn)
	{
		if (HuntsRandomTargets)
		{
			return WithGoal(RandomGoal(levelUid ?? "", drawn));
		}

		return drawn == null ? this : Hunting(GoalOn(medal => !IsRecordMedal(medal) || HuntTimeOf(medal, drawn) > 0f));
	}

	/// <summary>
	///     The rules on a loaded level: where it lacks the goal, they hunt the next slower medal it has. Any time is the last, which
	///     every level has.
	/// </summary>
	public RunSettings On(LevelScriptableObject level, LevelItem drawn)
	{
		RunSettings rules = On(level.UID, drawn);

		return rules.Hunting(rules.GoalOn(medal => rules.HuntTimeOf(medal, level, drawn) > 0d));
	}

	/// <summary>
	///     What a skip costs, in whole seconds as milliseconds, on a level whose <see cref="PenaltyMedal" /> takes
	///     <paramref name="medalSeconds" />, with <paramref name="leftMs" /> on the clock and <paramref name="passedMs" /> played.
	/// </summary>
	public int PenaltyAt(double medalSeconds, double leftMs, double passedMs)
	{
		if (!SkipsCost)
		{
			return 0;
		}

		double extraMs = PenaltyExtra switch
		{
			PenaltyExtra.MedalTime => medalSeconds * 1000d,
			PenaltyExtra.TimeLeft => Math.Max(0d, leftMs) * PenaltyPercent / 100d,
			PenaltyExtra.TimePassed => passedMs * PenaltyPercent / 100d,
			_ => 0d,
		};

		return PenaltyTimeMs + (int)Math.Round(extraMs / 1000d) * 1000;
	}

	/// <summary>The time <see cref="PenaltyMedal" /> takes on the level, or its author time when it has none.</summary>
	public double PenaltyMedalTime(LevelScriptableObject level)
	{
		double time = TimeOf(PenaltyMedal, level, null);

		return time > 0d ? time : level.TimeAuthor;
	}

	/// <summary>
	///     What the place, counted from 0, scores among <paramref name="medalists" /> medals on a level: the fixed
	///     table, or as many points for the first as there are medals.
	/// </summary>
	public int PointsFor(int place, int medalists)
	{
		if (Points == PointTable.ByCount)
		{
			return medalists - place;
		}

		return place < _fixedPoints.Length ? _fixedPoints[place] : 1;
	}

	/// <summary>Whether a run on these settings plays by the same rules as one on <paramref name="other" />.</summary>
	public bool SameRules(RunSettings other)
	{
		return RuleCode.Of(this) == RuleCode.Of(other);
	}

	/// <summary>Hunts another medal. The time gain follows it, unless it was on another one.</summary>
	public void SetGoal(HuntMedal goal)
	{
		BonusMedal = BonusMedal == Goal ? goal : BonusMedal;
		Goal = goal;
	}

	/// <summary>
	///     What <see cref="SkipMedal" /> takes on the level. Where GTR has none, like an apex on a level with few records,
	///     the next slower medal stands in.
	/// </summary>
	public double SkipTimeOf(LevelScriptableObject level, LevelItem drawn)
	{
		return Ladder.Skip(LadderIndex(SkipMedal)).Select(medal => TimeOf(medal, level, drawn)).FirstOrDefault(time => time > 0d);
	}

	/// <summary>A copy that hunts one medal on every level, as <see cref="SetGoal" /> does.</summary>
	public RunSettings WithGoal(HuntMedal goal)
	{
		RunSettings copy = Copy();

		copy.RandomTargets = false;
		copy.SetGoal(goal);

		return copy;
	}

	/// <summary>One of the medals the level has a time for. Its UID picks it, so asking twice gives the same.</summary>
	private static HuntMedal RandomGoal(string levelUid, LevelItem drawn)
	{
		List<HuntMedal> medals = Ladder.Where(medal => medal != HuntMedal.AnyTime)
			.Where(medal => !IsRecordMedal(medal) || drawn?.TimeOf(medal) > 0f)
			.ToList();

		return medals[levelUid.Sum(letter => letter) % medals.Count];
	}

	/// <summary>The goal, or the next medal under it that is <paramref name="there" />.</summary>
	private HuntMedal GoalOn(Func<HuntMedal, bool> there)
	{
		return Ladder.Skip(LadderIndex(Goal)).First(medal => medal == HuntMedal.AnyTime || there(medal));
	}

	private RunSettings Hunting(HuntMedal goal)
	{
		return goal == Goal ? this : WithGoal(goal);
	}

	/// <summary>Whether any finish on the level sets the world record. Not when GTR could not be asked for its records.</summary>
	private bool IsOpenRecord(HuntMedal medal, LevelItem drawn)
	{
		return AnyTimeSetsRecord && medal == HuntMedal.WorldRecord && drawn != null && drawn.RecordsKnown &&
		       drawn.WorldRecordTime <= 0f;
	}
}
