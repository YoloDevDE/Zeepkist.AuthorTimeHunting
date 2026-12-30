using AuthorTimeHunting.RunBar;
using AuthorTimeHunting.States.Ath.StateMachine;
using AuthorTimeHunting.Util;
using Color = UnityEngine.Color;

namespace AuthorTimeHunting.States.Ath.States;

/// <summary>The level's attempts or its time are used up without its target: ATH skips it, for free with the consolation medal.</summary>
public class StateAthLevelLost(AthPlayingController phase) : AthState(phase, phase.Ath)
{
	public override void Enter()
	{
		if (phase.MovingOn)
		{
			return;
		}

		Logger.LogInfo($"StateAthLevelLost: Lost after attempt {AthController.Ctx.CurrentLevel.Attempt}.");
		AnnounceLoss();
		phase.MoveOn();
	}

	public override void OnRoundEnded()
	{
		phase.Skip();
	}

	/// <summary>With the consolation medal nothing is lost, and the skip says so itself.</summary>
	private void AnnounceLoss()
	{
		if (AthController.Ctx.CurrentLevel.SecondAcquired)
		{
			return;
		}

		RunMessage.Show("Level Lost", Color.Style.Status.Bad);
	}
}
