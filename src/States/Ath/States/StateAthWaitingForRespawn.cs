using System;
using AuthorTimeHunting.States.Ath.StateMachine;
using AuthorTimeHunting.Util;
using Logger = AuthorTimeHunting.Util.Logger;

namespace AuthorTimeHunting.States.Ath.States;

/// <summary>
///     The author time is beaten and the level is over; the respawn moves the hunt on.
///     Nothing is announced here - <see cref="UI.Hud.FinishVerdict" /> already says it.
/// </summary>
public class StateAthWaitingForRespawn(AthPlayingController phase) : AthState(phase, phase.Ath)
{
	public override void Enter()
	{
		AthController.Ctx.CurrentLevel.Stop();
	}

	public override void OnRoundEnded()
	{
		Controller.InvokeFinish();
	}

	public override async void OnPlayerSpawned()
	{
		try
		{
			await PlaylistService.SkipLevel();
		}
		catch (Exception ex)
		{
			Logger.LogError($"StateAthWaitingForRespawn: Could not move on to the next level: {ex.Message}");
			FrogNotification.Error("The server did not take the playlist - the hunt was stopped");
			phase.Fail();
		}
	}
}
