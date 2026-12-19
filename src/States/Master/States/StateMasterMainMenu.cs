using AuthorTimeHunting.States.Master.StateMachine;

namespace AuthorTimeHunting.States.Master.States;

/// <summary>
///     The player is on the main menu. No hunt, ATH only waits for a start - and puts a run left behind by a quit or a
///     lost connection in front of the player, once.
/// </summary>
public class StateMasterMainMenu(AthMasterController controller) : MasterState(controller)
{
	public override void Enter()
	{
		if (!AthMaster.Services.Snapshots.TakeOffer())
		{
			return;
		}

		AthMaster.Services.Menu.ShowPlay();
	}
}
