namespace AuthorTimeHunting.Developer;

/// <summary>What Devmode and the test builds keep between starts.</summary>
public class DevState
{
	public bool DevMode { get; set; }

	/// <summary>
	///     ATH keeps its settings and progress in files of their own, as for a new user, from the next start on. The
	///     real ones stay untouched.
	/// </summary>
	public bool FreshProfile { get; set; }

	/// <summary>Hunt Debug is there, folded after a start.</summary>
	public bool ShowHuntDebug { get; set; }

	/// <summary>The game ignores every controller.</summary>
	public bool LockControls { get; set; }

	/// <summary>How many attempts a level of a test hunt gives, or 0 for the gamemode's own rule.</summary>
	public int TestAttempts { get; set; }
}
