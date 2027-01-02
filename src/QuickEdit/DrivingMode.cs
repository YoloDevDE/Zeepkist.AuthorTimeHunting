namespace AuthorTimeHunting.QuickEdit;

/// <summary>What a HUD window does while an attempt is being driven.</summary>
public enum DrivingMode
{
	DoNothing,

	/// <summary>It tucks away what matters less.</summary>
	Compact,

	/// <summary>It fades out. Its place stays free, so nothing moves.</summary>
	Hide,
}
