using AuthorTimeHunting.History;

namespace AuthorTimeHunting.Recap;

/// <summary>A level of a multiplayer hunt on the lobby's recap, and who took it first.</summary>
public class LobbyRecapLevel(LevelRow level, LobbyRow first)
{
	public LevelRow Level { get; } = level;

	/// <summary>Who took it first, or null when nobody did or the level was written off.</summary>
	public LobbyRow First { get; } = level.IsBroken ? null : first;
}
