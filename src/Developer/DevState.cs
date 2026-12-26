namespace AuthorTimeHunting.Developer;

/// <summary>What Devmode keeps between starts: whether it is on, and whether ATH plays a fresh profile.</summary>
public class DevState
{
	public bool DevMode { get; set; }

	/// <summary>
	///     ATH keeps its settings and progress in files of their own, as for a new user, from the next start on. The
	///     real ones stay untouched.
	/// </summary>
	public bool FreshProfile { get; set; }
}
