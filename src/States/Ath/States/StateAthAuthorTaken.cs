using System;
using AuthorTimeHunting.States.Ath.StateMachine;
using AuthorTimeHunting.Util;
using Logger = AuthorTimeHunting.Util.Logger;

namespace AuthorTimeHunting.States.Ath.States;

/// <summary>
///     The author time is beaten and the level is over. It stays drivable with the clock and the counters
///     stopped. With Quick Reset a tap on respawn moves the hunt on; holding it opens the ATH Quick Menu and keeps the
///     level. Nothing is announced here - <see cref="UI.Hud.FinishVerdict" /> already says it.
/// </summary>
public class StateAthAuthorTaken(AthPlayingController phase) : AthState(phase, phase.Ath)
{
	/// <summary>A tap only respawns: the Quick Menu was opened on this level, or the next one is already on its way.</summary>
	private bool _staying;

	public override void Enter()
	{
		AthController.Ctx.CurrentLevel.Stop();
	}

	/// <summary>Keeps the level to drive on: from here a tap on respawn only respawns.</summary>
	public void Stay()
	{
		_staying = true;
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

	/// <summary>Quick Reset: the tap plays the next level, or in overtime ends the run.</summary>
	public override async void OnRespawnTapped()
	{
		if (_staying || !Plugin.Instance.MyConfig.QuickReset.Value)
		{
			return;
		}

		if (AthController.Ctx.Overtime)
		{
			phase.RunOut();
			return;
		}

		_staying = true;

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
