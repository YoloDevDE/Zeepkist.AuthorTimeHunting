using System;
using System.Collections.Generic;
using System.Linq;
using AuthorTimeHunting.Entities;
using AuthorTimeHunting.Gamemodes;
using AuthorTimeHunting.Util;
using ZeepkistClient;
using ZeepkistNetworking;

namespace AuthorTimeHunting.States.Community;

/// <summary>
///     The state of a Community Medal Hunt: its clock, the level being raced with its target time, and every
///     player's medals. The clock only runs while a level is raced, like a singleplayer hunt's.
/// </summary>
public class CommunityCtx
{
	/// <summary>Who took the medal on the level being raced.</summary>
	private readonly HashSet<ulong> _medalists = [];

	/// <summary>Every player's score, by Steam id.</summary>
	private readonly Dictionary<ulong, CommunityScore> _scores = new();

	private TimeSpan _banked;

	private TimeSpan _levelStartedAt;

	private DateTime? _runningSince;

	/// <summary>The leaderboard as the level started: a time already on it belongs to the level before.</summary>
	private Dictionary<ulong, float> _staleTimes = new();

	public CommunityCtx(CommunitySettings settings)
	{
		Settings = settings;
	}

	public CommunitySettings Settings { get; }

	/// <summary>Where the level being raced sits in the lobby's playlist.</summary>
	public int PlaylistIndex { get; set; }

	/// <summary>How many levels the hunt has started.</summary>
	public int LevelCount { get; private set; }

	public string LevelName { get; private set; }

	/// <summary>What the goal medal takes on the level being raced, in seconds.</summary>
	public double TargetTime { get; private set; }

	/// <summary>The goal the level is hunted for. A level the pool knows no time for falls back to its author time.</summary>
	public HuntMedal LevelGoal { get; private set; }

	/// <summary>When the snipe window closes, on the hunt's clock. Null while nobody has the medal yet.</summary>
	public TimeSpan? SnipeEndsAt { get; set; }

	/// <summary>The host stopped the clock. The lobby races on, but no time passes and no level runs out.</summary>
	public bool Paused { get; set; }

	public int TeamScore => _scores.Values.Sum(score => score.Medals);

	public int LevelMedalists => _medalists.Count;

	public TimeSpan Played => _banked + (_runningSince == null ? TimeSpan.Zero : DateTime.UtcNow - _runningSince.Value);

	public TimeSpan Remaining => TimeSpan.FromMilliseconds(Settings.DurationMs) - Played;

	public TimeSpan LevelPlayed => Played - _levelStartedAt;

	public TimeSpan LevelRemaining => TimeSpan.FromMinutes(Settings.LevelMinutes) - LevelPlayed;

	public TimeSpan? SnipeRemaining => SnipeEndsAt == null ? null : SnipeEndsAt.Value - Played;

	public bool IsTimeOver => Remaining <= TimeSpan.Zero;

	/// <summary>The player with the most medals; on a tie, whoever got there first. Null before anyone has one.</summary>
	public CommunityScore Winner => _scores.Values.Where(score => score.Medals > 0).OrderByDescending(score => score.Medals)
		.ThenBy(score => score.LastMedalAt).FirstOrDefault();

	/// <summary>Runs the clock while <paramref name="racing" />, holds it otherwise.</summary>
	public void FollowRace(bool racing)
	{
		if (racing && _runningSince == null)
		{
			_runningSince = DateTime.UtcNow;
			return;
		}

		if (racing || _runningSince == null)
		{
			return;
		}

		_banked += DateTime.UtcNow - _runningSince.Value;
		_runningSince = null;
	}

	/// <summary>Gives back the time the level being raced took, as if it had never run.</summary>
	public void RefundLevel()
	{
		FollowRace(false);
		_banked = _levelStartedAt;
	}

	/// <summary><paramref name="drawn" /> is what the level pool knew of the level, or null.</summary>
	public void StartLevel(LevelScriptableObject level, LevelItem drawn)
	{
		LevelCount++;
		LevelName = level.Name;
		LevelGoal = Settings.Goal;
		TargetTime = RunSettings.TimeOf(Settings.Goal, level, drawn);
		SnipeEndsAt = null;
		_levelStartedAt = Played;
		_medalists.Clear();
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

	/// <summary>Scores every player who has driven under the target time since the last look, and returns them.</summary>
	public List<CommunityScore> TakeMedals()
	{
		List<CommunityScore> taken = [];

		foreach (LeaderboardItem entry in Leaderboard())
		{
			if (!IsNewMedal(entry))
			{
				continue;
			}

			_medalists.Add(entry.SteamID);
			CommunityScore score = ScoreOf(entry);
			score.AddMedal();
			taken.Add(score);
		}

		return taken;
	}

	private static List<LeaderboardItem> Leaderboard()
	{
		return ZeepkistNetwork.Leaderboard ?? [];
	}

	private bool IsNewMedal(LeaderboardItem entry)
	{
		if (entry.SteamID == 0 || entry.Time <= 0f || entry.Time > TargetTime || _medalists.Contains(entry.SteamID))
		{
			return false;
		}

		return !_staleTimes.TryGetValue(entry.SteamID, out float stale) || stale != entry.Time;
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
