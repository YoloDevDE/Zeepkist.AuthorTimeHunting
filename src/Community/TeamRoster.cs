using System.Collections.Generic;
using System.Linq;
using AuthorTimeHunting.Gamemodes;
using UnityEngine;
using ZeepkistClient;
using Logger = AuthorTimeHunting.Util.Logger;

namespace AuthorTimeHunting.Community;

/// <summary>
///     Which team every player of a multiplayer hunt is on, numbered from 1. Players are spread by themselves, the
///     host can move them, and a private lobby's teams are closed once the hunt starts.
/// </summary>
public class TeamRoster
{
	private readonly Dictionary<ulong, int> _teams = new();

	/// <summary>The hunt runs in a private lobby: who is on no team now stays without one.</summary>
	private bool _closed;

	/// <summary>How many teams there are, 0 for as many as the players fill.</summary>
	private int _count = 1;

	/// <summary>How many players a team takes, 0 for any number.</summary>
	private int _size;

	/// <summary>Takes over the rules' teams. Other teams than before start empty.</summary>
	public void Use(RunSettings rules)
	{
		if (rules.Teams == _count && rules.TeamSize == _size)
		{
			return;
		}

		_count = rules.Teams;
		_size = rules.TeamSize;
		Clear();
	}

	/// <summary>No player is on a team, and everyone may join one.</summary>
	public void Clear()
	{
		_teams.Clear();
		_closed = false;
	}

	/// <summary>The hunt starts: everyone in the lobby gets a team, and a private lobby takes nobody after that.</summary>
	public void Start(RunSettings rules)
	{
		Use(rules);
		_closed = false;
		Fill();
		_closed = rules.Lobby == LobbyKind.Private;
		Logger.LogDebug($"TeamRoster: {_teams.Count} players on {_teams.Values.Distinct().Count()} teams, closed: {_closed}.");
	}

	/// <summary>
	///     A new host takes the hunt over with everyone on the team they had. In a private lobby with teams, who has
	///     none came too late and stays without one.
	/// </summary>
	public void CarryOn(RunSettings rules, Dictionary<ulong, int> teams)
	{
		Use(rules);
		Clear();

		foreach (KeyValuePair<ulong, int> player in teams)
		{
			_teams[player.Key] = player.Value;
		}

		_closed = rules.Lobby == LobbyKind.Private && teams.Count > 0;
		Fill();
		_closed = rules.Lobby == LobbyKind.Private;
	}

	/// <summary>Spreads the lobby over the teams anew, at random.</summary>
	public void Shuffle()
	{
		Clear();
		Fill();
	}

	/// <summary>The player's team, given to them now if they have none. 0 when there is no room: their times do not count.</summary>
	public int TeamOf(ulong steamId)
	{
		if (_teams.TryGetValue(steamId, out int team))
		{
			return team;
		}

		int open = _closed ? 0 : OpenTeam();

		if (open > 0)
		{
			_teams[steamId] = open;
		}

		return open;
	}

	/// <summary>Moves the player to the next team, full or not: the host has the last word.</summary>
	public void MoveOn(ulong steamId)
	{
		int teams = _count > 0 ? _count : Highest() + 1;

		_teams[steamId] = TeamOf(steamId) % teams + 1;
	}

	private void Fill()
	{
		foreach (ZeepkistNetworkPlayer player in ZeepkistNetwork.PlayerList.OrderBy(_ => Random.value))
		{
			TeamOf(player.SteamID);
		}
	}

	/// <summary>The smallest team with room, a new one when there may be more, or 0.</summary>
	private int OpenTeam()
	{
		int teams = _count > 0 ? _count : Highest();
		int smallest = Enumerable.Range(1, teams).Where(HasRoom).OrderBy(Players).FirstOrDefault();

		if (smallest > 0)
		{
			return smallest;
		}

		return _count > 0 ? 0 : teams + 1;
	}

	private bool HasRoom(int team)
	{
		return _size <= 0 || Players(team) < _size;
	}

	/// <summary>The team's players who are in the lobby. One who left keeps the team, but not the place on it.</summary>
	private int Players(int team)
	{
		return ZeepkistNetwork.PlayerList.Count(player => _teams.TryGetValue(player.SteamID, out int own) && own == team);
	}

	private int Highest()
	{
		return _teams.Values.DefaultIfEmpty(0).Max();
	}
}
