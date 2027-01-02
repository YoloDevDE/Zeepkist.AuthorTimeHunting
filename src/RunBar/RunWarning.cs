namespace AuthorTimeHunting.RunBar;

/// <summary>How close the run is to its end, which picks the Warning Frame's color.</summary>
public enum RunWarning
{
	None,
	ShortTime,
	EndsRun,
	FinalSeconds,
	Overtime,
	Snipe,
}
