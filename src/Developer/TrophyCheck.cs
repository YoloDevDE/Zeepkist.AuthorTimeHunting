namespace AuthorTimeHunting.Developer;

/// <summary>One line of the Trophy Debug window: what is measured, how far it is, what it needs, and whether it is met.</summary>
public class TrophyCheck
{
	public TrophyCheck(string label, string value, string needed, bool met)
	{
		Label = label;
		Value = value;
		Needed = needed;
		Met = met;
	}

	public string Label { get; }

	public string Value { get; }

	public string Needed { get; }

	public bool Met { get; }
}
