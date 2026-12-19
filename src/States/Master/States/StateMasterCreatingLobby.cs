using System;
using System.Threading;
using System.Threading.Tasks;
using AuthorTimeHunting.Entities;
using AuthorTimeHunting.Gamemodes;
using AuthorTimeHunting.Service;
using AuthorTimeHunting.States.Master.StateMachine;
using AuthorTimeHunting.Util;
using UnityEngine.SceneManagement;
using ZeepkistClient;
using ZeepkistNetworking;
using ZeepSDK.Racing;
using Object = UnityEngine.Object;

namespace AuthorTimeHunting.States.Master.States;

/// <summary>
///     Opens the private lobby the hunt runs in. Privacy is set at creation and again once the
///     lobby exists; the game scene is only loaded here when the online menu is not on screen. From the moment
///     the lobby stands it is the hunt's own, and leaving it cancels the start.
/// </summary>
public class StateMasterCreatingLobby : MasterState
{
	private const string _lobbyName = "Author Time Hunting";

	private const int _maxPlayers = 16;

	/// <summary>A hunt is a lobby of one, so it is never public - at creation and again afterwards.</summary>
	private const bool _isPublic = false;

	private const string _gameScene = "GameScene";

	private static readonly TimeSpan _timeout = TimeSpan.FromSeconds(30);

	/// <summary>The first level of a fresh lobby still has to be downloaded and built.</summary>
	private static readonly TimeSpan _levelTimeout = TimeSpan.FromSeconds(60);

	/// <summary>
	///     A fresh lobby is only ready to be taken over once its first round starts.
	/// </summary>
	private static readonly TimeSpan _roundTimeout = TimeSpan.FromSeconds(60);

	private readonly CancellationTokenSource _cts = new();
	private readonly IGamemode _gamemode;
	private readonly RunSnapshot _resume;

	private bool _left;

	private bool _roundStarted;

	public StateMasterCreatingLobby(AthMasterController controller, IGamemode gamemode, RunSnapshot resume)
		: base(controller)
	{
		_gamemode = gamemode;
		_resume = resume;
	}

	public override async void Enter()
	{
		AthMaster.OwnLobbyId = null;
		RacingApi.RoundStarted += OnRoundStarted;

		AthMaster.Services.Silence.Silence();
		AthMaster.Services.Loading.Show("Opening a private lobby");
		AthMaster.Services.Loading.ShowWelcome(_gamemode, _resume);
		AthMaster.Services.Loading.Step("Creating lobby");

		try
		{
			Finish(await Create());
		}
		catch (OperationCanceledException)
		{
		}
		catch (Exception e)
		{
			Logger.LogError($"StateMasterCreatingLobby: {e.Message}\n{e.StackTrace}");
			Finish(false);
		}
	}

	public override void Exit()
	{
		_left = true;
		RacingApi.RoundStarted -= OnRoundStarted;
		AthMaster.Services.Silence.Restore();
		_cts.Cancel();
		_cts.Dispose();
	}

	/// <summary>Moves before the lobby stands are the connect settling; after that only the own lobby counts.</summary>
	public override void OnLocationChanged()
	{
		if (AthMaster.OwnLobbyId == null || GameStateObserver.LobbyId == AthMaster.OwnLobbyId)
		{
			return;
		}

		Logger.LogInfo("StateMasterCreatingLobby: The player left the new lobby, cancelling the start.");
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

	public override void OnStopRequested()
	{
		AthMaster.Services.LoadingBackdrop.Uncover();
		AthMaster.Services.Loading.Hide();
		FrogNotification.Info("Start cancelled");
		AthMaster.FollowGame();
	}

	/// <summary>
	///     From the first round on every sound belongs to the hunt, so the game is unmuted here, and the Start
	///     Window opens over the lobby. <see cref="Exit" /> unmutes too, so a cancelled start never leaves the game
	///     silent.
	/// </summary>
	private void OnRoundStarted()
	{
		_roundStarted = true;
		AthMaster.Services.Playlist.StartRateLimit();
		AthMaster.Services.Silence.Restore();
		AthMaster.Services.Loading.Reveal();
	}

	private static void HideFromTheRoomList()
	{
		ZeepkistLobby lobby = ZeepkistNetwork.CurrentLobby;

		if (lobby == null || !lobby.IsPublic)
		{
			return;
		}

		lobby.IsPublic = _isPublic;

		ZeepkistNetwork.NetworkClient?.SendPacket(new ChangeLobbyVisibilityPacket { Visiblity = _isPublic });
	}

	private static bool IsNewLobby(string previousLobbyId)
	{
		return GameStateObserver.LobbyId != null && GameStateObserver.LobbyId != previousLobbyId;
	}

	private static void EnterTheGameScene()
	{
		if (Object.FindObjectOfType<LobbyManager>() != null)
		{
			return;
		}

		if (PlayerManager.Instance != null)
		{
			PlayerManager.Instance.singlePlayer = true;
			PlayerManager.Instance.amountOfPlayers = 1;
		}

		SceneManager.LoadScene(_gameScene);
	}

	private async Task<bool> Create()
	{
		if (!await Wait.UntilAsync(() => GameStateObserver.IsOnLobbyServer, _timeout, _cts.Token))
		{
			Logger.LogWarning("StateMasterCreatingLobby: Not on the lobby server, no lobby can be created.");

			return false;
		}

		// The game keeps the lobby it last left until the new one replaces it, so that id is never ours.
		string previousLobbyId = ZeepkistNetwork.CurrentLobby?.ID;
		ZeepkistNetwork.CreateLobby(_lobbyName, _maxPlayers, _isPublic);

		if (!await Wait.UntilAsync(() => ZeepkistNetwork.IsConnectedToGame && IsNewLobby(previousLobbyId), _timeout,
			    _cts.Token))
		{
			return false;
		}

		AthMaster.OwnLobbyId = GameStateObserver.LobbyId;
		HideFromTheRoomList();
		AthMaster.Services.Loading.Step("Loading the lobby level");
		EnterTheGameScene();

		if (!await Wait.UntilAsync(() => GameStateObserver.IsLevelReady, _levelTimeout, _cts.Token))
		{
			Logger.LogWarning("StateMasterCreatingLobby: The lobby is up but no level is running yet.");
		}

		AthMaster.Services.Loading.Step("Waiting for the round");

		if (!await Wait.UntilAsync(() => _roundStarted, _roundTimeout, _cts.Token))
		{
			Logger.LogWarning("StateMasterCreatingLobby: No round start arrived, handing over anyway.");
		}

		AthMaster.Services.Loading.Step("Fetching levels");

		return GameStateObserver.LobbyId == AthMaster.OwnLobbyId;
	}

	private void Finish(bool created)
	{
		if (_left)
		{
			return;
		}

		if (!created)
		{
			AthMaster.Services.LoadingBackdrop.Uncover();
			AthMaster.Services.Loading.Hide();
			FrogNotification.Error("Could not open a lobby, the hunt did not start");
			AthMaster.FollowGame();

			return;
		}

		Controller.TransitionTo(new StateMasterWaitingForRace(AthMaster, _gamemode, _resume));
	}
}
