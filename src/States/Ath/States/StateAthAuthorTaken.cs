using System;
using AuthorTimeHunting.GameUi;
using AuthorTimeHunting.States.Ath.StateMachine;
using AuthorTimeHunting.Util;
using Logger = AuthorTimeHunting.Util.Logger;

namespace AuthorTimeHunting.States.Ath.States;

/// <summary>
///     The author time is beaten and the level is over. It stays drivable with the clock and the counters
///     stopped. With Quick Reset the next respawn moves the hunt on, unless the player chose to stay. Nothing is
///     announced here - <see cref="FinishVerdict" /> already says it.
/// </summary>
public class StateAthAuthorTaken(AthPlayingController phase) : AthState(phase, phase.Ath)
{
	/// <summary>A respawn only respawns: the player stays on this level, or the next one is already on its way.</summary>
	public bool Staying { get; private set; }

	/// <summary>Quick Reset asked for the next level: the run is leaving this one, nothing on it is driven any more.</summary>
	public bool MovingOn { get; private set; }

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

	/// <summary>
	///     An author time taken in overtime, or the one that brings in the targets or levels the hunt ends after, is
	///     the run's last: leaving the level ends the run. Any other is left for the next level with the target skip.
	/// </summary>
	public override void OnRoundEnded()
	{
		if (IsLastLevel())
		{
			phase.RunOut();
			return;
		}

		AthController.Services.Sounds.TargetSkip();
		Controller.InvokeFinish();
	}

	/// <summary>On the run's last level a respawn ends the run. Otherwise, with Quick Reset, it plays the next level.</summary>
	public override async void OnPlayerSpawned()
	{
		if (IsLastLevel())
		{
			phase.RunOut();
			return;
		}

		if (Staying || MovingOn || !Plugin.Instance.MyConfig.QuickReset.Value)
		{
			return;
		}

		MovingOn = true;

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

	private bool IsLastLevel()
	{
		return AthController.Ctx.Overtime || AthController.Ctx.HasReachedEnd;
	}
}
