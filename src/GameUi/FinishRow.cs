using AuthorTimeHunting.Gamemodes;

namespace AuthorTimeHunting.GameUi;

/// <summary>One time on the finish panel: yours, or a medal's with how far you are off it.</summary>
public class FinishRow(HuntMedal? medal, double time, double gap)
{
	/// <summary>The medal the time is of, or null for your own.</summary>
	public HuntMedal? Medal { get; } = medal;

	public double Time { get; } = time;

	public double Gap { get; } = gap;
}
