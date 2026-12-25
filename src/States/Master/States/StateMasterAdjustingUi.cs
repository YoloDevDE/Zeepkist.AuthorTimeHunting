using AuthorTimeHunting.Service;
using AuthorTimeHunting.States.Master.StateMachine;
using AuthorTimeHunting.Util;
using UnityEngine.SceneManagement;
using ZeepkistClient;

namespace AuthorTimeHunting.States.Master.States;

/// <summary>
///     Adjust UI in the private lobby ATH opened for it, its rounds a day long and no hunt in it. Done goes back to
///     the main menu.
/// </summary>
public class StateMasterAdjustingUi(AthMasterController controller) : MasterState(controller)
{
	private const string _mainMenuScene = "3D_MainMenu";

	private const string _reason = "Author Time Hunting is done adjusting the UI";

	public override void Enter()
	{
		AthMaster.Services.AdjustUi.Finished += GoBack;
		AthMaster.Services.AdjustUi.Open();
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
		AthMaster.Services.AdjustUi.Open();
	}

	/// <summary>The lobby was only for Adjust UI, so it is left the way the game leaves one for its menu.</summary>
	private void GoBack()
	{
		Logger.LogInfo("StateMasterAdjustingUi: Done, back to the main menu.");
		AthMaster.FollowGame();
		ZeepkistNetwork.Disconnect(_reason);
		SceneManager.LoadScene(_mainMenuScene);
	}
}
