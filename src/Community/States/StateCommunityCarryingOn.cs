using ZeepSDK.Level;

namespace AuthorTimeHunting.Community.States;

/// <summary>The level a new host takes the hunt over on: it is raced on as it stands, not started again.</summary>
public class StateCommunityCarryingOn(CommunityController controller, CommunityHandover handover)
	: StateCommunityRacing(controller)
{
	public override void Enter()
	{
		Community.Ctx.CarryOnLevel(LevelApi.CurrentLevel, handover);
		Community.Leaderboard.NewLevel();
		Community.Lineup.Prepare();
		Community.Broadcast.Refresh(Community.Lineup.Upcoming());
	}
}
