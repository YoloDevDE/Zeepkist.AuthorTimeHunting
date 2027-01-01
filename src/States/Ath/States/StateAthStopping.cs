using System;
using AuthorTimeHunting.States.Ath.StateMachine;
using AuthorTimeHunting.Util;

namespace AuthorTimeHunting.States.Ath.States;

/// <summary>
///     The hunt is being torn down. A run that ended on its own was saved and recapped in
///     <see cref="StateAthRunOver" /> already; one that is stopped early is saved and recapped here, one
///     given up for a restart is only saved, one the player walked away from is kept for a resume, and one that never
///     reached a level leaves nothing behind.
/// </summary>
public class StateAthStopping(AthController controller) : AthState(controller)
{
	public override void Enter()
	{
		try
		{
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
			ShowMissedRecap();
			return;
		}

		if (AthController.Abandoned)
		{
			AthController.Services.Snapshots.Keep(AthController);
			return;
		}

		if (AthController.Ctx.CurrentLevel == null && AthController.Ctx.Levels.Count == 0)
		{
			return;
		}

		AthController.Ctx.CurrentLevel?.Stop();

		if (AthController.Restarted)
		{
			RunArchive.SaveRestarted(AthController);
			return;
		}

		RunArchive.Save(AthController);
		AthController.ShowRecap();
	}

	/// <summary>The hunt was over, but ended before its recap came up.</summary>
	private void ShowMissedRecap()
	{
		if (AthController.Restarted || !AthController.Ctx.AwaitsRecap)
		{
			return;
		}

		AthController.ShowRecap();
	}
}
