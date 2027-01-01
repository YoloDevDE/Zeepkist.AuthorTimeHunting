using AuthorTimeHunting.Commands;
using AuthorTimeHunting.States.Ath.StateMachine;
using AuthorTimeHunting.Util;

namespace AuthorTimeHunting.States.Ath.States;

/// <summary>
///     The run came to its end. It is saved and recapped at once, the car on the track or not, but the hunt stays:
///     the Hunt Bar keeps its zero, with the recap, a restart and the end of the hunt held out under it until one of
///     them is chosen, or its clock has counted down and the hunt closes by itself. The recap stays open.
/// </summary>
public class StateAthRunOver(AthController controller) : AthState(controller)
{
	public override void Enter()
	{
		AthCtx ctx = AthController.Ctx;

		ctx.CurrentLevel?.Stop();
		ctx.IsOver = true;
		ctx.StartClosing();

		AthController.Services.LevelSummary.Hide();
		AthController.Services.Recovery.Hide();

		RunArchive.Save(AthController);
		AthController.Services.Sounds.RunOver();
		Logger.LogInfo("StateAthRunOver: The run is over, the hunt waits for a restart or an end.");
		AthController.ShowRecap();
	}

	public override void Update()
	{
		if (!AthController.Ctx.IsClosed)
		{
			return;
		}

		Logger.LogInfo("StateAthRunOver: The hunt closes by itself.");
		AthRequests.Stop();
	}

	/// <summary>Every respawn brings the recap back, which is what the Race Timer promises.</summary>
	public override void OnPlayerSpawned()
	{
		AthController.Services.Duel.Reveal();
		AthController.ShowRecap();
	}

	/// <summary>Going into photo mode instead of respawning brings it too.</summary>
	public override void OnPhotoModeEntered()
	{
		AthController.Services.Duel.Reveal();
		AthController.ShowRecap();
	}
}
