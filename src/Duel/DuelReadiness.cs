namespace AuthorTimeHunting.Duel;

/// <summary>How far a player is in the ready check before a duel's hunts start.</summary>
public enum DuelReadiness
{
	/// <summary>Reading, or the first level is still being downloaded.</summary>
	NotReady,

	Ready,

	/// <summary>The countdown is on or over, which starts it for everyone else too.</summary>
	Starting
}
