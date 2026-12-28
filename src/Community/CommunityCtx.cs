using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using AuthorTimeHunting.Entities;
using AuthorTimeHunting.Gamemodes;
using AuthorTimeHunting.RunBar;
using AuthorTimeHunting.Service;
using UnityEngine;
using ZeepkistClient;
using ZeepkistNetworking;
using Logger = AuthorTimeHunting.Util.Logger;

namespace AuthorTimeHunting.Community;

/// <summary>
///     The state of a Community Medal Hunt: the whole lobby is one team, hunting on the singleplayer rules. It holds
///     the clock, the level being raced with its medal times, the levels the team took and every player's medals.
/// </summary>
public class CommunityCtx
{
	/// <summary>A run time this far under the one seen before is a new attempt, not a ghost's lag.</summary>
	private const float _newAttemptSeconds = 0.5f;

	/// <summary>What the first places among a level's medals score on the fixed point table. Every place after scores 1.</summary>
	private static readonly int[] _fixedPoints = [10, 8, 6, 5, 4, 3, 2];

	/// <summary>How long overtime waits, once nobody can beat the target, for a finish still on its way here.</summary>
	private static readonly TimeSpan _finishGrace = TimeSpan.FromSeconds(1);

	/// <summary>Every player's chat color as last seen, so it stays on the board and in the messages after they leave.</summary>
	private readonly Dictionary<ulong, Color> _chatColors = new();

	/// <summary>Who started an attempt after the clock ran out: their times no longer count.</summary>
	private readonly HashSet<ulong> _lateRacers = [];

	/// <summary>The best time of each player with the medal on the level being raced, by Steam id.</summary>
	private readonly Dictionary<ulong, float> _levelTimes = new();

	/// <summary>How long the level being raced has run. Unlike the hunt's clock it runs on once the team has it.</summary>
	private readonly Stopwatch _levelWatch = new();

	/// <summary>Who took the medal on the level being raced, first one first.</summary>
	private readonly List<ulong> _medalists = [];

	/// <summary>The levels the hunt has started, by UID.</summary>
	private readonly HashSet<string> _played = [];

	/// <summary>Every player's score, by Steam id.</summary>
	private readonly Dictionary<ulong, CommunityScore> _scores = new();

	/// <summary>The levels the team took the goal on, by UID.</summary>
	private readonly HashSet<string> _taken = [];

	/// <summary>How many times a Free4All handed out points, for when each player reached theirs.</summary>
	private int _awards;

	private TimeSpan _banked;

	/// <summary>When a racer in overtime could last still beat the target.</summary>
	private DateTime _beatableAt;

	/// <summary>What time gains put on the clock, and skip penalties took off it.</summary>
	private int _bonusMs;

	/// <summary>How many levels the host wrote off as broken.</summary>
	private int _broken;

	/// <summary>The level being raced and what the level pool knew of it, for the medal any time earns on it.</summary>
	private LevelItem _drawn;

	/// <summary>The attempts that ran as the clock ran out, by Steam id, with the longest run time seen.</summary>
	private Dictionary<ulong, float> _lastAttempts = new();

	private LevelScriptableObject _level;

	private TimeSpan _levelStartedAt;

	private int _penaltyMs;

	/// <summary>The time of the medal the rules price a skip of the level being raced by, in seconds.</summary>
	private double _penaltyTime;

	private DateTime? _runningSince;

	/// <summary>The leaderboard as the level started: a time already on it belongs to the level before.</summary>
	private Dictionary<ulong, float> _staleTimes = new();

	public CommunityCtx(RunSettings settings)
	{
		Settings = settings;
		FreeSkips = settings.FreeSkips;
	}

	public RunSettings Settings { get; }

	/// <summary>Something else than ATH added a level to a hunt on random levels: nobody earns trophies in it.</summary>
	public bool Invalid { get; set; }

	/// <summary>Where the level being raced sits in the lobby's playlist.</summary>
	public int PlaylistIndex { get; set; }

	/// <summary>How many levels the hunt has started.</summary>
	public int LevelCount { get; private set; }

	/// <summary>How many levels counted: every one started, but the broken ones.</summary>
	public int LevelsPlayed { get; private set; }

	public string LevelName { get; private set; }

	public string LevelAuthor { get; private set; }

	public string LevelUid { get; private set; }

	/// <summary>What the goal medal takes on the level being raced, in seconds.</summary>
	public double TargetTime { get; private set; }

