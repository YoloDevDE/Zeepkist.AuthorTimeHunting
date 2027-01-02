namespace AuthorTimeHunting.Trophies;

/// <summary>The order the trophies stand in, within their tier or all together.</summary>
public enum TrophySort
{
	/// <summary>The rarest tier first.</summary>
	Rarity,
	Name,

	/// <summary>The one earned last comes first.</summary>
	Newest,
	MostEarned,
}
