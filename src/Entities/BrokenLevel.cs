using System;

namespace AuthorTimeHunting.Entities;

/// <summary>A level that was written off as broken: which one, why and when.</summary>
public class BrokenLevel
{
	public string Uid { get; set; }
	public ulong WorkshopId { get; set; }
	public string Name { get; set; }
	public string Author { get; set; }

	/// <summary>Whether ATH wrote it off by itself, not a player.</summary>
	public bool Auto { get; set; }

	public string Reason { get; set; }

	/// <summary>When it was written off, in UTC.</summary>
	public DateTime At { get; set; }
}
