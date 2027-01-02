namespace AuthorTimeHunting.Hud;

/// <summary>How the HUD looks right now: as the race has it, or as the Simulate window wants to see it.</summary>
public enum HudLook
{
	Standing,

	/// <summary>Every element does what its While Driving setting says.</summary>
	Driving,

	/// <summary>Every element is compact, whatever its setting says.</summary>
	Compact,

	/// <summary>Everything that can slide out of the Hunt Bar is out.</summary>
	AllOut,
}
