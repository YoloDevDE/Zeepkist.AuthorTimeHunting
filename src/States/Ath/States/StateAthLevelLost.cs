using AuthorTimeHunting.RunBar;
using AuthorTimeHunting.States.Ath.StateMachine;
using AuthorTimeHunting.Util;
using Color = UnityEngine.Color;

namespace AuthorTimeHunting.States.Ath.States;

/// <summary>The level's attempts are used up without its target: ATH skips it, at the price any skip has.</summary>
public class StateAthLevelLost(AthPlayingController phase) : AthState(phase, phase.Ath)
{
	public override void Enter()
	{
		if (phase.MovingOn)
		{
			return;
		}

		Logger.LogInfo($"StateAthLevelLost: Out of attempts after {AthController.Ctx.CurrentLevel.Attempt}.");
		RunMessage.Show("Level Lost", Color.Style.Status.Bad);
		phase.MoveOn();
	}

	public override void OnRoundEnded()
	{
		phase.Skip();
	}
}
