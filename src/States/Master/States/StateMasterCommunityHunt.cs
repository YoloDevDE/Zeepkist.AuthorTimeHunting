using AuthorTimeHunting.Commands;
using AuthorTimeHunting.Community;
using AuthorTimeHunting.Gamemodes;
using AuthorTimeHunting.Service;
using AuthorTimeHunting.States.Master.StateMachine;
using AuthorTimeHunting.Util;
using ZeepSDK.ChatCommands;

namespace AuthorTimeHunting.States.Master.States;

/// <summary>
///     A Community Medal Hunt is running in the lobby the player hosts. The hunt's machine is the sub-state machine;
///     leaving the lobby or stopping ends it, with nothing kept for a resume.
/// </summary>
public class StateMasterCommunityHunt : MasterState
{
	private readonly CommandAthStop _stopCommand = new();

	private readonly string _startNote;

	private bool _shuttingDown;

	/// <summary><paramref name="handover" /> is the hunt another host left behind, or null for a new one.</summary>
	public StateMasterCommunityHunt(AthMasterController controller, RunSettings settings, CommunityHandover handover)
		: base(controller)
	{
		Community = new CommunityController(controller.Services, settings, handover);
		_startNote = handover == null ? "Community Medal Hunt started" : "You are the host now - the hunt goes on";
	}

	public static bool IsActive { get; private set; }

	public CommunityController Community { get; }

	public override StateMachineBase SubStateMachine => Community;

	public override void Enter()
	{
		IsActive = true;
		AthMaster.Services.CommunityRun.Hunt = Community;
		AthMaster.Services.Watch.Hosted = Community;
		SubStateMachine.StateMachineFinished += Stop;
		ChatCommandApi.RegisterLocalChatCommand(_stopCommand);
		FrogNotification.Success(_startNote);
	}

	public override void Exit()
	{
		IsActive = false;
		AthMaster.Services.CommunityRun.Hunt = null;
		AthMaster.Services.Watch.Release();
		SubStateMachine.StateMachineFinished -= Stop;
		ChatCommandApi.UnregisterLocalChatCommand(_stopCommand);
		Community.Dispose();

		if (GameStateObserver.IsInOnlineLobby && !GameStateObserver.IsLobbyHost)
		{
			FrogNotification.Info("You are no longer the host - the new one runs the hunt with ATH");
			return;
		}

		FrogNotification.Info("Community Medal Hunt stopped");
	}

	public override void OnLocationChanged()
	{
		if (GameStateObserver.LobbyId == AthMaster.OwnLobbyId)
		{
			return;
		}

		Logger.LogInfo("StateMasterCommunityHunt: The host left the hunt's lobby, ending the hunt.");
		Stop();
	}

	public override void OnStartRequested()
	{
		FrogNotification.Warn("A Community Medal Hunt is already running");
	}

	public override void OnResumeRequested()
	{
		OnStartRequested();
	}

	public override void OnCommunityStartRequested()
	{
		OnStartRequested();
	}

	/// <summary>Adjust UI opens over the hunt, in its lobby.</summary>
	public override void OnAdjustUiRequested()
	{
		AthMaster.Services.AdjustUi.Open(true);
	}

	/// <summary>Stopping early still ends the hunt for everyone, and the host gets their recap at once.</summary>
	public override void OnStopRequested()
	{
		Community.Conclude();
		AthMaster.Services.CommunityRun.Conclude();
		Stop();
	}

	/// <summary>A restart is a new hunt in the same lobby, with the rules on the Play page.</summary>
	public override void OnRestartRequested()
	{
		_shuttingDown = true;
		Controller.TransitionTo(new StateMasterCommunityHunt(AthMaster, AthMaster.Services.Gamemodes.Setup, null));
	}

	public override void OnSkipBrokenRequested()
	{
		Community.SkipBroken();
	}

	private void Stop()
	{
		if (_shuttingDown)
		{
			return;
		}

		_shuttingDown = true;
		AthMaster.FollowGame();
	}
}
