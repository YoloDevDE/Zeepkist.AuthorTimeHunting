using System;
using System.Threading.Tasks;
using AuthorTimeHunting.Entities;
using AuthorTimeHunting.Gamemodes;
using AuthorTimeHunting.Service;
using AuthorTimeHunting.States.Master.StateMachine;
using AuthorTimeHunting.Util;

namespace AuthorTimeHunting.States.Master.States;

/// <summary>
///     The hunt's own lobby stands and the hunt is picked, but the race is not running yet. Leaving the lobby
///     cancels the start, so a hunt can never begin anywhere else.
/// </summary>
public class StateMasterWaitingForRace : MasterState
{
	private readonly Gamemode _gamemode;
	private readonly RunSnapshot _resume;

	private bool _left;

	public StateMasterWaitingForRace(AthMasterController controller, Gamemode gamemode, RunSnapshot resume)
		: base(controller)
	{
		_gamemode = gamemode;
		_resume = resume;
	}

	public override void Enter()
	{
		AthMaster.Services.GameState.BecameRacing += BeginRun;
		BeginIfAlreadyRacing();
	}

	public override void Exit()
	{
		_left = true;
		AthMaster.Services.GameState.BecameRacing -= BeginRun;
	}

	public override void OnLocationChanged()
	{
		if (GameStateObserver.LobbyId == AthMaster.OwnLobbyId)
		{
			return;
		}

		Logger.LogInfo("StateMasterWaitingForRace: The player left the hunt's lobby, cancelling the start.");
		OnStopRequested();
	}

	public override void OnStartRequested()
	{
		FrogNotification.Warn("ATH is already starting");
	}

	public override void OnResumeRequested()
	{
		OnStartRequested();
	}

	public override void OnCommunityStartRequested()
	{
		OnStartRequested();
	}

	public override void OnAdjustUiRequested()
	{
		OnStartRequested();
	}

	public override void OnStopRequested()
	{
		AthMaster.Services.LoadingBackdrop.Uncover();
		AthMaster.Services.Loading.Hide();
		FrogNotification.Info("Start cancelled");
		AthMaster.FollowGame();
	}

	/// <summary>
	///     BecameRacing usually fired already while the lobby was built. Waits a frame so it does not
	///     transition from inside Enter.
	/// </summary>
	private async void BeginIfAlreadyRacing()
	{
		await Task.Yield();

		if (_left || !GameStateObserver.IsRacing)
		{
			return;
		}

		try
		{
			BeginRun();
		}
		catch (Exception e)
		{
			Logger.LogError($"StateMasterWaitingForRace: Could not start the run: {e.Message}\n{e.StackTrace}");
		}
	}

	private void BeginRun()
	{
		if (!IsHudReady())
		{
			return;
		}

		Logger.LogInfo($"StateMasterWaitingForRace: Race is running, starting the {_gamemode.Id} run.");
		Controller.TransitionTo(new StateMasterHunting(AthMaster, _gamemode, _resume));
	}

	private static bool IsHudReady()
	{
		if (PlayerManager.Instance == null || PlayerManager.Instance.currentMaster == null ||
		    PlayerManager.Instance.currentMaster.OnlineGameplayUI == null)
		{
			FrogNotification.Warn("Online HUD not ready yet, try again in a moment");
			return false;
		}

		return true;
	}
}
