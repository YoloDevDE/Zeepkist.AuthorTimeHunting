using System.Collections.Generic;
using UnityEngine;

namespace AuthorTimeHunting.Recap;

/// <summary>How one player of the lobby did over a whole multiplayer hunt.</summary>
public class LobbyStanding
{
	/// <summary>1 for the best. Players who are level share it, and so do the players of a team.</summary>
	public int Place { get; set; }

	public string Name { get; set; }

	/// <summary>The color the player chose for the chat.</summary>
	public Color32 NameColour { get; set; }

	public bool IsLocal { get; set; }

	/// <summary>The player's team, counted from 1, or 0 without teams.</summary>
	public int Team { get; set; }

	public int Medals { get; set; }

	/// <summary>The medals that were the first on their level, and the ones that came after someone else's.</summary>
	public int Firsts { get; set; }

	public int Snipes => Medals - Firsts;

	public int Finishes { get; set; }

	/// <summary>The player's points, or their team's.</summary>
	public int Points { get; set; }

	public List<LobbyTitle> Titles { get; } = [];

	public int CountOf(LobbyCount count)
	{
		return count switch
		{
			LobbyCount.Points => Points,
			LobbyCount.Firsts => Firsts,
			LobbyCount.Snipes => Snipes,
			LobbyCount.Finishes => Finishes,
			_ => Medals,
		};
	}
}
