using AuthorTimeHunting.Entities;
using AuthorTimeHunting.Service;
using AuthorTimeHunting.States.Ath.StateMachine;
using AuthorTimeHunting.Util;
using ZeepkistClient;
using ZeepkistNetworking;

namespace AuthorTimeHunting.States.Ath.States;

/// <summary>
///     The level is being driven; the clock runs here and nowhere else. Only a finish with every
///     checkpoint passed ends the state - anything short of that keeps the clock running. When the clock runs
///     out mid-attempt the attempt goes into overtime: an author time still counts, anything else ends the run.
/// </summary>
public class StateAthWaitingForFinish(AthPlayingController phase) : AthState(phase, phase.Ath)
{
	public override void Enter()
	{
		BeginAttempt();

		if (!AthController.Ctx.IsPaused)
		{
			AthController.Ctx.CurrentLevel.ResumeTiming();
		}

		Update();
	}

	public override void Exit()
	{
		AthController.Ctx.CurrentLevel.PauseTiming();
	}

	public override void OnRoundEnded()
	{
		phase.Skip();
	}

	public override void OnCrossedFinishLine(float time)
	{
		if (!GameStateObserver.AllCheckpointsPassed)
		{
			Logger.LogInfo(
				"StateAthWaitingForFinish: Finish crossed without every checkpoint, the level keeps running.");
			FrogNotification.Warn("Checkpoint missed - that run does not count");

			return;
		}

		ZeepkistNetworkPlayer networkPlayer = ZeepkistNetwork.LocalPlayer;
		PlayerBase.Result currentResult = networkPlayer?.CurrentResult;
		Level currentLevel = AthController.Ctx.CurrentLevel;

		if (currentResult == null)
		{
			Controller.TransitionTo(new StateAthWaitingForNextRun(phase));
			return;
		}

		LevelStatus previousStatus = currentLevel.Status;

		currentLevel.RecordRun(currentResult.Time);
		LevelStatus runMedalStatus = currentLevel.MedalFor(currentResult.Time);

		AthController.Ctx.LastRunTime = currentResult.Time;
		AthController.Ctx.LastRunMedalStatus = runMedalStatus;
		AthController.Ctx.LastRunMedalWasNew = GetMedalRank(runMedalStatus) > GetMedalRank(previousStatus);

		if (currentLevel.Status == LevelStatus.Author)
		{
			Controller.TransitionTo(new StateAthWaitingForRespawn(phase));
			return;
		}

		if (AthController.Ctx.Overtime)
		{
			phase.RunOutUntilRespawn();
			return;
		}

		Controller.TransitionTo(new StateAthWaitingForNextRun(phase));
	}

	public override void OnRoundStarted()
	{
		BeginAttempt();
		Update();
	}

	/// <summary>A respawn in overtime gives up the last chance, before the new attempt is counted.</summary>
	public override void OnPlayerSpawned()
	{
		if (!AthController.Ctx.Overtime)
		{
			return;
		}

		phase.RunOut();
	}

	public override void Update()
	{
		AthController.Ctx.CurrentLevel.TrackSplits(GameStateObserver.CurrentSplits);

		if (AthController.Ctx.Overtime)
		{
			EndIfAuthorTimeGone();
			return;
		}

		if (AthController.Ctx.IsTimeOver())
		{
			StartOvertime();
			return;
		}

		if (AthController.Ctx.CheckAndNotifyCountdownTick())
		{
			AthController.Services.Sounds.Lamp();
		}

		if (AthController.Ctx.CheckAndNotifyTimeAfterSkipRunningLow())
		{
			AthController.Services.Sounds.ClockLow();
		}

		if (AthController.Ctx.CheckAndNotifyTimeRunningLow())
		{
			FrogNotification.Info("<b>Time is running low!</b><br>A 'Penalty-Skip' will end the run!", 10f);
			AthController.Services.Sounds.LastSkip();
		}
	}

	private void StartOvertime()
	{
		if (AuthorTimeGone())
		{
			Logger.LogInfo("StateAthWaitingForFinish: The clock ran out past the author time, the run is over.");
			phase.RunOutUntilRespawn();
			return;
		}

		AthController.Ctx.Overtime = true;
		AthController.Services.Sounds.Go();
		FrogNotification.Warn(
			"<b>OVERTIME!</b><br>Finish under the author time to still take it - once it is out of reach or on a respawn the run ends.",
			10f);
		Logger.LogInfo("StateAthWaitingForFinish: The clock ran out mid-attempt, overtime.");
	}

	/// <summary>Overtime is only worth driving while the author time can still be beaten.</summary>
	private void EndIfAuthorTimeGone()
	{
		if (!AuthorTimeGone())
		{
			return;
		}

		Logger.LogInfo("StateAthWaitingForFinish: The author time is out of reach in overtime, the run is over.");
		phase.RunOutUntilRespawn();
	}

	private bool AuthorTimeGone()
	{
		return GameStateObserver.RunTime >= AthController.Ctx.CurrentLevel.AuthorTime;
	}

	/// <summary>
	///     Seals the last attempt's splits into the level's reference before the game's split list
	///     starts belonging to the new attempt. The last finish time goes, since this attempt has none yet.
	/// </summary>
	private void BeginAttempt()
	{
		AthController.Ctx.CurrentLevel.SealAttempt();
		AthController.Ctx.CurrentLevel.Attempt++;
		AthController.Ctx.LastRunTime = -1;
	}

	private static int GetMedalRank(LevelStatus status)
	{
		return status switch
		{
			LevelStatus.Author => 2,
			LevelStatus.Gold => 1,
			_ => 0
		};
	}
}
