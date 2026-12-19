using AuthorTimeHunting.Gamemodes;
using AuthorTimeHunting.Service;
using AuthorTimeHunting.States.Master.StateMachine;
using AuthorTimeHunting.Util;
using ZeepkistClient;

namespace AuthorTimeHunting.States.Master.States;

/// <summary>
///     The player is in a lobby no hunt belongs to. ATH leaves it alone and only waits for a start - and a lobby
///     the player hosts all alone is taken over on a start instead of left for a new one. A run left behind
///     still has to be resumed or stopped first, and is offered on the way in.
/// </summary>
public class StateMasterForeignLobby(AthMasterController controller) : MasterState(controller)
{
	public override void Enter()
	{
		AthMaster.Services.ResumePrompt.Offer();
	}

	public override void OnStartRequested()
	{
		if (!IsOwnEmptyLobby() || AthMaster.Services.Snapshots.Saved != null)
		{
			base.OnStartRequested();

			return;
		}

		IGamemode gamemode = AthMaster.Services.Gamemodes.Selected;

		Logger.LogInfo("StateMasterForeignLobby: The player hosts this lobby alone, the hunt starts in it.");
		AthMaster.OwnLobbyId = GameStateObserver.LobbyId;
		AthMaster.Services.LoadingBackdrop.Cover();
		AthMaster.Services.Loading.Show("Taking over your lobby");
		AthMaster.Services.Loading.ShowWelcome(gamemode, null);
		AthMaster.Services.Loading.Reveal();
		Controller.TransitionTo(new StateMasterWaitingForRace(AthMaster, gamemode, null));
	}

	/// <summary>A Community Medal Hunt runs in the lobby the player hosts, whoever else is in it.</summary>
	public override void OnCommunityStartRequested()
	{
		if (!GameStateObserver.IsLobbyHost)
		{
			base.OnCommunityStartRequested();

			return;
		}

		Logger.LogInfo("StateMasterForeignLobby: The player hosts this lobby, the Community Medal Hunt starts in it.");
		AthMaster.OwnLobbyId = GameStateObserver.LobbyId;
		Controller.TransitionTo(new StateMasterCommunityHunt(AthMaster, AthMaster.Services.Community));
	}

	/// <summary>Hosted by the player, with nobody else in it - the same as the lobby a start would open.</summary>
	private static bool IsOwnEmptyLobby()
	{
		return GameStateObserver.IsInOnlineLobby && ZeepkistNetwork.IsMasterClient && ZeepkistNetwork.PlayerList.Count == 1;
	}
}
