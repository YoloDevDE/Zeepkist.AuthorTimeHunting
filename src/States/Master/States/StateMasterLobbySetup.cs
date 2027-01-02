using AuthorTimeHunting.Community;
using AuthorTimeHunting.Service;
using AuthorTimeHunting.States.Master.StateMachine;
using AuthorTimeHunting.Util;
using UnityEngine;
using ZeepkistClient;
using ZeepSDK.Chat;
using Logger = AuthorTimeHunting.Util.Logger;

namespace AuthorTimeHunting.States.Master.States;

/// <summary>
///     The host's lobby stands and the players gather for a Community Medal Hunt. The host sees them on the Lobby
///     Setup panel and starts the hunt from there; leaving the lobby or cancelling drops it.
/// </summary>
public class StateMasterLobbySetup(AthMasterController controller) : MasterState(controller)
{
	/// <summary>How often the lobby's message is checked, in seconds.</summary>
	private const float _checkSeconds = 5f;

	private float _checkedAt;

	/// <summary>The rule code the lobby was last told.</summary>
	private string _sentCode;

	public override void Enter()
	{
		AthMaster.Services.CloseMenus();
		AthMaster.Services.LoadingBackdrop.Uncover();
		AthMaster.Services.Loading.Hide();
		AthMaster.Services.Roster.Clear();
		AthMaster.Services.LobbySetup.Open();
		SendMessage(RuleCode());
		AthMaster.Services.Playlist.UseDayLongRounds();
	}

	public override void Exit()
	{
		AthMaster.Services.LobbySetup.Hide();
		AthMaster.Services.Link.SetupCode = null;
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

		if (AthMaster.Services.LobbySetup.WarnPrivate())
		{
			return;
		}

		Controller.TransitionTo(new StateMasterCommunityHunt(AthMaster, AthMaster.Services.Gamemodes.Setup, null));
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

	public override void OnResumeRequested()
	{
		OnStartRequested();
	}

	public override void OnStartRequested()
	{
		FrogNotification.Warn("A Community Medal Hunt is being set up");
	}

	public override void OnStopRequested()
	{
		ChatApi.SendMessage("/servermessage remove");
		FrogNotification.Info("Community Medal Hunt canceled");
		AthMaster.FollowGame();
	}

	/// <summary>
	///     The server drops the message with every level, and the host can still change the rules: it goes out again
	///     until the lobby has it with the rules as they are.
	/// </summary>
	public override void Update()
	{
		if (!GameStateObserver.IsRacing || Time.unscaledTime - _checkedAt < _checkSeconds)
		{
			return;
		}

		_checkedAt = Time.unscaledTime;
		string code = RuleCode();

		if (code == _sentCode && AthMaster.Services.Watch.WaitingCode != null)
		{
			return;
		}

		SendMessage(code);
	}

	private string RuleCode()
	{
		return AthMaster.Services.Gamemodes.CodeOf(AthMaster.Services.Gamemodes.Setup);
	}

	private void SendMessage(string code)
	{
		_checkedAt = Time.unscaledTime;
		_sentCode = code;
		AthMaster.Services.Link.SetupCode = code;
		ChatApi.SendMessage($"/servermessage white 0 {CommunityMessage.Waiting(code)}");
	}
}
