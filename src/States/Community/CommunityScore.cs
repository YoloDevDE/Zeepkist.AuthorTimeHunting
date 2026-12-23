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
