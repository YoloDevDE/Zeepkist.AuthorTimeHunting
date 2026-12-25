using AuthorTimeHunting.States.Ath.StateMachine;
using AuthorTimeHunting.Util;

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
		AthController.Services.Sounds.FreeSkip();
	}

	private void HandleFreeSkip(AthCtx ctx)
	{
		ctx.AvaiableFreeSkips -= 1;
		ctx.CurrentLevel.FreeSkipped = true;
		FrogNotification.Success("'Free-Skip' used");
		AthController.Services.Sounds.FreeSkip();
	}

	/// <summary>Without a clock there is nothing a skip could cost.</summary>
	private void HandleUntimedSkip(AthCtx ctx)
	{
		ctx.CurrentLevel.FreeSkipped = true;
		FrogNotification.Success("Skipped");
		AthController.Services.Sounds.FreeSkip();
	}

	private void HandleTimeExpiredSkip()
	{
		FrogNotification.Error("Well.. I tried to warn you.. Hunt is over once the level is loaded.", 10f);
		AthController.Services.Sounds.CriticalSkip();
	}

	private void HandlePenaltySkip()
	{
		FrogNotification.Error("'Penalty-Skip' used");
		AthController.Services.Sounds.PenaltySkip();
	}
}
