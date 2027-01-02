using AuthorTimeHunting.Commands;
using AuthorTimeHunting.Enums;
using AuthorTimeHunting.Service;
using AuthorTimeHunting.States.Master.States;

namespace AuthorTimeHunting.States.Master.StateMachine;

/// <summary>
///     The mod's view of the whole game: where the player is, and whether a hunt is being started or run there.
///     It subscribes to the requests and the player's moves once and forwards them, so states can never leak a
///     handler. A hunt only lives in the lobby ATH opened itself.
/// </summary>
public class AthMasterController : StateMachineBase
{
	public AthMasterController(ModServices services)
	{
		Services = services;

		AthRequests.StartRequested += OnStartRequested;
		AthRequests.DuelStartRequested += OnDuelStartRequested;
		AthRequests.DuelLobbyRequested += OnDuelLobbyRequested;
		AthRequests.DuelReturnRequested += OnDuelReturnRequested;
		AthRequests.ReconnectRequested += OnReconnectRequested;
		AthRequests.DuelSpectateRequested += OnDuelSpectateRequested;
		AthRequests.CommunityStartRequested += OnCommunityStartRequested;
		AthRequests.CommunityLobbyRequested += OnCommunityLobbyRequested;
		AthRequests.CommunityTakeOverRequested += OnCommunityTakeOverRequested;
		AthRequests.ResumeRequested += OnResumeRequested;
		AthRequests.RestartRequested += OnRestartRequested;
		AthRequests.StopRequested += OnStopRequested;
		AthRequests.SkipBrokenRequested += OnSkipBrokenRequested;
		AthRequests.AdjustUiRequested += OnAdjustUiRequested;
		services.GameState.LocationChanged += OnLocationChanged;
	}

	public ModServices Services { get; }

	/// <summary>The id of the lobby ATH opened for the current start or hunt, or null when there is none.</summary>
	public string OwnLobbyId { get; set; }

	public override StateBase InitialState => StateForLocation();

	public override StateBase FinalState => StateForLocation();

	private MasterState Current => CurrentState as MasterState;

	/// <summary>Lets go of every request and ends whatever is running, a hunt included, the way leaving it would.</summary>
	public void Dispose()
	{
		Current?.OnShutdown();
		AthRequests.StartRequested -= OnStartRequested;
		AthRequests.DuelStartRequested -= OnDuelStartRequested;
		AthRequests.DuelLobbyRequested -= OnDuelLobbyRequested;
		AthRequests.DuelReturnRequested -= OnDuelReturnRequested;
		AthRequests.ReconnectRequested -= OnReconnectRequested;
		AthRequests.DuelSpectateRequested -= OnDuelSpectateRequested;
		AthRequests.CommunityStartRequested -= OnCommunityStartRequested;
		AthRequests.CommunityLobbyRequested -= OnCommunityLobbyRequested;
		AthRequests.CommunityTakeOverRequested -= OnCommunityTakeOverRequested;
		AthRequests.ResumeRequested -= OnResumeRequested;
		AthRequests.RestartRequested -= OnRestartRequested;
		AthRequests.StopRequested -= OnStopRequested;
		AthRequests.SkipBrokenRequested -= OnSkipBrokenRequested;
		AthRequests.AdjustUiRequested -= OnAdjustUiRequested;
		Services.GameState.LocationChanged -= OnLocationChanged;
		StopGracefully();
	}

	/// <summary>Drops any claim on a lobby and moves to the state of wherever the player is now.</summary>
	public void FollowGame()
	{
		OwnLobbyId = null;
		Services.Duel.DropStart();
		Services.Duel.Spectator.Settle();
		StateBase next = StateForLocation();

		if (CurrentState != null && CurrentState.GetType() == next.GetType())
		{
			return;
		}

		TransitionTo(next);
	}

	private void OnAdjustUiRequested()
	{
		Current?.OnAdjustUiRequested();
	}

	private void OnCommunityLobbyRequested()
	{
		Current?.OnCommunityLobbyRequested();
	}

	private void OnCommunityStartRequested()
	{
		Current?.OnCommunityStartRequested();
	}

	private void OnCommunityTakeOverRequested()
	{
		Current?.OnCommunityTakeOverRequested();
	}

	private void OnDuelLobbyRequested()
	{
		Current?.OnDuelLobbyRequested();
	}

	private void OnDuelReturnRequested()
	{
		Current?.OnDuelReturnRequested();
	}

	private void OnDuelSpectateRequested()
	{
		Current?.OnDuelSpectateRequested();
	}

	private void OnDuelStartRequested()
	{
		Current?.OnDuelStartRequested();
	}

	private void OnLocationChanged()
	{
		Current?.OnLocationChanged();
	}

	private void OnReconnectRequested()
	{
		Current?.OnReconnectRequested();
	}

	private void OnRestartRequested()
	{
		Current?.OnRestartRequested();
	}

	private void OnResumeRequested()
	{
		Current?.OnResumeRequested();
	}

	private void OnSkipBrokenRequested()
	{
		Current?.OnSkipBrokenRequested();
	}

	private void OnStartRequested()
	{
		Current?.OnStartRequested();
	}

	private void OnStopRequested()
	{
		Current?.OnStopRequested();
	}

	/// <summary>Any lobby reached this way is foreign - the own one is only ever entered by starting a hunt.</summary>
	private StateBase StateForLocation()
	{
		return GameStateObserver.Location switch
		{
			GameLocation.MainMenu => new StateMasterMainMenu(this),
			GameLocation.OnlineMenu => new StateMasterOnlineMenu(this),
			GameLocation.Editor => new StateMasterEditor(this),
			GameLocation.Lobby => new StateMasterForeignLobby(this),
			_ => new StateMasterOffline(this),
		};
	}
}
