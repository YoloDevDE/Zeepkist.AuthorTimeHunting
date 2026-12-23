using System;

namespace AuthorTimeHunting.States.Community;

/// <summary>One player's medals in a Community Medal Hunt, and when the last one came - the tie-break.</summary>
public class CommunityScore
{
	public CommunityScore(ulong steamId, string name)
	{
		SteamId = steamId;
		Name = name;
	}

	public ulong SteamId { get; }

	public string Name { get; set; }

	public int Medals { get; private set; }

	/// <summary>The medals that were the first on their level.</summary>
	public int Firsts { get; private set; }

	/// <summary>The medals that came after someone else already had the level.</summary>
	public int Snipes => Medals - Firsts;

	public DateTime LastMedalAt { get; private set; }

	/// <summary>Free4All only: what the player's places on the levels scored.</summary>
	public int Points { get; private set; }

	/// <summary>When the player reached their points, as a count of awards in the hunt - the tie-break.</summary>
	public int PointsReachedAt { get; private set; }

	/// <summary><paramref name="award" /> counts the awards in the hunt, this one included.</summary>
	public void AddPoints(int points, int award)
	{
		Points += points;
		PointsReachedAt = award;
	}

	public void AddMedal(bool first)
	{
		Medals++;
		LastMedalAt = DateTime.UtcNow;

		if (first)
		{
			Firsts++;
		}
	}
}
