using System.Collections.Generic;

namespace AuthorTimeHunting.Entities;

/// <summary>One trophy of a stored run, as it was written out when the run ended.</summary>
public class RunAwardRecord
{
	public string Title { get; set; }
	public string Value { get; set; }
	public string Caption { get; set; }
	public string Detail { get; set; }

	/// <summary>The one level of a trophy saved before a trophy could have several. Read, no longer written.</summary>
	public string LevelUid { get; set; }

	public List<string> LevelUids { get; set; }

	public bool Fun { get; set; }

	/// <summary>The card's color as RRGGBBAA.</summary>
	public string Colour { get; set; }
}
