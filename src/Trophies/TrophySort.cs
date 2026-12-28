namespace AuthorTimeHunting.Trophies;

/// <summary>The order the trophy collection stands in.</summary>
public enum TrophySort
{
	/// <summary>Tier by tier, the rarest first, each under its name.</summary>
	Rarity,
	Name,

	/// <summary>The one earned last comes first.</summary>
	Newest,
	MostEarned
}
