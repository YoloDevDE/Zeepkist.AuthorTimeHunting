using AuthorTimeHunting.Entities;
using AuthorTimeHunting.RunBar;
using AuthorTimeHunting.States.Ath.StateMachine;
using AuthorTimeHunting.Util;
using Color = UnityEngine.Color;

namespace AuthorTimeHunting.States.Ath.States;

public class StateAthSkippingLevel(AthController controller) : AthState(controller)
{
	public override void Enter()
	{
		AthCtx athCtx = AthController.Ctx;

		athCtx.CurrentLevel.LeftBy = LeftBy(athCtx);
		Announce(athCtx);

		athCtx.CurrentLevel.PenaltyMs = athCtx.PenaltyTimeInMilliseconds;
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
			HandleConsolationSkip();

			return;
		}

		if (!ctx.Settings.SkipsCost && ctx.Settings.LifeCount == 0)
		{
			HandleCostlessSkip(ctx);

			return;
		}

		if (ctx.Settings.SkipsCost && ctx.AvaiableFreeSkips > 0)
		{
			HandleFreeSkip(ctx);

			return;
		}

		if (ctx.IsTimeRunningLow)
		{
			HandleTimeExpiredSkip();

			return;
		}

		if (ctx.Settings.LifeCount > 0)
		{
			HandleLostLife(ctx);

			return;
		}

		HandlePenaltySkip();
	}

	private void HandleBrokenSkip()
	{
		Level level = AthController.Ctx.CurrentLevel;

		RunMessage.Show(level.AutoBroken ? "Autobroken" : "Broken Skip", Color.Style.Skip.Broken);
		AthController.Services.BrokenLevels.Add(level);
	}

	private void HandleConsolationSkip()
	{
		RunMessage.Show("Consolation Skip", MedalColours.Of(AthController.Ctx.LevelRules.SkipMedal));
		AthController.Services.Sounds.FreeSkip();
	}

	/// <summary>Without lives, and without a clock or a penalty, there is nothing a skip could cost.</summary>
	private void HandleCostlessSkip(AthCtx ctx)
	{
		ctx.CurrentLevel.FreeSkipped = true;
		RunMessage.Show("Skipped", Color.Style.Status.Positive);
		AthController.Services.Sounds.FreeSkip();
	}

	private void HandleFreeSkip(AthCtx ctx)
	{
		ctx.AvaiableFreeSkips -= 1;
		ctx.CurrentLevel.FreeSkipped = true;
		RunMessage.Show("Free Skip", Color.Style.Skip.Free);
		AthController.Services.Sounds.FreeSkip();
	}

	/// <summary>The lives left once this level counts as lost. With none the hunt is over as soon as the next one loads.</summary>
	private void HandleLostLife(AthCtx ctx)
	{
		int left = ctx.LivesLeft - 1;

		if (left <= 0)
		{
			RunMessage.Show("No Lives Left", Color.Style.Status.Alert);
			AthController.Services.Sounds.CriticalSkip();

			return;
		}

		RunMessage.Show(left == 1 ? "1 Life Left" : $"{left} Lives Left", Color.Style.Status.Bad);
		AthController.Services.Sounds.PenaltySkip();
	}

	private void HandlePenaltySkip()
	{
		RunMessage.Show("Penalty Skip", Color.Style.Skip.Penalty);
		AthController.Services.Sounds.PenaltySkip();
	}

	private void HandleTimeExpiredSkip()
	{
		FrogNotification.Error("Well... I tried to warn you... The hunt is over once the level is loaded.", 10f);
		AthController.Services.Sounds.CriticalSkip();
	}

	/// <summary>What the skip costs, read before it is paid. A broken level costs nothing.</summary>
	private SkipKind LeftBy(AthCtx ctx)
	{
		return ctx.CurrentLevel.LevelBroken ? SkipKind.Broken : AthController.Hud().NextSkipKind;
	}
}
