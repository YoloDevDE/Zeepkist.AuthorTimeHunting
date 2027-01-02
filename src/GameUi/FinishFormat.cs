namespace AuthorTimeHunting.GameUi;

/// <summary>The ways the finish panel can write how far off a medal you are.</summary>
public enum FinishFormat
{
	/// <summary>The medal's time and the gap: 00:42.345 (+1.234).</summary>
	TimesAndGaps,

	/// <summary>Only the gap: +01.234.</summary>
	ShortGaps,

	/// <summary>Only the gap, without a leading zero: + 1.234.</summary>
	SpacedGaps,
}
