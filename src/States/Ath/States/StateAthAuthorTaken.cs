using System;
using AuthorTimeHunting.States.Ath.StateMachine;
using AuthorTimeHunting.Util;
using Logger = AuthorTimeHunting.Util.Logger;

namespace AuthorTimeHunting.States.Ath.States;

/// <summary>
///     The author time is beaten and the level is over. It stays drivable with the clock and the counters
///     stopped. With Quick Reset the next respawn moves the hunt on, unless the player chose to stay. Nothing is
///     announced here - <see cref="UI.Hud.FinishVerdict" /> already says it.
/// </summary>
public class StateAthAuthorTaken(AthPlayingController phase) : AthState(phase, phase.Ath)
{
	/// <summary>A respawn only respawns: the player stays on this level, or the next one is already on its way.</summary>
	public bool Staying { get; private set; }

	public override void Enter()
	{
		AthController.Ctx.CurrentLevel.Stop();
		AthController.Services.Stay.Refresh();
	}

	/// <summary>Keeps the level to drive on: from here a respawn only respawns.</summary>
	public void Stay()
	{
		Staying = true;
	}

	/// <summary>An author time taken in overtime is the run's last one: leaving the level ends the run.</summary>
	public override void OnRoundEnded()
	{
		if (AthController.Ctx.Overtime)
		{
			phase.RunOut();
			return;
		}

		Controller.InvokeFinish();
	}

	/// <summary>In overtime a respawn ends the run. Otherwise, with Quick Reset, it plays the next level.</summary>
	public override async void OnPlayerSpawned()
	{
		if (AthController.Ctx.Overtime)
		{
			phase.RunOut();
			return;
		}

		if (Staying || !Plugin.Instance.MyConfig.QuickReset.Value)
		{
			return;
		}

		Staying = true;

		try
		{
			await PlaylistService.SkipLevel();
		}
		catch (Exception ex)
		{
			Logger.LogError($"StateAthAuthorTaken: Could not move on to the next level: {ex.Message}");
			FrogNotification.Error("The server did not take the playlist - the hunt was stopped");
			phase.Fail();
		}
	}
}
