using System;

namespace AuthorTimeHunting.Entities;

/// <summary>One trophy of the collection, as it is written to disk: how often runs earned it, and since when.</summary>
public class TrophyRecord
{
	public string Title { get; set; }

	/// <summary>How many runs earned it.</summary>
	public int Count { get; set; }

	/// <summary>How many of those the trophy collection has shown. Fewer than <see cref="Count" /> is news.</summary>
	public int Seen { get; set; }

	public DateTime FirstEarned { get; set; }

	public DateTime LastEarned { get; set; }
}
