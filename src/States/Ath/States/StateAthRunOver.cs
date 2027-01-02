using AuthorTimeHunting.Commands;
using AuthorTimeHunting.Recap;
using AuthorTimeHunting.States.Ath.StateMachine;
using AuthorTimeHunting.Util;

namespace AuthorTimeHunting.States.Ath.States;

/// <summary>
///     The run came to its end. It is saved at once; the recap waits for the attempt on the track and then counts down.
///     The hunt stays: the Hunt Bar holds out the recap, a restart and the end of the hunt until one of them is chosen, or
///     its clock has counted down after the recap and the hunt closes by itself. The recap stays open.
/// </summary>
public class StateAthRunOver(AthController controller) : AthState(controller)
{
	/// <summary>Brings up the recap, or null once it was up.</summary>
	private RecapCountdown _countdown;

	public override void Enter()
	{
		AthCtx ctx = AthController.Ctx;

		ctx.CurrentLevel?.Stop();
		ctx.IsOver = true;

		AthController.Services.LevelSummary.Hide();
		AthController.Services.Recovery.Hide();

		RunArchive.Save(AthController);
		AthController.Services.Sounds.RunOver();
		Logger.LogInfo("StateAthRunOver: The run is over, the hunt waits for a restart or an end.");
		_countdown = new RecapCountdown(ctx);
		FollowCountdown();
	}

	/// <summary>Going into photo mode instead of respawning brings it too.</summary>
	public override void OnPhotoModeEntered()
	{
		Recap();
	}

	/// <summary>Every respawn brings the recap back, which is what the Race Timer promises.</summary>
	public override void OnPlayerSpawned()
	{
		Recap();
	}

	public override void Update()
	{
		FollowCountdown();

		if (!AthController.Ctx.IsClosed)
		{
			return;
		}

		Logger.LogInfo("StateAthRunOver: The hunt closes by itself.");
		AthRequests.Stop();
	}

	/// <summary>Only from here does the hunt close by itself, so it never does during an attempt.</summary>
	private void EndCountdown()
	{
		if (_countdown == null)
		{
			return;
		}

		_countdown.End();
		_countdown = null;
		AthController.Services.Duel.Reveal();
		AthController.Ctx.StartClosing();
	}

	/// <summary>A recap the player opened early needs no countdown any more.</summary>
	private void FollowCountdown()
	{
		if (_countdown == null)
		{
			return;
		}

		if (AthController.Ctx.RecapShown)
		{
			EndCountdown();
			return;
		}

		if (!_countdown.Tick())
		{
			return;
		}

		Recap();
	}

	private void Recap()
	{
		EndCountdown();
		AthController.ShowRecap();
	}
}
