using AuthorTimeHunting.Commands;
using AuthorTimeHunting.Duel;
using AuthorTimeHunting.Entities;
using AuthorTimeHunting.Enums;
using AuthorTimeHunting.Gamemodes;
using AuthorTimeHunting.GameUi;
using AuthorTimeHunting.Service;
using AuthorTimeHunting.States.Ath.StateMachine;
using AuthorTimeHunting.States.Master.StateMachine;
using AuthorTimeHunting.Util;
using ZeepSDK.Chat;
using ZeepSDK.ChatCommands;
using ZeepSDK.Racing;

namespace AuthorTimeHunting.States.Master.States;

/// <summary>
///     A hunt is running in the lobby ATH opened for it. The run's machine is the sub-state machine; leaving the
///     lobby ends the hunt, and keeps the run for a resume.
/// </summary>
public class StateMasterHunting : MasterState
{
	private readonly CommandAthStop _stopCommand = new();

	private CommandAthBroken _brokenCommand;

	private bool _shuttingDown;

	/// <summary><paramref name="resume" /> is the run left behind to carry on, or null for a fresh run.</summary>
	public StateMasterHunting(AthMasterController controller, Gamemode gamemode, RunSnapshot resume)
		: base(controller)
	{
		Gamemode = gamemode;
		AthController = new AthController(controller.Services, gamemode, resume);
	}

	public static bool IsActive { get; private set; }

	public Gamemode Gamemode { get; }

	public AthController AthController { get; }

	public override StateMachineBase SubStateMachine => AthController;

	public override void Enter()
	{
		IsActive = true;
		AthMaster.Services.LoadingBackdrop.Cover();
		RacingApi.RoundStarted += GameHud.MakeRoom;
		SubStateMachine.StateMachineFinished += Stop;
		ChatCommandApi.RegisterLocalChatCommand(_stopCommand);
		AthMaster.Services.GameState.BecameRacing += RegisterBrokenCommand;
		AthMaster.Services.GameState.StoppedRacing += UnregisterBrokenCommand;

		if (GameStateObserver.IsRacing)
		{
			RegisterBrokenCommand();
		}

		GameHud.MakeRoom();
		PlayerManager.Instance.currentMaster.OnlineGameplayUI.ChatUI.ClearChat();
		AthMaster.Services.Results.Close();
		AthMaster.Services.Recap.Hide();
		AthMaster.Services.PublishRun(AthController);
		AthMaster.Services.FadeInHud();
		AthController.StartTimer();
		FrogNotification.Success($"{Gamemode.DisplayName} started");
	}

	public override void Exit()
	{
		IsActive = false;
		AthMaster.Services.ReplaySaves.Flush();
		AthMaster.Services.LoadingBackdrop.Uncover();
		GameHud.Restore();
		AnnounceEnd();
		AthMaster.Services.PublishRun(null);
		AthController.StopTimer();
		AthMaster.Services.CardPick.Hide();
		AthController.Dispose();
		RacingApi.RoundStarted -= GameHud.MakeRoom;
		SubStateMachine.StateMachineFinished -= Stop;
		AthMaster.Services.GameState.BecameRacing -= RegisterBrokenCommand;
		AthMaster.Services.GameState.StoppedRacing -= UnregisterBrokenCommand;
		UnregisterBrokenCommand();
		ChatCommandApi.UnregisterLocalChatCommand(_stopCommand);
	}

	public override void OnLocationChanged()
	{
		if (GameStateObserver.LobbyId == AthMaster.OwnLobbyId)
		{
			return;
		}

		Logger.LogInfo("StateMasterHunting: The player left the hunt's lobby, keeping the run for a resume.");
		AthController.Abandoned = true;
		Stop();
	}

	public override void OnStartRequested()
	{
		FrogNotification.Warn("ATH is already running");
	}

	public override void OnResumeRequested()
	{
		OnStartRequested();
	}

