namespace AuthorTimeHunting.Gamemodes;

/// <summary>
///     A medal a hunt can be after. The world record counts as one. Saved runs store it as a number, so a new medal
///     goes at the end.
/// </summary>
public enum HuntMedal
{
	Gold,
	Author,
	Expert,
	Apex,
	WorldRecord,
	Silver,
	Bronze
}
