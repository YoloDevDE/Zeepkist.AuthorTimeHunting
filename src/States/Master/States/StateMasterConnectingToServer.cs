using System;
using System.Threading;
using System.Threading.Tasks;
using AuthorTimeHunting.Entities;
using AuthorTimeHunting.Enums;
using AuthorTimeHunting.Gamemodes;
using AuthorTimeHunting.Service;
using AuthorTimeHunting.States.Master.StateMachine;
using AuthorTimeHunting.Util;
using UnityEngine.SceneManagement;
using ZeepkistClient;

namespace AuthorTimeHunting.States.Master.States;

/// <summary>
///     Gets the client onto the lobby server so the hunt can host its own lobby. Any existing connection is
///     dropped first. Done once the server knows who the player is, whoever made the connection - leaving a lobby
///     makes the game connect back on its own, and that one counts as well.
/// </summary>
public class StateMasterConnectingToServer : MasterState
{
	private const string _onlineLobbyScene = "Online Lobby";

	private const string _reason = "Author Time Hunting is opening its own lobby";

	private static readonly TimeSpan _timeout = TimeSpan.FromSeconds(30);

	/// <summary>
	///     How long the game gets to settle after leaving a lobby. A new lobby asked for right away can come up
	///     before the game has let go of the old one.
	/// </summary>
	private static readonly TimeSpan _settleTime = TimeSpan.FromSeconds(3);

	/// <summary>
	///     How long the game gets to connect back on its own after leaving a lobby. A second connection next to its own
	///     throws inside the game.
	/// </summary>
	private static readonly TimeSpan _gameConnectTime = TimeSpan.FromSeconds(10);

	private readonly CancellationTokenSource _cts = new();
	private readonly Gamemode _gamemode;
	private readonly LobbyPurpose _purpose;
	private readonly RunSnapshot _resume;

	private bool _left;

	/// <summary>
	///     <paramref name="resume" /> is the run left behind to carry on, or null for a fresh run.
	///     <paramref name="gamemode" /> is null when the lobby is for no hunt.
	/// </summary>
	public StateMasterConnectingToServer(
		AthMasterController controller,
		Gamemode gamemode,
		RunSnapshot resume,
		LobbyPurpose purpose
	)
		: base(controller)
	{
		_gamemode = gamemode;
		_resume = resume;
		_purpose = purpose;
	}

	public override async void Enter()
	{
		AthMaster.Services.CloseMenus();
		AthMaster.Services.LoadingBackdrop.Cover();
		AthMaster.Services.Loading.Show("Leaving the lobby");

		try
		{
			Finish(await Connect());
		}
		catch (OperationCanceledException)
		{
		}
		catch (Exception e)
		{
			Logger.LogFatal($"StateMasterConnectingToServer: {e.Message}\n{e.StackTrace}");
			Finish(false);
		}
	}

	public override void Exit()
	{
		_left = true;
		_cts.Cancel();
		_cts.Dispose();
	}

	public override void OnAdjustUiRequested()
	{
		OnStartRequested();
	}

	public override void OnCommunityStartRequested()
	{
		OnStartRequested();
	}

	/// <summary>Leaving the old lobby is this state's own doing, so a move of the player is expected here.</summary>
	public override void OnLocationChanged()
	{
	}

	public override void OnReconnectRequested()
	{
		OnStartRequested();
	}

	public override void OnResumeRequested()
	{
		OnStartRequested();
	}

	public override void OnStartRequested()
	{
		FrogNotification.Warn("ATH is already starting");
	}

	public override void OnStopRequested()
	{
		AthMaster.Services.LoadingBackdrop.Uncover();
		AthMaster.Services.Loading.Hide();
		FrogNotification.Info("Start canceled");
		AthMaster.FollowGame();
	}

	/// <summary>
	///     After a lobby the game may be back on the lobby server before anyone sees it disconnected, so being out of the
	///     lobby is enough there.
	/// </summary>
	private static bool IsDisconnected(bool leftLobby)
	{
		return !ZeepkistNetwork.IsConnected || (leftLobby && !GameStateObserver.IsInOnlineLobby);
	}

	/// <summary>
	///     Connects through the network manager from any scene; loading the online menu is the
	///     fallback when the manager does not exist yet.
	/// </summary>
	private static void StartConnecting()
	{
		if (NetworkClientManager.Instance != null)
		{
			NetworkClientManager.Instance.ConnectToMasterServer();
			return;
		}

		Logger.LogWarning("StateMasterConnectingToServer: No network manager, going through the online menu.");
		SceneManager.LoadScene(_onlineLobbyScene);
	}

	private async Task<bool> Connect()
	{
		bool leftLobby = GameStateObserver.IsInOnlineLobby;

		ZeepkistNetwork.Disconnect(_reason);

		if (!await Wait.UntilAsync(() => IsDisconnected(leftLobby), _timeout, _cts.Token))
		{
			return false;
		}

		AthMaster.Services.Loading.Show("Connecting to the lobby server");

		if (leftLobby && await Wait.UntilAsync(() => GameStateObserver.IsOnLobbyServer, _gameConnectTime, _cts.Token))
		{
			await Task.Delay(_settleTime, _cts.Token);
			return true;
		}

		StartConnecting();

		return await Wait.UntilAsync(() => GameStateObserver.IsOnLobbyServer, _timeout, _cts.Token);
	}

	private void Finish(bool connected)
	{
		if (_left)
		{
			return;
		}

		if (!connected)
		{
			AthMaster.Services.LoadingBackdrop.Uncover();
			AthMaster.Services.Loading.Hide();
			FrogNotification.Error("Could not reach the lobby server");
			AthMaster.FollowGame();

			return;
		}

		if (_purpose == LobbyPurpose.DuelReturn)
		{
			Controller.TransitionTo(new StateMasterJoiningLobby(AthMaster, AthMaster.Services.Duel.ReturnLobbyId, _purpose));
			return;
		}

		if (_purpose == LobbyPurpose.Reconnect)
		{
			Controller.TransitionTo(
				new StateMasterJoiningLobby(AthMaster, AthMaster.Services.CommunityRun.LeftLobbyId, _purpose)
			);
			return;
		}

		if (_purpose == LobbyPurpose.DuelSpectate)
		{
			Controller.TransitionTo(new StateMasterJoiningLobby(AthMaster, AthMaster.Services.Duel.Spectator.LobbyId, _purpose));
			return;
		}

		Controller.TransitionTo(new StateMasterCreatingLobby(AthMaster, _gamemode, _resume, _purpose));
	}
}
