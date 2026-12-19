namespace AuthorTimeHunting.States.Community.States;

/// <summary>The clock ran out or the playlist ended. The result stays on the server message until the host stops.</summary>
public class StateCommunityOver(CommunityController controller) : CommunityState(controller)
{
	public override void Enter()
	{
		Community.Broadcast.Over();
	}
}