	/// <summary>What the free skip medal and the time gain's medal take on the level, in seconds. 0 is unknown.</summary>
	public double SkipTime { get; private set; }

	public double BonusTime { get; private set; }

	/// <summary>The goal the level is hunted for. A level the pool knows no time for falls back to its author time.</summary>
	public HuntMedal LevelGoal { get; private set; }

	/// <summary>The fastest time anyone in the lobby drove on the level being raced, or 0.</summary>
	public float LevelBest { get; private set; }

	/// <summary>Whether the time gain has been paid on the level being raced. It pays once a level.</summary>
	public bool LevelBonusPaid { get; private set; }

	/// <summary>When the snipe window closes, on <see cref="LevelPlayed" />. Null while nobody has the medal yet.</summary>
	public TimeSpan? SnipeEndsAt { get; set; }

	/// <summary>The host stopped the clock. The lobby races on, but no time passes and no level runs out.</summary>
	public bool Paused { get; set; }

	/// <summary>The clock ran out while a racer could still beat the target: the hunt holds until nobody can.</summary>
	public bool Overtime { get; private set; }

	public int FreeSkips { get; private set; }

	/// <summary>The levels left for free with the free skip medal.</summary>
	public int Golds { get; private set; }

	/// <summary>The skips that cost the penalty.</summary>
	public int Penalties { get; private set; }

	/// <summary>What a penalty skip of the level being raced would cost right now.</summary>
	public int NextPenaltyMs => Settings.PenaltyAt(_penaltyTime, Remaining.TotalMilliseconds);

	/// <summary>What the last penalty skip cost.</summary>
	public int LastPenaltyMs { get; private set; }

	/// <summary>The levels the team took: one medal on a level takes it for everyone.</summary>
	public int TeamScore => _taken.Count;

	public int LevelMedalists => _medalists.Count;

	/// <summary>Everyone in the lobby.</summary>
	public int LobbySize => ZeepkistNetwork.PlayerList.Count;

	/// <summary>
	///     How many players need the medal before a quota moves the lobby on: a set number, or a share of the lobby
	///     rounded up. 0 while the lobby is empty.
	/// </summary>
	public int QuotaNeed
	{
		get
		{
			if (Settings.QuotaPlayers > 0)
			{
				return Settings.QuotaPlayers;
			}

			return (Settings.QuotaPercent * LobbySize + 99) / 100;
		}
	}

	public bool LevelTaken => _medalists.Count > 0;

	/// <summary>Who took the medal on the level being raced, by Steam id, first one first.</summary>
	public IReadOnlyList<ulong> LevelMedalistIds => _medalists;

	/// <summary>The scores of who took the medal on the level being raced, first one first.</summary>
	public List<CommunityScore> LevelMedalistScores => _medalists.Select(steamId => _scores[steamId]).ToList();

	public TimeSpan Played => _banked + (_runningSince == null ? TimeSpan.Zero : DateTime.UtcNow - _runningSince.Value);

	public TimeSpan Remaining => TimeSpan.FromMilliseconds(Settings.DurationMs + _bonusMs - _penaltyMs) - Played;

	/// <summary>What the clock shows: the time left, or on a hunt without a clock the time played.</summary>
	public TimeSpan Clock => Settings.Timed ? Remaining : Played;

	public TimeSpan LevelPlayed => _levelWatch.Elapsed;

	public TimeSpan LevelRemaining => TimeSpan.FromMinutes(Settings.LevelMinutes) - LevelPlayed;

	/// <summary>Whether the level has a time limit, and it ran out.</summary>
	public bool LevelTimeUp => Settings.LevelMinutes > 0 && LevelRemaining <= TimeSpan.Zero;

	public TimeSpan? SnipeRemaining => SnipeEndsAt == null ? null : SnipeEndsAt.Value - LevelPlayed;

	public bool IsTimeOver => Settings.Timed && Remaining <= TimeSpan.Zero;

	/// <summary>Whether the targets or the levels the hunt was set to end after are in. The level being raced counts.</summary>
	public bool HasReachedEnd =>
		(Settings.EndTargets > 0 && TeamScore >= Settings.EndTargets)
		|| (Settings.EndLevels > 0 && LevelsPlayed + CountedBroken >= Settings.EndLevels);

	private int CountedBroken => Settings.EndCountsBroken ? _broken : 0;

	/// <summary>
	///     Runs the level's time while <paramref name="racing" />, and the hunt's clock too unless the team has the
	///     level. Holds both otherwise.
	/// </summary>
	public void FollowRace(bool racing)
	{
		FollowLevel(racing);
		FollowClock(racing && !LevelTaken);
	}

