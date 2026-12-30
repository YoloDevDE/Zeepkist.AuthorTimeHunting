namespace AuthorTimeHunting.Duel;

/// <summary>A connection that ended: whose it was and why. Any reason that is no <see cref="DuelEnd" /> is a lost connection.</summary>
public class DuelHangUp(ulong from, DuelEnd reason)
{
	public ulong From { get; } = from;

	public DuelEnd Reason { get; } = reason;
}
