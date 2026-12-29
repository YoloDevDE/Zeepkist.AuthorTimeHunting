using AuthorTimeHunting.Community;
using AuthorTimeHunting.Service;
using AuthorTimeHunting.States.Master.StateMachine;
using AuthorTimeHunting.Util;
using ZeepkistClient;
using ZeepSDK.Chat;

namespace AuthorTimeHunting.States.Master.States;

/// <summary>
///     The host's lobby stands and the players gather for a Community Medal Hunt. The host sees them on the Lobby
///     Setup panel and starts the hunt from there; leaving the lobby or cancelling drops it.
/// </summary>
public class StateMasterLobbySetup(AthMasterController controller) : MasterState(controller)
{
	public override void Enter()
	{
		AthMaster.Services.CloseMenus();
		AthMaster.Services.LoadingBackdrop.Uncover();
		AthMaster.Services.Loading.Hide();
		AthMaster.Services.Roster.Clear();
		AthMaster.Services.LobbySetup.Open();
		ChatApi.SendMessage($"/servermessage white 0 {CommunityMessage.Waiting()}");
		AthMaster.Services.Playlist.UseDayLongRounds();
	}

	public override void Exit()
	{
		AthMaster.Services.LobbySetup.Hide();
	}

	public override void OnLocationChanged()
	{
		if (GameStateObserver.LobbyId == AthMaster.OwnLobbyId)
		{
			return;
		}

		Logger.LogInfo("StateMasterLobbySetup: The host left the lobby, dropping the hunt.");
		AthMaster.FollowGame();
	}

	public override void OnStartRequested()
	{
		FrogNotification.Warn("A Community Medal Hunt is being set up");
	}

	public override void OnResumeRequested()
	{
		OnStartRequested();
	}

	public override void OnAdjustUiRequested()
	{
		OnStartRequested();
	}

	/// <summary>Start hunt on the panel: the hunt begins with the rules on the Play page, whoever is in the lobby.</summary>
	public override void OnCommunityStartRequested()
	{
		if (!ZeepkistNetwork.IsMasterClient)
		{
			FrogNotification.Warn("You are no longer the host of this lobby");
			AthMaster.FollowGame();
			return;
		}

		Controller.TransitionTo(new StateMasterCommunityHunt(AthMaster, AthMaster.Services.Gamemodes.Setup, null));
	}

	public override void OnStopRequested()
	{
		ChatApi.SendMessage("/servermessage remove");
		FrogNotification.Info("Community Medal Hunt canceled");
		AthMaster.FollowGame();
	}
}
