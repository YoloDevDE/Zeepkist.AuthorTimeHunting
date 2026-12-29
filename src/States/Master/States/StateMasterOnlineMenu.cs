using AuthorTimeHunting.States.Master.StateMachine;

namespace AuthorTimeHunting.States.Master.States;

/// <summary>The player is in the online menu without a lobby. No hunt, ATH only waits for a start.</summary>
public class StateMasterOnlineMenu(AthMasterController controller) : MasterState(controller)
{
	public override void Enter()
	{
		EndTimedOutRun();
	}
}
