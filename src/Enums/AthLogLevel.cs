namespace AuthorTimeHunting.Enums;

/// <summary>How much ATH writes into the BepInEx log: the picked level and every one after it.</summary>
public enum AthLogLevel
{
	Debug,
	Info,
	Warning,
	Error,

	/// <summary>What ends a hunt or keeps it from starting.</summary>
	Fatal,
}
