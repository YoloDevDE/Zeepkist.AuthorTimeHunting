using AuthorTimeHunting.States.Ath.StateMachine;

namespace AuthorTimeHunting.States.Ath.States;

public class StateAthLevelSummary(AthController controller) : AthState(controller)
{
	public override void Enter()
	{
		AthController.Services.LevelSummary.Show(AthController);
		AthController.Services.ReplaySaves.Flush();

		Controller.TransitionTo(new StateAthPreparingLevel(AthController));
	}
}
