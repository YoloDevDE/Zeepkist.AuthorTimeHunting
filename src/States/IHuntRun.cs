using AuthorTimeHunting.Entities;
using AuthorTimeHunting.Recap;
using AuthorTimeHunting.RunBar;
using AuthorTimeHunting.Start;
using AuthorTimeHunting.States.Ath;

namespace AuthorTimeHunting.States;

/// <summary>
///     What the race timer, the run's HUD, Level Summary and Recap read of a hunt: a singleplayer run, or a player in a lobby
///     hunt.
/// </summary>
public interface IHuntRun
{
	AthCtx Ctx { get; }

	/// <summary>Whether the player is driving one of the hunt's levels right now.</summary>
	bool IsDriving { get; }

	/// <summary>What the hunt's level pool knew of the level, or null.</summary>
	LevelItem Drawn(string levelUid);

	/// <summary>What the Hunt Bar, the Level Card and the pause menu show of the hunt right now.</summary>
	RunHudView Hud();

	/// <summary>What the Level Summary shows of the level just over, or null without one.</summary>
	LevelSummaryView Summary();

	/// <summary>The level up next, or null while it is not known.</summary>
	NextLevelView Next();

	/// <summary>Moves on to the next level, at the Skip button's price.</summary>
	void SkipLevel();

	/// <summary>Pauses the hunt's clock, or lets it run again.</summary>
	void TogglePause();

	/// <summary>The full report in the menu, in place of the recap over the race.</summary>
	void ShowReport();
}
