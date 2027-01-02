namespace AuthorTimeHunting.Gamemodes;

/// <summary>What a level is played for that lacks the record medal the hunt is after. A rule code holds the number.</summary>
public enum WithoutRecord
{
	/// <summary>Its author time stands in.</summary>
	BeatAuthor,

	/// <summary>It is left out.</summary>
	SkipLevel,

	/// <summary>Any finish takes it, as the first one is the world record. Only for a hunt for world records.</summary>
	AnyTime,
}
