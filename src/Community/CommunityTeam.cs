namespace AuthorTimeHunting.Community;

/// <summary>One team's points in a multiplayer hunt, and when it reached them - the tie-break.</summary>
public class CommunityTeam
{
	public CommunityTeam(int number)
	{
		Number = number;
	}

	public int Number { get; }

	public int Points { get; private set; }

	/// <summary>When the team reached its points, as a count of awards in the hunt.</summary>
	public int PointsReachedAt { get; private set; }

	/// <summary><paramref name="award" /> counts the awards in the hunt, this one included.</summary>
	public void AddPoints(int points, int award)
	{
		Points += points;
		PointsReachedAt = award;
	}
}
