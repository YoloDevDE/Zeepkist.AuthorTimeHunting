using System;
using AuthorTimeHunting.States.Ath.StateMachine;
using AuthorTimeHunting.Util;

namespace AuthorTimeHunting.States.Ath.States;

/// <summary>
///     The hunt is being torn down. A run that ended on its own was saved and recapped in
///     <see cref="StateAthRunOver" /> already; one that is stopped early is saved and recapped here.
/// </summary>
public class StateAthStopping(AthController controller) : AthState(controller)
{
	public override void Enter()
	{
		try
		{
			AthController.Ctx.CurrentLevel?.Stop();

			AthController.Services.LevelSummary.Hide();
			AthController.Services.Recovery.Hide();

			Conclude();
		}
		catch (Exception e)
		{
			Logger.LogError(e);
		}
		finally
		{
			try
			{
				Controller.InvokeFinish();
			}
			catch (Exception e)
			{
				Logger.LogError(e);
			}
		}
	}

	private void Conclude()
	{
		if (AthController.Ctx.IsOver)
		{
			return;
		}

		RunArchive.Save(AthController);
		AthController.ShowRecap();
	}
}
