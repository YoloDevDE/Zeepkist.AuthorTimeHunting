namespace AuthorTimeHunting.Duel;

/// <summary>How far a player in a duel lobby is with the invitation.</summary>
public enum DuelGuestState
{
	/// <summary>Their ATH has not answered yet.</summary>
	Connecting,

	/// <summary>They see the invitation and have not decided.</summary>
	Reading,

	/// <summary>They want to play, the host can start with them.</summary>
	Ready,

	/// <summary>They are in a hunt of their own.</summary>
	Busy,

	OtherVersion,

	NoAth,
}
