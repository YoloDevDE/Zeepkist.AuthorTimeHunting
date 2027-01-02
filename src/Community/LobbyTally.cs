using System.Collections.Generic;
using System.Linq;
using AuthorTimeHunting.Entities;
using AuthorTimeHunting.Recap;

namespace AuthorTimeHunting.Community;

/// <summary>What this player saw of the lobby over a multiplayer hunt: who was in it, who took each level first, and all finishes.</summary>
public class LobbyTally
{
	private readonly Dictionary<ulong, int> _finishes = new();

	/// <summary>
	///     The levels counted and who took each first, or null for one nobody took. One that came up twice is in it twice:
	///     two levels are equal by their UID, so they are only told apart by the object.
	/// </summary>
	private readonly List<(Level Level, LobbyRow First)> _firsts = [];

	/// <summary>Everyone seen at a level's end, by Steam id, as they were seen last.</summary>
	private readonly Dictionary<ulong, LobbyRow> _players = new();

	public IReadOnlyCollection<LobbyRow> Players => _players.Values;

	public int FinishesOf(ulong steamId)
	{
		return _finishes.TryGetValue(steamId, out int finishes) ? finishes : 0;
	}

	/// <summary>Who took the level first, or null when nobody did.</summary>
	public LobbyRow FirstOn(Level level)
	{
		return _firsts.Find(counted => ReferenceEquals(counted.Level, level)).First;
	}

	/// <summary>Takes in the lobby at the end of a level. A level counted already only brings who has joined since.</summary>
	public void Note(Level level, IReadOnlyList<LobbyRow> lobby)
	{
		foreach (LobbyRow player in lobby)
		{
			_players[player.SteamId] = player;
		}

		if (_firsts.Exists(counted => ReferenceEquals(counted.Level, level)))
		{
			return;
		}

		_firsts.Add((level, lobby.FirstOrDefault(player => player.IsFirst)));

		foreach (LobbyRow player in lobby)
		{
			_finishes[player.SteamId] = FinishesOf(player.SteamId) + player.Finishes;
		}
	}
}
