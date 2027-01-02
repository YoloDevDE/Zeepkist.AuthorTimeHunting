using System.Threading.Tasks;
using AuthorTimeHunting.States.Ath.StateMachine;

namespace AuthorTimeHunting.States.Ath.States;

public class StateAthLevelSummary(AthController controller) : AthState(controller)
{
	public override void Enter()
	{
		AthController.Services.LevelSummary.Show(AthController);
		AthController.Services.ReplaySaves.Flush();
		_ = LearnNextAsync();

		Controller.TransitionTo(new StateAthPreparingLevel(AthController));
	}

	/// <summary>A next level put on the playlist by hand gets its medals from GTR while the summary shows.</summary>
	private async Task LearnNextAsync()
	{
		await AthController.RandomLevels.LearnAsync(AthController.Next()?.LevelUid);
		AthController.Services.LevelSummary.RefreshNext();
	}
}
