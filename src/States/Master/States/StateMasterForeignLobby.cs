using AuthorTimeHunting.Community;
using AuthorTimeHunting.Enums;
using AuthorTimeHunting.Gamemodes;
using AuthorTimeHunting.Service;
using AuthorTimeHunting.States.Master.StateMachine;
using AuthorTimeHunting.Util;
using ZeepkistClient;

namespace AuthorTimeHunting.States.Master.States;

/// <summary>
///     The player is in a lobby no hunt belongs to. ATH leaves it alone and only waits for a start - and a lobby
///     the player hosts all alone is taken over on a start instead of left for a new one. A run left behind
///     still has to be resumed or stopped first.
/// </summary>
public class StateMasterForeignLobby(AthMasterController controller) : MasterState(controller)
{
	public override void Enter()
	{
		EndTimedOutRun();
	}

	/// <summary>A lobby the player is already in is good enough to set up the HUD in.</summary>
	public override void OnAdjustUiRequested()
	{
		AthMaster.Services.AdjustUi.Open(true);
	}

	public override void OnCommunityLobbyRequested()
	{
		OpenCommunityLobby();
	}

	/// <summary>
	///     A Community Medal Hunt is set up in the lobby the player hosts, whoever else is in it. In a lobby someone
	///     else hosts, the player is asked whether to open a new one instead.
	/// </summary>
	public override void OnCommunityStartRequested()
	{
		if (HeldByUnfinishedRun())
		{
			return;
		}

		if (!GameStateObserver.IsLobbyHost)
		{
			AthMaster.Services.CloseMenus();
			AthMaster.Services.LobbySetup.OfferNewLobby(false);
			return;
		}

		Logger.LogInfo("StateMasterForeignLobby: The player hosts this lobby, the Community Medal Hunt is set up in it.");
		AthMaster.OwnLobbyId = GameStateObserver.LobbyId;
		Controller.TransitionTo(new StateMasterLobbySetup(AthMaster));
	}

	/// <summary>The hunt's host is gone and the player hosts the lobby now: their ATH runs the hunt on.</summary>
	public override void OnCommunityTakeOverRequested()
	{
		CommunityHandover handover = AthMaster.Services.CommunityRun.Handover();

		if (handover == null)
		{
			FrogNotification.Warn("You are the host now, but ATH cannot run this hunt on");
			return;
		}

		AthMaster.OwnLobbyId = GameStateObserver.LobbyId;
		Controller.TransitionTo(new StateMasterCommunityHunt(AthMaster, handover.Rules, handover));
	}

	public override void OnDuelReturnRequested()
	{
		Controller.TransitionTo(new StateMasterConnectingToServer(AthMaster, null, null, LobbyPurpose.DuelReturn));
	}

	/// <summary>Whoever still hosts the lobby the duel's players met in stays, the others open one of their own.</summary>
	public override void OnDuelStartRequested()
	{
		Gamemode gamemode = AthMaster.Services.Duel.Gamemode;

		if (IsOwnEmptyLobby())
		{
			TakeLobbyOver(gamemode);
			return;
		}

		Controller.TransitionTo(new StateMasterConnectingToServer(AthMaster, gamemode, null, LobbyPurpose.Hunt));
	}

	public override void OnStartRequested()
	{
		if (!IsOwnEmptyLobby() || AthMaster.Services.Snapshots.Saved != null)
		{
			base.OnStartRequested();

			return;
		}

		TakeLobbyOver(AthMaster.Services.Gamemodes.ForRun());
	}

	/// <summary>Hosted by the player, with nobody else in it - the same as the lobby a start would open.</summary>
	private static bool IsOwnEmptyLobby()
	{
		return GameStateObserver.IsInOnlineLobby && ZeepkistNetwork.IsMasterClient && ZeepkistNetwork.PlayerList.Count == 1;
	}

	private void TakeLobbyOver(Gamemode gamemode)
	{
		Logger.LogInfo("StateMasterForeignLobby: The player hosts this lobby alone, the hunt starts in it.");
		AthMaster.OwnLobbyId = GameStateObserver.LobbyId;
		AthMaster.Services.LoadingBackdrop.Cover();
		AthMaster.Services.Loading.Show("Taking over your lobby");
		AthMaster.Services.Loading.ShowWelcome(gamemode);
		AthMaster.Services.Loading.Reveal();
		Controller.TransitionTo(new StateMasterWaitingForRace(AthMaster, gamemode, null));
	}
}
