using System;

namespace AuthorTimeHunting.Menu;

/// <summary>What Adjust UI's made-up hunt pretends is happening, so the HUD shows and sounds how it does then.</summary>
[Flags]
public enum HudSimulation
{
	None = 0,
	LowTime = 1,
	SkipEndsRun = 2,
	LastMinute = 4,
	LastTenSeconds = 8,
	Overtime = 16,
	Break = 32,
	GoldTaken = 64,
	AuthorTaken = 128,
	HalfTime = 256,
	Snipe = 512,
}
