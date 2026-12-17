using AuthorTimeHunting.States.Ath.StateMachine;
using AuthorTimeHunting.Util;

namespace AuthorTimeHunting.States.Ath.States;

/// <summary>
///     The run came to its end. It is saved and recapped, but the hunt stays: the Run Bar keeps its zero, with
///     the recap, a restart and the end of the hunt held out under it until one of them is chosen.
/// </summary>
public class StateAthRunOver(AthController controller, bool holdRecap) : AthState(controller)
{
	public override void Enter()
	{
		AthCtx ctx = AthController.Ctx;

		ctx.CurrentLevel?.Stop();
		ctx.IsOver = true;

		AthController.Services.LevelSummary.Hide();
		AthController.Services.Recovery.Hide();

		RunArchive.Save(AthController);
		AthController.Services.Sounds.RunOver();
		Logger.LogInfo("StateAthRunOver: The run is over, the hunt waits for a restart or an end.");

		if (holdRecap)
		{
			FrogNotification.Info("<b>Run over!</b><br>Respawn for your recap.", 12f);
			return;
		}

		FrogNotification.Info("<b>Run over!</b><br>Restart or end the hunt from the Run Bar.", 6f);
		AthController.ShowRecap();
	}

	/// <summary>Every respawn brings the recap back, which is what the Race Timer promises.</summary>
	public override void OnPlayerSpawned()
	{
		AthController.ShowRecap();
	}
}
