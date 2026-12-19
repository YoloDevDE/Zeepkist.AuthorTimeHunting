using AuthorTimeHunting.States.Master.StateMachine;

namespace AuthorTimeHunting.States.Master.States;

/// <summary>
///     The player is on the main menu. No hunt, ATH only waits for a start - and puts a run left behind by a quit or a
///     lost connection in front of the player, every time they come back here.
/// </summary>
public class StateMasterMainMenu(AthMasterController controller) : MasterState(controller)
{
	public override void Enter()
	{
		AthMaster.Services.ResumePrompt.Offer();
	}
}
