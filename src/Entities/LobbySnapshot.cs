namespace AuthorTimeHunting.Entities;

/// <summary>The player's own part in a multiplayer hunt, as it is written to disk so a lost connection or a crash does not end it.</summary>
public class LobbySnapshot
{
	/// <summary>The lobby the hunt runs in.</summary>
	public string LobbyId { get; set; }

	/// <summary>What the history calls the hunt.</summary>
	public string Gamemode { get; set; }

	/// <summary>Null while the host's rules were not known.</summary>
	public string RuleCode { get; set; }

	/// <summary>The lobby's medals, and which of the hunt's levels it was on.</summary>
	public int TeamScore { get; set; }

	public int LevelNumber { get; set; }

	public RunSnapshot Run { get; set; }
}
