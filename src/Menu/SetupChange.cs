namespace AuthorTimeHunting.Menu;

/// <summary>A rule of the setup that differs from the preset it started from, in words.</summary>
public readonly struct SetupChange
{
	public SetupChange(string label, string now, string before)
	{
		Label = label;
		Now = now;
		Before = before;
	}

	public string Label { get; }

	public string Now { get; }

	/// <summary>What the preset has.</summary>
	public string Before { get; }
}
