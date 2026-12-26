using AuthorTimeHunting.Service;
using AuthorTimeHunting.States.Master.StateMachine;
using AuthorTimeHunting.Util;

namespace AuthorTimeHunting.States.Master.States;

/// <summary>
///     The HUD Editor in the private lobby ATH opened for it, its rounds a day long and no hunt in it. Go Back to
///     Main Menu stays in the lobby, which is then one like any other the player hosts.
/// </summary>
public class StateMasterAdjustingUi(AthMasterController controller) : MasterState(controller)
{
	public override void Enter()
	{
		AthMaster.Services.AdjustUi.Finished += GoBack;
		AthMaster.Services.AdjustUi.Open(backToMenu: true);
	}

	public override void Exit()
	{
		AthMaster.Services.AdjustUi.Finished -= GoBack;
		AthMaster.Services.AdjustUi.Close();
	}

	public override void OnLocationChanged()
	{
		if (GameStateObserver.LobbyId == AthMaster.OwnLobbyId)
		{
			return;
		}

		Logger.LogInfo("StateMasterAdjustingUi: The player left the lobby, Adjust UI is over.");
		AthMaster.FollowGame();
	}

	public override void OnStopRequested()
	{
		GoBack();
	}

	public override void OnAdjustUiRequested()
	{
		AthMaster.Services.AdjustUi.Open(backToMenu: true);
	}

	/// <summary>The HUD Editor is done; the lobby stays, and a hunt started from the ATH Menu takes it over.</summary>
	private void GoBack()
	{
		Logger.LogInfo("StateMasterAdjustingUi: Done, back to the ATH Menu in the lobby.");
		AthMaster.FollowGame();
	}
}