	/// <summary>Gives back the time the level being raced took, as if it had never run. It no longer counts as played.</summary>
	public void RefundLevel()
	{
		FollowRace(false);
		_banked = _levelStartedAt;
		LevelsPlayed--;
		_broken++;
	}

	/// <summary><paramref name="drawn" /> is what the level pool knew of the level, or null.</summary>
	public void StartLevel(LevelScriptableObject level, LevelItem drawn)
	{
		LevelCount++;
		LevelsPlayed++;
		LevelName = level.Name;
		LevelAuthor = level.Author;
		LevelUid = level.UID;
		_level = level;
		_drawn = drawn;
		LevelGoal = Settings.Goal;
		TargetTime = RunSettings.TimeOf(Settings.Goal, level, drawn);
		SkipTime = Settings.HasSkipMedal ? RunSettings.TimeOf(Settings.SkipMedal, level, drawn) : 0d;
		BonusTime = RunSettings.TimeOf(Settings.BonusMedal, level, drawn);
		_penaltyTime = Settings.PenaltyMedalTime(level);
		LevelBest = 0f;
		LevelBonusPaid = false;
		SnipeEndsAt = null;
		_levelStartedAt = Played;
		_levelWatch.Reset();
		_medalists.Clear();
		_levelTimes.Clear();
		_played.Add(level.UID);
		_staleTimes = Leaderboard().ToDictionary(entry => entry.SteamID, entry => entry.Time);

		if (TargetTime > 0d)
		{
			return;
		}

		Logger.LogWarning($"CommunityCtx: No {RunSettings.NameOf(Settings.Goal)} known for '{level.Name}', "
		                  + "hunting its author time.");
		LevelGoal = HuntMedal.Author;
		TargetTime = level.TimeAuthor;
	}

	/// <summary>
	///     Scores every player who has driven under the target time since the last look, and returns them. A new
	///     best time can also pay the level's time gain.
	/// </summary>
	public List<CommunityScore> TakeMedals()
	{
		List<CommunityScore> taken = [];

		foreach (LeaderboardItem entry in Leaderboard())
		{
			if (!IsFresh(entry))
			{
				continue;
			}

			TrackBest(entry.Time);

			if (!Reaches(entry.Time, TargetTime))
			{
				continue;
			}

			_levelTimes[entry.SteamID] = entry.Time;

			if (_medalists.Contains(entry.SteamID))
			{
				continue;
			}

			CommunityScore score = ScoreOf(entry);
			score.AddMedal(_medalists.Count == 0);
			_medalists.Add(entry.SteamID);
			_taken.Add(LevelUid);
			taken.Add(score);
		}

		return taken;
	}

	/// <summary>Whether the level's time gain is earned and not yet paid. Pays it, as far as the clock's cap allows.</summary>
	public bool PayBonus()
	{
		if (LevelBonusPaid || !Settings.Timed || Settings.TargetBonusMs <= 0 || BonusTime <= 0d || LevelBest <= 0f
		    || !Reaches(LevelBest, BonusTime))
		{
			return false;
		}

		LevelBonusPaid = true;
		_bonusMs += BonusRoom();

		return true;
	}

	/// <summary>
	///     What leaving the level being raced would cost right now. A level the team took costs nothing; otherwise it
	///     is a skip, priced like a singleplayer one: the free skip medal, then a free skip, then the penalty.
	/// </summary>
	public SkipKind NextSkip()
	{
		if (LevelTaken)
		{
			return SkipKind.Author;
		}

		if (SkipTime > 0d && LevelBest > 0f && Reaches(LevelBest, SkipTime))
		{
			return SkipKind.Gold;
		}

		if (!Settings.Timed)
		{
			return SkipKind.None;
		}

		return FreeSkips > 0 ? SkipKind.FreeSkip : SkipKind.Penalty;
	}

	/// <summary>Leaves the level being raced and pays what <see cref="NextSkip" /> says it costs.</summary>
	public SkipKind LeaveLevel()
	{
		SkipKind kind = NextSkip();

		switch (kind)
		{
			case SkipKind.Gold:
				Golds++;
				break;
			case SkipKind.FreeSkip:
				FreeSkips--;
				break;
			case SkipKind.Penalty:
				Penalties++;
				LastPenaltyMs = NextPenaltyMs;
				_penaltyMs += LastPenaltyMs;
				break;
		}

		return kind;
	}

