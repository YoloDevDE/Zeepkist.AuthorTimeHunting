namespace AuthorTimeHunting.Community;

/// <summary>What a line the player types into the chat does to the level being raced.</summary>
public enum TypedSkip
{
	/// <summary>Nothing.</summary>
	None,

	/// <summary>A vote to skip it.</summary>
	Vote,

	/// <summary>The host's own skip to the next level.</summary>
	Force,

	/// <summary>Another skip command: to a level by its number, or a change to how the lobby votes.</summary>
	Other,
}
