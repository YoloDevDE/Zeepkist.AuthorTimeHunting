namespace AuthorTimeHunting.Gamemodes;

/// <summary>What each place among a level's medals scores when teams or players hunt against each other.</summary>
public enum PointTable
{
	/// <summary>10, 8, 6, 5, 4, 3, 2, then 1 for every place after.</summary>
	Fixed,

	/// <summary>As many points for the first as the level has medals, one less for each place after.</summary>
	ByCount,
}
