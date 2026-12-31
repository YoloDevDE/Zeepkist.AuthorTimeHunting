using System.Collections.Generic;
using System.Linq;
using AuthorTimeHunting.Entities;
using AuthorTimeHunting.Recap;

namespace AuthorTimeHunting.Community;

/// <summary>What this player saw of the lobby over a multiplayer hunt: who was in it, who took each level first, and all finishes.</summary>
public class LobbyTally
{
	private readonly Dictionary<ulong, int> _finishes = new();

	/// <summary>Who took each of <see cref="_levels" /> first, or null for a level nobody took.</summary>
	private readonly List<LobbyRow> _firsts = [];

	/// <summary>The levels counted. One that came up twice is in it twice.</summary>
	private readonly List<Level> _levels = [];

	/// <summary>Everyone seen at a level's end, by Steam id, as they were seen last.</summary>
	private readonly Dictionary<ulong, LobbyRow> _players = new();

	public IReadOnlyCollection<LobbyRow> Players => _players.Values;

	/// <summary>Takes in the lobby at the end of a level. A level counted already only brings who has joined since.</summary>
	public void Note(Level level, IReadOnlyList<LobbyRow> lobby)
	{
		foreach (LobbyRow player in lobby)
		{
			_players[player.SteamId] = player;
		}

		if (IndexOf(level) >= 0)
		{
			return;
		}

		_levels.Add(level);
		_firsts.Add(lobby.FirstOrDefault(player => player.IsFirst));

		foreach (LobbyRow player in lobby)
		{
			_finishes[player.SteamId] = FinishesOf(player.SteamId) + player.Finishes;
		}
	}

	/// <summary>Who took the level first, or null when nobody did.</summary>
	public LobbyRow FirstOn(Level level)
	{
		int index = IndexOf(level);

		return index < 0 ? null : _firsts[index];
	}

	public int FinishesOf(ulong steamId)
	{
		return _finishes.TryGetValue(steamId, out int finishes) ? finishes : 0;
	}

	/// <summary>Two levels are equal by their UID, so the same level played again is only told apart by the object.</summary>
	private int IndexOf(Level level)
	{
		return _levels.FindIndex(counted => ReferenceEquals(counted, level));
	}
}
