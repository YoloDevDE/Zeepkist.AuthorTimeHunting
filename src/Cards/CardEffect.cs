namespace AuthorTimeHunting.Cards;

/// <summary>What a card does to a hunt. <see cref="CardEffects" /> turns it into rules.</summary>
public enum CardEffect
{
	EasierTarget,
	HarderTarget,
	ShortLevels,
	LongLevels,
	PopularLevels,
	DesertedLevels,
	MoreTime,
	LessTime,
	RandomTargets,
	FewAttempts,
	NoPause,
	ClearBadCards,
	ExtraLife,
	DoubleCards,
	RandomRespawns,
	LoseLife,
}
