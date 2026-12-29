namespace AuthorTimeHunting.Community.States;

/// <summary>
///     The clock ran out or the playlist ended. The result stays on the server message until the host stops, the
///     leaderboard is the game's own again.
/// </summary>
public class StateCommunityOver(CommunityController controller) : CommunityState(controller)
{
	public override void Enter()
	{
		Community.Broadcast.Over();
		Community.Leaderboard.Close();
	}

	/// <summary>The hunt's points stand as its result until the lobby goes on to another level.</summary>
	public override void OnLevelLoaded(LevelScriptableObject loaded, int index)
	{
		if (CommunityController.IsSame(loaded, Community.Ctx.LevelUid, Community.Ctx.LevelName))
		{
			return;
		}

		Community.Broadcast.ResetPoints();
		Community.Broadcast.Forget();
	}
}
