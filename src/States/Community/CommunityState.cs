namespace AuthorTimeHunting.States.Community;

/// <summary>
///     A state of a Community Medal Hunt with one overridable method per game event, forwarded by
///     <see cref="CommunityController" />.
/// </summary>
public abstract class CommunityState : StateBase
{
	protected CommunityState(CommunityController controller) : base(controller)
	{
		Community = controller;
	}

	public CommunityController Community { get; }

	public virtual void OnRoundStarted()
	{
	}

	public virtual void OnLeaderboardUpdated()
	{
	}
}
