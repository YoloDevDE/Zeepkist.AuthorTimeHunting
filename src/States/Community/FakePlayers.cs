using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using ZeepkistNetworking;
using Random = UnityEngine.Random;

namespace AuthorTimeHunting.States.Community;

/// <summary>
///     Made-up players for testing a Community Medal Hunt alone, from the Debug Panel. The hunt reads their times like
///     the lobby's, so they take medals and show on the server message and the Team Panel. The server never hears of
///     them.
/// </summary>
public class FakePlayers
{
	/// <summary>Far below any real Steam id, so no fake is ever taken for a real account.</summary>
	private const ulong _firstSteamId = 1000;

	private readonly Dictionary<ulong, Color> _colors = new();

	private readonly List<LeaderboardItem> _players = [];

	public IReadOnlyList<LeaderboardItem> Players => _players;

	/// <summary>A fake drove a time: the hunt looks at the leaderboard again.</summary>
	public event Action Changed;

	public bool Has(ulong steamId)
	{
		return _colors.ContainsKey(steamId);
	}

	public Color ColorOf(ulong steamId)
	{
		return _colors[steamId];
	}

	public void Add()
	{
		ulong steamId = _firstSteamId + (ulong)_players.Count;

		_players.Add(new LeaderboardItem { SteamID = steamId, Username = $"Bot {_players.Count + 1}", Time = 0f });
		_colors[steamId] = Color.HSVToRGB(Random.value, 0.6f, 1f);
		Changed?.Invoke();
	}

	/// <summary>A fake drives a time somewhat over or under <paramref name="target" />. A slower one than its best does not count.</summary>
	public void Drive(double target)
	{
		Finish(Pick(_ => true), (float)(target * Random.Range(0.97f, 1.2f)));
	}

	/// <summary>A fake without the medal yet drives just under <paramref name="target" />.</summary>
	public void TakeMedal(double target)
	{
		Finish(Pick(player => player.Time <= 0f || player.Time >= target), (float)(target * Random.Range(0.9f, 0.999f)));
	}

	/// <summary>A new level: nobody has a time on it yet.</summary>
	public void ClearTimes()
	{
		for (int index = 0; index < _players.Count; index++)
		{
			_players[index] = WithTime(_players[index], 0f);
		}
	}

	public void Clear()
	{
		_players.Clear();
		_colors.Clear();
		Changed?.Invoke();
	}

	/// <summary>The leaderboard holds copies, so a new time is a new entry.</summary>
	private static LeaderboardItem WithTime(LeaderboardItem player, float time)
	{
		player.Time = time;

		return player;
	}

	/// <summary>Where a fake that <paramref name="fits" /> sits, picked at random; a new fake when none does.</summary>
	private int Pick(Func<LeaderboardItem, bool> fits)
	{
		List<int> candidates = Enumerable.Range(0, _players.Count).Where(index => fits(_players[index])).ToList();

		if (candidates.Count > 0)
		{
			return candidates[Random.Range(0, candidates.Count)];
		}

		Add();

		return _players.Count - 1;
	}

	private void Finish(int index, float time)
	{
		LeaderboardItem player = _players[index];

		if (player.Time > 0f && player.Time <= time)
		{
			return;
		}

		_players[index] = WithTime(player, time);
		Changed?.Invoke();
	}
}