	/// <summary>The fastest medal <paramref name="time" /> earns on the level being raced, Any Time for none.</summary>
	public HuntMedal MedalOf(double time)
	{
		if (_level == null)
		{
			return HuntMedal.AnyTime;
		}

		return RunSettings.Ladder.Where(medal => medal != HuntMedal.AnyTime && EarnedBy(medal, time))
			.DefaultIfEmpty(HuntMedal.AnyTime).First();
	}

	/// <summary>The players with the most medals, best first; on a tie, whoever got there first.</summary>
	public List<CommunityScore> Leaders(int count)
	{
		return _scores.Values.Where(score => score.Medals > 0).OrderByDescending(score => score.Medals)
			.ThenBy(score => score.LastMedalAt).Take(count).ToList();
	}

	/// <summary>
	///     Free4All: who has the medal on the level being raced, fastest first, the order its points go by. On equal
	///     times, whoever took the medal first.
	/// </summary>
	public List<CommunityScore> LevelStandings()
	{
		return _medalists.OrderBy(steamId => _levelTimes[steamId]).Select(steamId => _scores[steamId]).ToList();
	}

	/// <summary>
	///     What the place, counted from 0, scores among <paramref name="medalists" /> medals on a level: the fixed
	///     table, or as many points for the first as there are medals.
	/// </summary>
	public int PointsFor(int place, int medalists)
	{
		if (Settings.Points == PointTable.ByCount)
		{
			return medalists - place;
		}

		return place < _fixedPoints.Length ? _fixedPoints[place] : 1;
	}

	/// <summary>Free4All: scores the level being raced as it stands, and returns its standings.</summary>
	public List<CommunityScore> AwardPoints()
	{
		List<CommunityScore> standings = LevelStandings();

		for (int place = 0; place < standings.Count; place++)
		{
			_awards++;
			standings[place].AddPoints(PointsFor(place, standings.Count), _awards);
		}

		return standings;
	}

	/// <summary>Free4All: the players with the most points, best first; on a tie, whoever got there first.</summary>
	public List<CommunityScore> Standings(int count)
	{
		return _scores.Values.Where(score => score.Points > 0).OrderByDescending(score => score.Points)
			.ThenBy(score => score.PointsReachedAt).Take(count).ToList();
	}

	/// <summary>The player with the highest <paramref name="count" />; on a tie, whoever got there first. Null for none.</summary>
	public CommunityScore TopBy(Func<CommunityScore, int> count)
	{
		return _scores.Values.Where(score => count(score) > 0).OrderByDescending(count)
			.ThenBy(score => score.LastMedalAt).FirstOrDefault();
	}

	/// <summary>A player's chat color: as they have it while here, as last seen once they left, white if never seen.</summary>
	public Color ChatColorOf(ulong steamId)
	{
		ZeepkistNetworkPlayer player = ZeepkistNetwork.PlayerList.FirstOrDefault(listed => listed.SteamID == steamId);

		if (player != null)
		{
			_chatColors[steamId] = player.IsLocal ? PlayerManager.Instance.GetChatColor() : player.chatColor;
		}

		return _chatColors.TryGetValue(steamId, out Color color) ? color : Color.white;
	}

	/// <summary>The medals a player took in this hunt, 0 for one who has none or was never here.</summary>
	public int MedalsOf(ulong steamId)
	{
		return _scores.TryGetValue(steamId, out CommunityScore score) ? score.Medals : 0;
	}

	/// <summary>The points a player scored in this hunt, 0 for one who has none or was never here.</summary>
	public int PointsOf(ulong steamId)
	{
		return _scores.TryGetValue(steamId, out CommunityScore score) ? score.Points : 0;
	}

	public bool IsTaken(string levelUid)
	{
		return _taken.Contains(levelUid);
	}

	public bool WasPlayed(string levelUid)
	{
		return _played.Contains(levelUid);
	}

	/// <summary>Starts overtime if an attempt running now can still beat the target. Only these attempts count from here on.</summary>
	public bool StartOvertime()
	{
		_lastAttempts = RunTimes();
		int beatable = _lastAttempts.Values.Count(CanBeatTarget);
		Logger.LogInfo(
			$"CommunityCtx: The clock ran out, {beatable} of {_lastAttempts.Count} attempts can still beat the target.");

		if (beatable == 0)
		{
			return false;
		}

		Overtime = true;
		_beatableAt = DateTime.UtcNow;

		return true;
	}

