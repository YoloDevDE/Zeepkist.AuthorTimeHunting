using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using AuthorTimeHunting.Entities;
using AuthorTimeHunting.Gamemodes;
using AuthorTimeHunting.RunBar;
using AuthorTimeHunting.Util;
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
	/// <summary>How much longer overtime waits for a finish still on its way here.</summary>
	private static readonly TimeSpan _finishGrace = TimeSpan.FromSeconds(1);

	/// <summary>Every player's chat color as last seen, so it stays on the board and in the messages after they leave.</summary>
	private readonly Dictionary<ulong, Color> _chatColors = new();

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

	/// <summary>The levels the lobby took the goal on, by UID.</summary>
	private readonly HashSet<string> _taken = [];

	/// <summary>Every team's points, by its number.</summary>
	private readonly Dictionary<int, CommunityTeam> _teams = new();

	/// <summary>How many times the hunt handed out points, for when each player reached theirs.</summary>
	private int _awards;

	private TimeSpan _banked;

	/// <summary>What time gains put on the clock, and skip penalties took off it.</summary>
	private int _bonusMs;

	/// <summary>How many levels the host wrote off as broken.</summary>
	private int _broken;

	/// <summary>The level being raced and what the level pool knew of it, for the medal any time earns on it.</summary>
	private LevelItem _drawn;

	/// <summary>When the hunt whose clock ran out ends, on <see cref="LevelPlayed" />. Null while the clock runs.</summary>
	private TimeSpan? _endsAt;

	private LevelScriptableObject _level;

	/// <summary>How long the level had run under the last host, on a hunt taken over.</summary>
	private TimeSpan _levelCarried;

	private TimeSpan _levelStartedAt;

	/// <summary>The last host's ATH did not say what the skips cost before this player took over.</summary>
	private bool _lostUnknown;

	private int _penaltyMs;

	/// <summary>The time of the medal the rules price a skip of the level being raced by, in seconds.</summary>
	private double _penaltyTime;

	private DateTime? _runningSince;

	/// <summary>How far Devmode moved the clock.</summary>
	private TimeSpan _shift;

	/// <summary>The leaderboard as the level started: a time already on it belongs to the level before.</summary>
	private Dictionary<ulong, float> _staleTimes = new();

	public CommunityCtx(RunSettings settings, TeamRoster roster)
	{
		Settings = settings;
		Roster = roster;
		FreeSkips = settings.FreeSkips;
	}

	public RunSettings Settings { get; }

	public TeamRoster Roster { get; }

	/// <summary>Something else than ATH added a level to a hunt on random levels: nobody earns trophies in it.</summary>
	public bool Invalid { get; set; }

	/// <summary>Where the level being raced sits in the lobby's playlist.</summary>
	public int PlaylistIndex { get; set; }

	/// <summary>Whether ATH draws the level after the one being raced: always on random ones, else behind the playlist's last.</summary>
	public bool DrawsNext => Settings.RandomPlaylist
	                         || (Settings.DrawsAfterPlaylist && PlaylistIndex + 1 >= Settings.Playlist.Count);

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

	/// <summary>The clock ran out, and the hunt holds for whoever can still take the level on the attempt they are on.</summary>
	public bool Overtime { get; private set; }

	/// <summary>The clock ran out and it is settled how long the hunt still holds.</summary>
	public bool IsEnding => _endsAt != null;

	public bool HasEnded => LevelPlayed >= _endsAt;

	public int FreeSkips { get; private set; }

	/// <summary>The levels left for free with the free skip medal.</summary>
	public int Golds { get; private set; }

	/// <summary>The skips that cost the penalty.</summary>
	public int Penalties { get; private set; }

	/// <summary>What a penalty skip of the level being raced would cost right now.</summary>
	public int NextPenaltyMs =>
		Settings.PenaltyAt(_penaltyTime, Remaining.TotalMilliseconds, Played.TotalMilliseconds);

	/// <summary>What the last penalty skip cost.</summary>
	public int LastPenaltyMs { get; private set; }

	/// <summary>What every penalty skip took off the clock together, or null when the last host did not say.</summary>
	public int? LostMs => _lostUnknown ? null : _penaltyMs;

	/// <summary>The levels the lobby took: one medal on a level takes it. A level that comes again can be taken again.</summary>
	public int TeamScore { get; private set; }

	public int LevelMedalists => _medalists.Count;

	/// <summary>Everyone in the lobby whose times count.</summary>
	public int LobbySize => ZeepkistNetwork.PlayerList.Count(player => Counts(player.SteamID));

	/// <summary>
	///     How many players need the medal before a quota moves the lobby on: a set number, or everyone in a smaller
	///     lobby, or a share of the lobby rounded up, with the fewest it takes. 0 while the lobby is empty.
	/// </summary>
	public int QuotaNeed
	{
		get
		{
			if (Settings.QuotaPlayers > 0)
			{
				return Math.Min(Settings.QuotaPlayers, LobbySize);
			}

			int share = (Settings.QuotaPercent * LobbySize + 99) / 100;

			return Math.Min(Math.Max(share, Settings.QuotaLeast), LobbySize);
		}
	}

	public bool LevelTaken => _medalists.Count > 0;

	/// <summary>Who took the medal on the level being raced, by Steam id, first one first.</summary>
	public IReadOnlyList<ulong> LevelMedalistIds => _medalists;

	/// <summary>The scores of who took the medal on the level being raced, first one first.</summary>
	public List<CommunityScore> LevelMedalistScores => _medalists.Select(steamId => _scores[steamId]).ToList();

	public TimeSpan Played => _banked + (_runningSince == null ? TimeSpan.Zero : DateTime.UtcNow - _runningSince.Value);

	public TimeSpan Remaining => TimeSpan.FromMilliseconds(Settings.DurationMs + _bonusMs - _penaltyMs) + _shift - Played;

	/// <summary>What the clock shows: the time left, also of overtime, or on a hunt without a clock the time played.</summary>
	public TimeSpan Clock
	{
		get
		{
			if (Overtime)
			{
				return _endsAt.Value - _finishGrace - LevelPlayed;
			}

			return Settings.Timed ? Remaining : Played;
		}
	}

	public TimeSpan LevelPlayed => _levelCarried + _levelWatch.Elapsed;

	public TimeSpan LevelRemaining => TimeSpan.FromMinutes(Settings.LevelMinutes) - LevelPlayed;

	/// <summary>Whether the level has a time limit, and it ran out.</summary>
	public bool LevelTimeUp => Settings.LevelMinutes > 0 && LevelRemaining <= TimeSpan.Zero;

	public TimeSpan? SnipeRemaining => SnipeEndsAt == null ? null : SnipeEndsAt.Value - LevelPlayed;

	/// <summary>Whether a snipe window is open and still has time left.</summary>
	public bool Sniping => SnipeRemaining > TimeSpan.Zero;

	/// <summary>Whether the rules let the lobby vote the level away right now.</summary>
	public bool VotesOpen => Settings.VoteSkip && LevelPlayed >= TimeSpan.FromMinutes(Settings.VoteSkipMinutes)
	                                           && (!Sniping || Settings.VoteSkipInSnipe)
	                                           && (Settings.VoteSkipForPenalty || NextSkip() != SkipKind.Penalty);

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
		TargetTime = Settings.HuntTimeOf(Settings.Goal, level, drawn);
		SkipTime = Settings.HasSkipMedal ? Settings.SkipTimeOf(level, drawn) : 0d;
		BonusTime = Settings.HuntTimeOf(Settings.BonusMedal, level, drawn);
		_penaltyTime = Settings.PenaltyMedalTime(level);
		LevelBest = 0f;
		LevelBonusPaid = false;
		SnipeEndsAt = null;
		_levelStartedAt = Played;
		_levelCarried = TimeSpan.Zero;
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

	/// <summary>Takes over the hunt as the last host left it, between two levels.</summary>
	public void CarryOn(CommunityHandover handover, IEnumerable<string> played)
	{
		CommunityMessage message = handover.Message;
		HuntProgress progress = message.Progress;

		TeamScore = message.TeamScore;
		Golds = message.Golds;
		Penalties = message.Penalties;
		FreeSkips = message.FreeSkips;
		LevelCount = message.LevelNumber;
		LevelsPlayed = progress.LevelsPlayed;
		Invalid = message.Invalid;
		Paused = message.Paused;
		_broken = progress.Broken;
		_lostUnknown = message.LostMs == null;
		_penaltyMs = message.LostMs ?? 0;
		_bonusMs = progress.ClockChangeMs + _penaltyMs;
		_banked = handover.Clock;

		if (Settings.Timed)
		{
			_banked = TimeSpan.FromMilliseconds(Settings.DurationMs + progress.ClockChangeMs) - handover.Clock;
		}

		_played.UnionWith(played);
		_taken.UnionWith(progress.Taken.Where(index => index < Settings.Playlist.Count)
			.Select(index => Settings.Playlist[index].UID));
		CarryOnScores(handover);
		CarryOnTeams(message);
	}

	/// <summary>Takes over the level being raced, with its times as the last host decided them and who has its medal.</summary>
	public void CarryOnLevel(LevelScriptableObject level, CommunityHandover handover)
	{
		CommunityMessage message = handover.Message;

		LevelName = level.Name;
		LevelAuthor = level.Author;
		LevelUid = level.UID;
		_level = level;
		LevelGoal = message.Goal;
		TargetTime = message.TargetTime;
		SkipTime = message.SkipTime;
		BonusTime = CarriedBonusTime(level);
		_penaltyTime = Settings.PenaltyMedalTime(level);
		LevelBonusPaid = message.Progress.BonusPaid;
		_levelStartedAt = TimeSpan.FromMilliseconds(message.Progress.LevelStartedMs);
		_levelCarried = CarriedLevelTime(handover.NextLevel);
		SnipeEndsAt = LevelPlayed + handover.Snipe;
		_medalists.AddRange(message.LevelMedalists);

		foreach (ulong steamId in _medalists)
		{
			LeaderboardItem entry = Leaderboard().FirstOrDefault(row => row.SteamID == steamId);

			_levelTimes[steamId] = entry.SteamID == steamId ? entry.Time : (float)TargetTime;
			_scores.TryAdd(steamId, new CommunityScore(steamId, handover.NameOf(steamId)));
		}
	}

	/// <summary>What the server message carries for a player who has to take the hunt over.</summary>
	public HuntProgress Progress()
	{
		return new HuntProgress
		{
			LevelsPlayed = LevelsPlayed,
			Broken = _broken,
			ClockChangeMs = _bonusMs - _penaltyMs,
			LevelStartedMs = (int)_levelStartedAt.TotalMilliseconds,
			BonusPaid = LevelBonusPaid,
			Taken = Settings.RandomPlaylist ? [] : TakenIndexes()
		};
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
			if (!IsFresh(entry) || !Counts(entry.SteamID))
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

			TeamScore += _medalists.Count == 0 ? 1 : 0;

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

	/// <summary>Sets the clock for Devmode, and the hunt goes on from there by itself.</summary>
	public void SetClock(TimeSpan left)
	{
		_shift += left - Remaining;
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
	///     Who has the medal on the level being raced, fastest first, the order its points go by. On equal
	///     times, whoever took the medal first.
	/// </summary>
	public List<CommunityScore> LevelStandings()
	{
		return _medalists.OrderBy(steamId => _levelTimes[steamId]).Select(steamId => _scores[steamId]).ToList();
	}

	/// <summary>Scores the level being raced as it stands, for the players and their teams, and returns its standings.</summary>
	public List<CommunityScore> AwardPoints()
	{
		List<CommunityScore> standings = LevelStandings();

		for (int place = 0; place < standings.Count; place++)
		{
			int points = Settings.PointsFor(place, standings.Count);

			_awards++;
			standings[place].AddPoints(points, _awards);
			TeamAt(Roster.TeamOf(standings[place].SteamId)).AddPoints(points, _awards);
		}

		return standings;
	}

	/// <summary>The teams with the most points, best first; on a tie, whichever got there first.</summary>
	public List<CommunityTeam> TeamStandings(int count)
	{
		return _teams.Values.OrderByDescending(team => team.Points).ThenBy(team => team.PointsReachedAt).Take(count)
			.ToList();
	}

	/// <summary>The players with the most points, best first; on a tie, whoever got there first.</summary>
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

	/// <summary>The points a player's team has, or without teams their own. 0 for one who has none or was never here.</summary>
	public int PointsOf(ulong steamId)
	{
		if (Settings.HasTeams)
		{
			return _teams.TryGetValue(Roster.TeamOf(steamId), out CommunityTeam team) ? team.Points : 0;
		}

		return _scores.TryGetValue(steamId, out CommunityScore score) ? score.Points : 0;
	}

	/// <summary>Whether the player's times count: not for one without a team, who came after a private hunt started.</summary>
	public bool Counts(ulong steamId)
	{
		return Roster.TeamOf(steamId) > 0;
	}

	/// <summary>The player's team as "[1] " in its color, for the chat and the leaderboard. Nothing without teams.</summary>
	public string TeamTag(ulong steamId)
	{
		int team = Settings.HasTeams ? Roster.TeamOf(steamId) : 0;

		return team == 0 ? "" : $"{CommunityMessage.Tinted(TeamColors.Of(team), $"[{team}]")} ";
	}

	/// <summary>The team of everyone in the lobby who has one, by Steam id. Empty for a hunt without teams.</summary>
	public Dictionary<ulong, int> PlayerTeams()
	{
		Dictionary<ulong, int> teams = new();

		if (!Settings.HasTeams)
		{
			return teams;
		}

		foreach (ZeepkistNetworkPlayer player in ZeepkistNetwork.PlayerList.Where(player => Counts(player.SteamID)))
		{
			teams[player.SteamID] = Roster.TeamOf(player.SteamID);
		}

		return teams;
	}

	public bool IsTaken(string levelUid)
	{
		return _taken.Contains(levelUid);
	}

	public bool WasPlayed(string levelUid)
	{
		return _played.Contains(levelUid);
	}

	/// <summary>
	///     The clock ran out: of the attempts being driven, <paramref name="runTimes" /> long so far, the youngest still gets
	///     the target's time, or the author time where any finish takes the level. Without one there is no overtime.
	/// </summary>
	public void StartOvertime(IReadOnlyCollection<float> runTimes)
	{
		double target = TargetTime < TimeFormatter.NoLimit ? TargetTime : _level.TimeAuthor;
		double left = runTimes.Count == 0 ? 0d : Math.Max(0d, target - runTimes.Min());
		TimeSpan length = TimeSpan.FromSeconds(left);

		Overtime = left > 0d;
		_endsAt = LevelPlayed + length + _finishGrace;
		Logger.LogInfo($"CommunityCtx: The clock ran out with {runTimes.Count} on an attempt, "
		               + $"overtime for {CommunityMessage.Short(length)}.");
	}

	/// <summary>The lobby's times.</summary>
	private static List<LeaderboardItem> Leaderboard()
	{
		return (ZeepkistNetwork.Leaderboard ?? []).ToList();
	}

	private List<int> TakenIndexes()
	{
		return Enumerable.Range(0, Settings.Playlist.Count).Where(index => IsTaken(Settings.Playlist[index].UID)).ToList();
	}

	/// <summary>The message lists the players best first, so their order there settles who was level with whom.</summary>
	private void CarryOnScores(CommunityHandover handover)
	{
		CommunityMessage message = handover.Message;
		List<ulong> players = message.Medals.Keys.ToList();
		List<ulong> byPoints = message.Points.Keys.ToList();

		foreach (ulong steamId in players)
		{
			CommunityScore score = new(steamId, handover.NameOf(steamId));
			int place = byPoints.Contains(steamId) ? byPoints.IndexOf(steamId) : players.IndexOf(steamId);

			message.Firsts.TryGetValue(steamId, out int firsts);
			message.Points.TryGetValue(steamId, out int points);
			score.CarryOn(message.Medals[steamId], firsts, message.HasTeams ? 0 : points, place);
			_scores[steamId] = score;
		}

		_awards = players.Count;
	}

	/// <summary>Every player's points are their team's, so any one of them tells what the team has.</summary>
	private void CarryOnTeams(CommunityMessage message)
	{
		foreach (KeyValuePair<ulong, int> player in message.Teams)
		{
			if (_teams.ContainsKey(player.Value) || !message.Points.TryGetValue(player.Key, out int points) || points <= 0)
			{
				continue;
			}

			TeamAt(player.Value).AddPoints(points, _awards);
		}
	}

	/// <summary>How long the level has run: known by its time limit, and without one it does not matter.</summary>
	private TimeSpan CarriedLevelTime(TimeSpan? nextLevel)
	{
		if (nextLevel == null)
		{
			return TimeSpan.Zero;
		}

		return TimeSpan.FromMinutes(Settings.LevelMinutes) - nextLevel.Value;
	}

	/// <summary>The message has the times of the target and the consolation. Another medal's is only known if the level has it.</summary>
	private double CarriedBonusTime(LevelScriptableObject level)
	{
		if (Settings.BonusMedal == LevelGoal)
		{
			return TargetTime;
		}

		return Settings.HuntTimeOf(Settings.BonusMedal, level, null);
	}

	private CommunityTeam TeamAt(int number)
	{
		if (!_teams.TryGetValue(number, out CommunityTeam team))
		{
			team = new CommunityTeam(number);
			_teams[number] = team;
		}

		return team;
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
		double medalTime = Settings.HuntTimeOf(medal, _level, _drawn);

		return medalTime > 0d && Reaches(time, medalTime);
	}

	private bool Reaches(double time, double medal)
	{
		return Settings.TiesCount ? time <= medal : time < medal;
	}

	/// <summary>
	///     A time driven on this level: on the board, and not the one left there from the level before.
	/// </summary>
	private bool IsFresh(LeaderboardItem entry)
	{
		if (entry.SteamID == 0 || entry.Time <= 0f)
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
