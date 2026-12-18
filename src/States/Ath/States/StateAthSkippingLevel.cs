using System;
using AuthorTimeHunting.States.Ath.StateMachine;
using AuthorTimeHunting.Util;
using FMODSyntax;
using UnityEngine;
using Logger = AuthorTimeHunting.Util.Logger;

namespace AuthorTimeHunting.States.Ath.States;

public class StateAthSkippingLevel(AthController controller) : AthState(controller)
{
	public override void Enter()
	{
		AthCtx athCtx = AthController.Ctx;

		Announce(athCtx);

		athCtx.CurrentLevel.Skipped = true;
		athCtx.CurrentLevel.Stop();
		Controller.TransitionTo(new StateAthLevelSummary(AthController));
	}

	private void Announce(AthCtx ctx)
	{
		if (ctx.CurrentLevel.LevelBroken)
		{
			HandleBrokenSkip();

			return;
		}

		if (ctx.CurrentLevel.SecondAcquired)
		{
			HandleGoldSkip();

			return;
		}

		if (!ctx.Settings.Timed)
		{
			HandleUntimedSkip(ctx);

			return;
		}

		if (ctx.AvaiableFreeSkips > 0)
		{
			HandleFreeSkip(ctx);

			return;
		}

		if (ctx.IsTimeRunningLow)
		{
			HandleTimeExpiredSkip();

			return;
		}

		HandlePenaltySkip();
	}

	private void HandleBrokenSkip()
	{
		FrogNotification.Warn("'Broken-Skip' used - spent time refunded");
	}

	private void HandleGoldSkip()
	{
		FrogNotification.Gold("'Gold-Skip' used");
	}

	private void HandleFreeSkip(AthCtx ctx)
	{
		ctx.AvaiableFreeSkips -= 1;
		ctx.CurrentLevel.FreeSkipped = true;
		FrogNotification.Success("'Free-Skip' used");
	}

	/// <summary>Without a clock there is nothing a skip could cost.</summary>
	private void HandleUntimedSkip(AthCtx ctx)
	{
		ctx.CurrentLevel.FreeSkipped = true;
		FrogNotification.Success("Skipped");
	}

	private void HandleTimeExpiredSkip()
	{
		FrogNotification.Error("Well.. I tried to warn you.. Hunt is over once the level is loaded.", 10f);
		Blargh();
	}

	private void HandlePenaltySkip()
	{
		FrogNotification.Error("'Penalty-Skip' used");
		Blargh();
	}

	/// <summary>
	///     The game's own sound for a soapbox driver losing their head - what a penalty feels like. It is a sound in
	///     the world, so it is played at the camera, where the listener is; without a place it plays at the origin.
	/// </summary>
	private static void Blargh()
	{
		Camera camera = Camera.main;

		if (!Plugin.Instance.MyConfig.Sounds.Value || camera == null)
		{
			return;
		}

		try
		{
			AudioEvents.Blarghl.Play(camera.transform);
		}
		catch (Exception e)
		{
			Logger.LogWarning($"StateAthSkippingLevel: Could not play the penalty sound: {e.Message}");
		}
	}
}
