using AuthorTimeHunting.Gamemodes;

namespace AuthorTimeHunting.GameUi;

/// <summary>One time on the finish panel: yours, your best one before it, or a medal's, with how far you are off it.</summary>
public class FinishRow(FinishRowKind kind, double time, double gap)
{
	public FinishRowKind Kind { get; } = kind;

	public double Time { get; } = time;

	public double Gap { get; } = gap;

	/// <summary>The medal the time is of. Only a medal's row has one.</summary>
	public HuntMedal Medal { get; set; }

	/// <summary>Whether you reached the medal.</summary>
	public bool Reached { get; set; }

	/// <summary>Whether you were faster than the time.</summary>
	public bool Ahead => Reached || (Kind == FinishRowKind.Best && Gap < 0d);
}
