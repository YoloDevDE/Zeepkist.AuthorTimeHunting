using System;
using Newtonsoft.Json;

namespace AuthorTimeHunting.Trophies;

/// <summary>One trophy of the collection, as it is written to disk: how often runs earned it, and since when.</summary>
public class TrophyRecord
{
	public string Title { get; set; }

	/// <summary>How many runs earned it.</summary>
	public int Count { get; set; }

	/// <summary>How many of those the trophy collection has shown.</summary>
	public int Seen { get; set; }

	/// <summary>Whether the trophy collection has never shown it. A trophy earned once more is not news.</summary>
	[JsonIgnore]
	public bool IsNew => Seen == 0;

	public DateTime FirstEarned { get; set; }

	public DateTime LastEarned { get; set; }
}