	/// <summary>
	///     Whether overtime goes on: an attempt from before the clock ran out can still beat the target. A crash or a
	///     respawn ends that attempt.
	/// </summary>
	public bool HoldsOvertime()
	{
		Dictionary<ulong, float> running = RunTimes();

		_lastAttempts = _lastAttempts.Where(attempt => StillRuns(attempt, running))
			.ToDictionary(attempt => attempt.Key, attempt => Math.Max(attempt.Value, running[attempt.Key]));
		_lateRacers.UnionWith(running.Keys.Where(steamId => !_lastAttempts.ContainsKey(steamId)));

		if (_lastAttempts.Values.Any(CanBeatTarget))
		{
			_beatableAt = DateTime.UtcNow;
		}

		return DateTime.UtcNow - _beatableAt < _finishGrace;
	}

	/// <summary>The lobby's times.</summary>
	private static List<LeaderboardItem> Leaderboard()
	{
		return (ZeepkistNetwork.Leaderboard ?? []).ToList();
	}

	/// <summary>How long every attempt on the level has been running, by Steam id. Nothing for who crashed or waits.</summary>
	private static Dictionary<ulong, float> RunTimes()
	{
		Dictionary<ulong, float> times = new();

		foreach (ZeepkistNetworkPlayer player in ZeepkistNetwork.PlayerList)
		{
			float time = RunTimeOf(player);

			if (time <= 0f)
			{
				continue;
			}

			times[player.SteamID] = time;
		}

		return times;
	}

	/// <summary>The other players' run times come from their ghosts, the host's own from the race timer.</summary>
	private static float RunTimeOf(ZeepkistNetworkPlayer player)
	{
		if (player.Zeepkist != null && player.Zeepkist.isDead)
		{
			return 0f;
		}

		if (player.IsLocal)
		{
			return GameStateObserver.IsRacing ? (float)GameStateObserver.RunTime : 0f;
		}

		return player.Zeepkist == null ? 0f : player.Zeepkist.displayRuntime;
	}

	private static bool StillRuns(KeyValuePair<ulong, float> attempt, Dictionary<ulong, float> running)
	{
		return running.TryGetValue(attempt.Key, out float time) && time > attempt.Value - _newAttemptSeconds;
	}

	private bool CanBeatTarget(float time)
	{
		return Reaches(time, TargetTime);
	}

	private void FollowLevel(bool racing)
	{
		if (racing)
		{
			_levelWatch.Start();
			return;
		}

		_levelWatch.Stop();
	}

	private void FollowClock(bool running)
	{
		if (running && _runningSince == null)
		{
			_runningSince = DateTime.UtcNow;
			return;
		}

		if (running || _runningSince == null)
		{
			return;
		}

		_banked += DateTime.UtcNow - _runningSince.Value;
		_runningSince = null;
	}

	/// <summary>What the time gain may put on the clock without filling it past its cap.</summary>
	private int BonusRoom()
	{
		if (Settings.ClockCapMs <= 0)
		{
			return Settings.TargetBonusMs;
		}

		int room = Settings.ClockCapMs - (int)Remaining.TotalMilliseconds;

		return Math.Max(0, Math.Min(Settings.TargetBonusMs, room));
	}

	private bool EarnedBy(HuntMedal medal, double time)
	{
		double medalTime = RunSettings.TimeOf(medal, _level, _drawn);

		return medalTime > 0d && Reaches(time, medalTime);
	}

	private bool Reaches(double time, double medal)
	{
		return Settings.TiesCount ? time <= medal : time < medal;
	}

	/// <summary>
	///     A time driven on this level: on the board, not the one left there from the level before, and not from an
	///     attempt that started in overtime.
	/// </summary>
	private bool IsFresh(LeaderboardItem entry)
	{
		if (entry.SteamID == 0 || entry.Time <= 0f || _lateRacers.Contains(entry.SteamID))
		{
			return false;
		}

		return !_staleTimes.TryGetValue(entry.SteamID, out float stale) || stale != entry.Time;
	}

	private void TrackBest(float time)
	{
		if (LevelBest > 0f && LevelBest <= time)
		{
			return;
		}

		LevelBest = time;
	}

	private CommunityScore ScoreOf(LeaderboardItem entry)
	{
		if (_scores.TryGetValue(entry.SteamID, out CommunityScore known))
		{
			known.Name = entry.Username;
			return known;
		}

		CommunityScore score = new(entry.SteamID, entry.Username);
		_scores[entry.SteamID] = score;

		return score;
	}
}
