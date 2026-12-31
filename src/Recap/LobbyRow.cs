using System;
using System.Collections.Generic;
using AuthorTimeHunting.Gamemodes;
using UnityEngine;

namespace AuthorTimeHunting.Recap;

/// <summary>How one player of the lobby did on the level that just ended.</summary>
public class LobbyRow
{
	public ulong SteamId { get; set; }

	public string Name { get; set; }

	/// <summary>The color the player chose for the chat.</summary>
	public Color32 NameColour { get; set; }

	public bool IsLocal { get; set; }

	/// <summary>The best time on the level in seconds, or 0 for none, and the medal it earns.</summary>
	public float Best { get; set; }

	public HuntMedal? Medal { get; set; }

	public bool HasTarget { get; set; }

	/// <summary>Whether the player was the first with the target.</summary>
	public bool IsFirst { get; set; }

	/// <summary>What the snipe window had left as the player took the target, or null for no snipe.</summary>
	public TimeSpan? SnipeLeft { get; set; }

	public int Finishes { get; set; }

	/// <summary>What the level scored the player.</summary>
	public int Points { get; set; }

	public List<LobbyTitle> Titles { get; } = [];
}
