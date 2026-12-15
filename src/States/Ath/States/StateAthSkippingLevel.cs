using System;
using AuthorTimeHunting.States.Ath.StateMachine;
using AuthorTimeHunting.Util;
using FMODSyntax;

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

		if (ctx.CurrentLevel.GoldMedalAcquired)
		{
			HandleGoldSkip();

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

	/// <summary>The game's own sound for a soapbox driver losing his head - what a penalty feels like.</summary>
	private static void Blargh()
	{
		if (!Plugin.Instance.MyConfig.Sounds.Value)
		{
			return;
		}

		try
		{
			AudioEvents.Blarghl.Play();
		}
		catch (Exception e)
		{
			Logger.LogWarning($"StateAthSkippingLevel: Could not play the penalty sound: {e.Message}");
		}
	}
}
