using UnityEngine;

namespace AuthorTimeHunting.Community;

/// <summary>One player on the Team Panel: who they are, the color of their name, and their times on the level.</summary>
public class TeamRow
{
	public ulong SteamId { get; set; }

	public string Name { get; set; }

	/// <summary>The color the player chose for the chat, as the game shows their name there.</summary>
	public Color32 NameColor { get; set; }

	public bool IsLocal { get; set; }

	/// <summary>The best time on the level being raced, or 0 for none.</summary>
	public float Best { get; set; }

	/// <summary>How long the attempt being driven has run, or 0 while not driving and in the finish.</summary>
	public float Running { get; set; }

	/// <summary>Whether they are in the finish and have not respawned yet.</summary>
	public bool Finished { get; set; }
}
