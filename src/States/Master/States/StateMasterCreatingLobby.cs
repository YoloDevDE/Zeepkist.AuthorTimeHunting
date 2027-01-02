using System;
using System.Threading;
using System.Threading.Tasks;
using AuthorTimeHunting.Community;
using AuthorTimeHunting.Entities;
using AuthorTimeHunting.Enums;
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
///     Opens the lobby the hunt runs in: a private one for a singleplayer hunt, a public one for a Community Medal
///     Hunt. Privacy is set at creation and again once the lobby exists; the game scene is only loaded here when the
///     online menu is not on screen. From the moment the lobby stands it is the hunt's own, and leaving it cancels
///     the start.
/// </summary>
public class StateMasterCreatingLobby : MasterState
{
	private const string _lobbyName = "Author Time Hunting";

	private const int _maxPlayers = 16;

	/// <summary>A Community Medal Hunt takes anyone who comes: the most a lobby holds.</summary>
	private const int _communityMaxPlayers = 64;

	private const string _gameScene = "GameScene";

	private static readonly TimeSpan _timeout = TimeSpan.FromSeconds(30);

	/// <summary>The first level of a fresh lobby still has to be downloaded and built.</summary>
	private static readonly TimeSpan _levelTimeout = TimeSpan.FromSeconds(60);

	/// <summary>
	///     A fresh lobby is only ready to be taken over once its first round starts.
	/// </summary>
	private static readonly TimeSpan _roundTimeout = TimeSpan.FromSeconds(60);

	private readonly CancellationTokenSource _cts = new();
	private readonly Gamemode _gamemode;

	/// <summary>
	///     A Community Medal Hunt's lobby is public, unless its rules make it private. A singleplayer hunt is a lobby of
	///     one, so it is never public - at creation and again afterwards.
	/// </summary>
	private readonly bool _isPublic;

	/// <summary>A Community Medal Hunt: its lobby gets the community name and the Lobby Setup.</summary>
	private readonly bool _multiplayer;

	private readonly LobbyPurpose _purpose;

	private readonly RunSnapshot _resume;

	private bool _left;

	private bool _roundStarted;

	/// <summary><paramref name="gamemode" /> is null when the lobby is for no hunt.</summary>
	public StateMasterCreatingLobby(AthMasterController controller, Gamemode gamemode, RunSnapshot resume, LobbyPurpose purpose)
		: base(controller)
	{
		_gamemode = gamemode;
		_resume = resume;
		_purpose = purpose;
		_multiplayer = purpose == LobbyPurpose.Community;
		_isPublic = _multiplayer && controller.Services.Gamemodes.Setup.Lobby == LobbyKind.Public;
	}

	/// <summary>Loads the scene a lobby is played in, unless the online menu is on screen and does it by itself.</summary>
	public static void EnterTheGameScene()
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

	public override async void Enter()
	{
		AthMaster.OwnLobbyId = null;
		RacingApi.RoundStarted += OnRoundStarted;

		AthMaster.Services.Silence.Silence();
		AthMaster.Services.Loading.Show(_isPublic ? "Opening a public lobby" : "Opening a private lobby");
		AthMaster.Services.Loading.Step("Creating lobby");
		ShowWelcome();

		try
		{
			Finish(await Create());
		}
		catch (OperationCanceledException)
		{
		}
		catch (Exception e)
		{
			Logger.LogFatal($"StateMasterCreatingLobby: {e.Message}\n{e.StackTrace}");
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

	public override void OnAdjustUiRequested()
	{
		OnStartRequested();
	}

	public override void OnCommunityStartRequested()
	{
		OnStartRequested();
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

	private static bool IsNewLobby(string previousLobbyId)
	{
		return GameStateObserver.LobbyId != null && GameStateObserver.LobbyId != previousLobbyId;
	}

	private string CommunityLobbyName()
	{
		GamemodeRegistry gamemodes = AthMaster.Services.Gamemodes;

		return CommunityBroadcast.LobbyName(gamemodes.CodeOf(gamemodes.Setup));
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
		ZeepkistNetwork.CreateLobby(
			_multiplayer ? CommunityLobbyName() : _lobbyName,
			_multiplayer ? _communityMaxPlayers : _maxPlayers,
			_isPublic
		);

		if (!await Wait.UntilAsync(() => ZeepkistNetwork.IsConnectedToGame && IsNewLobby(previousLobbyId), _timeout, _cts.Token))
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
			FrogNotification.Error("Could not open a lobby");
			AthMaster.FollowGame();

			return;
		}

		if (_multiplayer)
		{
			Controller.TransitionTo(new StateMasterLobbySetup(AthMaster));
			return;
		}

		// A Community Hunt's lobby makes its rounds a day long on the Lobby Setup; a lobby of your own does it here.
		AthMaster.Services.Playlist.UseDayLongRounds();

		if (_purpose == LobbyPurpose.DuelMeeting)
		{
			AthMaster.Services.LoadingBackdrop.Uncover();
			AthMaster.Services.Loading.Hide();
			AthMaster.FollowGame();
			AthMaster.Services.Duel.ChooseHere();
			return;
		}

		if (_purpose == LobbyPurpose.AdjustUi)
		{
			AthMaster.Services.LoadingBackdrop.Uncover();
			AthMaster.Services.Loading.Hide();
			Controller.TransitionTo(new StateMasterAdjustingUi(AthMaster));
			return;
		}

		Controller.TransitionTo(new StateMasterWaitingForRace(AthMaster, _gamemode, _resume));
	}

	private void HideFromTheRoomList()
	{
		ZeepkistLobby lobby = ZeepkistNetwork.CurrentLobby;

		if (_isPublic || lobby == null || !lobby.IsPublic)
		{
			return;
		}

		lobby.IsPublic = _isPublic;

		ZeepkistNetwork.NetworkClient?.SendPacket(new ChangeLobbyVisibilityPacket { Visiblity = _isPublic });
	}

	/// <summary>
	///     From the first round on every sound belongs to the hunt, so the game is unmuted here, and the Start
	///     Window opens over the lobby. <see cref="Exit" /> unmutes too, so a canceled start never leaves the game
	///     silent.
	/// </summary>
	private void OnRoundStarted()
	{
		_roundStarted = true;
		AthMaster.Services.Playlist.StartRateLimit();
		AthMaster.Services.Silence.Restore();
		AthMaster.Services.Loading.Reveal();
	}

	/// <summary>The Start Window is for a new hunt: a resumed one goes on by itself, and a lobby without a hunt has none.</summary>
	private void ShowWelcome()
	{
		if (_gamemode == null)
		{
			return;
		}

		if (_resume != null)
		{
			AthMaster.Services.Loading.Continue();
			return;
		}

		AthMaster.Services.Loading.ShowWelcome(_gamemode);
	}
}
