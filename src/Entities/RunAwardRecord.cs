namespace AuthorTimeHunting.Entities;

/// <summary>One highlight of a stored run, as it was written out when the run ended.</summary>
public class RunAwardRecord
{
	public string Title { get; set; }
	public string Value { get; set; }
	public string Caption { get; set; }
	public string Detail { get; set; }
	public string LevelUid { get; set; }

	/// <summary>The card's color as RRGGBBAA.</summary>
	public string Colour { get; set; }
}
