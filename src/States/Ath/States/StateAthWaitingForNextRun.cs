using AuthorTimeHunting.Service;
using AuthorTimeHunting.States.Ath.StateMachine;
using AuthorTimeHunting.Util;

namespace AuthorTimeHunting.States.Ath.States;

public class StateAthWaitingForNextRun(AthPlayingController phase) : AthState(phase, phase.Ath)
{
	public override void Enter()
	{
		AthController.Ctx.ResetRetries();
	}

	public override void OnRoundEnded()
	{
		phase.Skip();
	}

	public override void OnRoundStarted()
	{
		Controller.TransitionTo(new StateAthWaitingForFinish(phase));
	}

	/// <summary>
	///     A respawn in overtime is the end of the run - the last attempt was the last chance. One after the level's last
	///     attempt loses the level.
	/// </summary>
	public override void OnPlayerSpawned()
	{
		if (AthController.Ctx.Overtime)
		{
			phase.RunOut();
			return;
		}

		if (!AthController.Ctx.OnLastAttempt)
		{
			return;
		}

		Controller.TransitionTo(new StateAthLevelLost(phase));
	}

	public override void OnPhotoModeEntered()
	{
		if (AthController.Ctx.IsPaused)
		{
			Logger.LogDebug("StateAthWaitingForNextRun: Photo mode entered for a break, the clock stays paused.");
			return;
		}

		if (!GameStateObserver.IsRacing)
		{
			Logger.LogDebug(
				"StateAthWaitingForNextRun: Photo mode entered outside a running race, keeping the clock paused.");
			return;
		}

		if (AthController.Ctx.Overtime)
		{
			Logger.LogInfo("StateAthWaitingForNextRun: Photo mode entered in overtime, the run is over.");
			phase.RunOut();
			return;
		}

		if (AthController.Ctx.OnLastAttempt)
		{
			Logger.LogInfo("StateAthWaitingForNextRun: Photo mode entered after the last attempt, the level is lost.");
			Controller.TransitionTo(new StateAthLevelLost(phase));
			return;
		}

		OnRoundStarted();
	}
}