	public override void OnCommunityStartRequested()
	{
		OnStartRequested();
	}

	/// <summary>
	///     A restart is a new run in the lobby the hunt already has. Only when that lobby is gone does it open a
	///     new one, the same way a start does.
	/// </summary>
	public override void OnRestartRequested()
	{
		if (AthMaster.Services.Duel.Controls.MustAsk(DuelAsk.Restart))
		{
			return;
		}

		if (AthController.Ctx.Settings.Duel && AthMaster.Services.Duel.Phase != DuelPhase.Starting)
		{
			FrogNotification.Warn("This duel is over");
			return;
		}

		_shuttingDown = true;
		AthController.Restarted = true;

		if (GameStateObserver.LobbyId != AthMaster.OwnLobbyId)
		{
			Controller.TransitionTo(new StateMasterConnectingToServer(AthMaster, Gamemode, null, LobbyPurpose.Hunt));

			return;
		}

		AthMaster.Services.Loading.Show("Restarting the hunt");
		AthMaster.Services.Loading.ShowWelcome(Gamemode);
		AthMaster.Services.Loading.Reveal();
		Controller.TransitionTo(new StateMasterWaitingForRace(AthMaster, Gamemode, null));
	}

	/// <summary>A duel ends for both at once if the opponent agrees.</summary>
	public override void OnStopRequested()
	{
		if (AthMaster.Services.Duel.Controls.MustAsk(DuelAsk.End))
		{
			return;
		}

		Stop();
	}

	/// <summary>The hunt is over and saved, so it ends without a word.</summary>
	public override void OnDuelSpectateRequested()
	{
		_shuttingDown = true;
		AthController.Restarted = true;
		base.OnDuelSpectateRequested();
	}

	/// <summary>Adjust UI opens over the hunt, in its lobby.</summary>
	public override void OnAdjustUiRequested()
	{
		AthMaster.Services.AdjustUi.Open(true);
	}

	/// <summary>The game closing ends the hunt the way leaving its lobby does: the run is kept for a resume.</summary>
	public override void OnShutdown()
	{
		AthController.Abandoned = true;
	}

	public override void OnSkipBrokenRequested()
	{
		if (AthController.Ctx.CurrentLevel == null || AthMaster.Services.Duel.Controls.MustAsk(DuelAsk.Broken))
		{
			return;
		}

		AthController.Ctx.CurrentLevel.MarkBroken("Marked by user");
		ChatApi.SendMessage("/fs");
	}

	/// <summary>
	///     /ath broken exists only while a level is being raced, which is the same condition the
	///     Broken button is drawn enabled under. Between levels there is nothing to write off, so
	///     the command is gone rather than inert.
	/// </summary>
	private void RegisterBrokenCommand()
	{
		if (_brokenCommand != null)
		{
			return;
		}

		_brokenCommand = new CommandAthBroken();
		ChatCommandApi.RegisterLocalChatCommand(_brokenCommand);
	}

	private void UnregisterBrokenCommand()
	{
		if (_brokenCommand == null)
		{
			return;
		}

		ChatCommandApi.UnregisterLocalChatCommand(_brokenCommand);
		_brokenCommand = null;
	}

	/// <summary>A restart says for itself what became of the hunt.</summary>
	private void AnnounceEnd()
	{
		if (AthController.Restarted)
		{
			return;
		}

		FrogNotification.Info(CanResume() ? "Hunt kept - resume it in the ATH menu" : "Hunt stopped");
	}

	/// <summary>Not a hunt left in overtime: that is over, and the state after this one says so.</summary>
	private bool CanResume()
	{
		return AthController.Abandoned && !AthMaster.Services.Snapshots.TimeIsUp;
	}

	private void Stop()
	{
		if (_shuttingDown)
		{
			return;
		}

		_shuttingDown = true;
		AthMaster.Services.Loading.Hide();
		AthMaster.FollowGame();
	}
}
