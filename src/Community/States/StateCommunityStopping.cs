namespace AuthorTimeHunting.Community.States;

/// <summary>The hunt's last state: hands the server message and the leaderboard back to the lobby.</summary>
public class StateCommunityStopping(CommunityController controller) : CommunityState(controller)
{
	public override void Enter()
	{
		Community.Broadcast.Close();
		Community.Leaderboard.Close();
		Community.Broadcast.ResetPoints();
	}
}
