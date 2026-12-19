namespace AuthorTimeHunting.Entities;

/// <summary>One label/value line of a stored run's report, as it was written out when the run ended.</summary>
public class ReportRowRecord
{
	public string Label { get; set; }
	public string Value { get; set; }

	/// <summary>The value's color as RRGGBBAA.</summary>
	public string Colour { get; set; }
}
