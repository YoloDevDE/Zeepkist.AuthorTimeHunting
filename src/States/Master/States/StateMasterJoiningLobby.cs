using System;
using System.Threading;
using System.Threading.Tasks;
using AuthorTimeHunting.Enums;
using AuthorTimeHunting.Service;
using AuthorTimeHunting.States.Master.StateMachine;
using AuthorTimeHunting.Util;
using ZeepkistClient;
using ZeepkistNetworking;

namespace AuthorTimeHunting.States.Master.States;

/// <summary>
///     Joins a lobby by its id from the lobby server, for the way back after a duel or into a hunt, or to watch an opponent. ATH
///     leaves it
///     alone from there.
/// </summary>
public class StateMasterJoiningLobby(AthMasterController controller, string lobbyId, LobbyPurpose purpose)
	: MasterState(controller)
{
	private static readonly TimeSpan _timeout = TimeSpan.FromSeconds(30);

	/// <summary>The level the lobby is on still has to be downloaded and built.</summary>
	private static readonly TimeSpan _levelTimeout = TimeSpan.FromSeconds(60);

	private readonly CancellationTokenSource _cts = new();

	private bool _left;

	private bool _refused;

	private string Title =>
		purpose switch
		{
			LobbyPurpose.DuelSpectate => "Joining your opponent",
			LobbyPurpose.Reconnect => "Going back to your hunt",
			_ => "Going back to the lobby",
		};

	private string Problem =>
		purpose switch
		{
			LobbyPurpose.DuelSpectate => "Could not join your opponent",
			LobbyPurpose.Reconnect => "Could not join the lobby of your hunt. Try again, or end the hunt if the lobby is gone",
			_ => "The lobby the duel began in is gone",
		};

	public override async void Enter()
	{
		ZeepkistNetwork.JoinLobbyFailed += OnJoinFailed;
		AthMaster.Services.Loading.Show(Title);

		try
		{
			Finish(await Join());
		}
		catch (OperationCanceledException)
		{
		}
		catch (Exception e)
		{
			Logger.LogFatal($"StateMasterJoiningLobby: {e.Message}\n{e.StackTrace}");
			Finish(false);
		}
	}

	public override void Exit()
	{
		_left = true;
		ZeepkistNetwork.JoinLobbyFailed -= OnJoinFailed;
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

	public override void OnDuelLobbyRequested()
	{
		OnStartRequested();
	}

	/// <summary>Getting into the lobby is this state's own doing.</summary>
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
		FrogNotification.Warn("ATH is still joining the lobby");
	}

	public override void OnStopRequested()
	{
		Close();
	}

	private void Close()
	{
		AthMaster.Services.LoadingBackdrop.Uncover();
		AthMaster.Services.Loading.Hide();
		AthMaster.FollowGame();
	}

	private void Finish(bool joined)
	{
		if (_left)
		{
			return;
		}

		if (!joined)
		{
			FrogNotification.Error(Problem);
		}

		Close();
	}

	private async Task<bool> Join()
	{
		ZeepkistNetwork.JoinLobby(lobbyId);

		if (!await Wait.UntilAsync(() => _refused || GameStateObserver.LobbyId == lobbyId, _timeout, _cts.Token) || _refused)
		{
			return false;
		}

		StateMasterCreatingLobby.EnterTheGameScene();
		await Wait.UntilAsync(() => GameStateObserver.IsLevelReady, _levelTimeout, _cts.Token);

		return true;
	}

	private void OnJoinFailed(JoinLobbyResult reason)
	{
		Logger.LogWarning($"StateMasterJoiningLobby: The server did not let the player in: {reason}.");
		_refused = true;
	}
}
