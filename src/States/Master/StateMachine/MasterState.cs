using AuthorTimeHunting.Entities;
using AuthorTimeHunting.Enums;
using AuthorTimeHunting.Gamemodes;
using AuthorTimeHunting.States.Ath;
using AuthorTimeHunting.States.Master.States;
using AuthorTimeHunting.Util;

namespace AuthorTimeHunting.States.Master.StateMachine;

/// <summary>
///     A state of the master machine with one overridable method per request and per move of the player,
///     forwarded by <see cref="AthMasterController" />. By default it follows the game and starts on request.
/// </summary>
public abstract class MasterState : StateBase
{
	private const float _timedOutSeconds = 6f;

	protected MasterState(AthMasterController controller)
		: base(controller)
	{
		AthMaster = controller;
	}

	public AthMasterController AthMaster { get; }

	/// <summary>Without a hunt, Adjust UI opens a private lobby of its own, the way a start does.</summary>
	public virtual void OnAdjustUiRequested()
	{
		Controller.TransitionTo(new StateMasterConnectingToServer(AthMaster, null, null, LobbyPurpose.AdjustUi));
	}

	/// <summary>The player chose a new lobby over the one they are in but do not host. Only that lobby asks.</summary>
	public virtual void OnCommunityLobbyRequested()
	{
	}

	/// <summary>Outside a lobby, a Community Medal Hunt opens a public lobby of its own.</summary>
	public virtual void OnCommunityStartRequested()
	{
		OpenCommunityLobby();
	}

	/// <summary>The player became the host of a lobby with a hunt in it. Only the state of such a lobby runs it on.</summary>
	public virtual void OnCommunityTakeOverRequested()
	{
	}

	/// <summary>Opens a private lobby without a hunt, for a duel's players to meet in.</summary>
	public virtual void OnDuelLobbyRequested()
	{
		Controller.TransitionTo(new StateMasterConnectingToServer(AthMaster, null, null, LobbyPurpose.DuelMeeting));
	}

	/// <summary>A decided duel is over once the player is out of its hunt, so only the state of a lobby without one goes back.</summary>
	public virtual void OnDuelReturnRequested()
	{
	}

	/// <summary>The player's part in the duel is over, so they can leave wherever they are to watch the opponent.</summary>
	public virtual void OnDuelSpectateRequested()
	{
		Controller.TransitionTo(new StateMasterConnectingToServer(AthMaster, null, null, LobbyPurpose.DuelSpectate));
	}

	/// <summary>A duel starts from the lobby its players met in. Anywhere else its hunt cannot start.</summary>
	public virtual void OnDuelStartRequested()
	{
		AthMaster.Services.Duel.DropStart();
	}

	public virtual void OnLocationChanged()
	{
		AthMaster.FollowGame();
	}

	/// <summary>Only asked for outside a lobby, where nothing keeps the player.</summary>
	public virtual void OnReconnectRequested()
	{
		Controller.TransitionTo(new StateMasterConnectingToServer(AthMaster, null, null, LobbyPurpose.Reconnect));
	}

	public virtual void OnRestartRequested()
	{
		OnStartRequested();
	}

	/// <summary>A resume opens a lobby of its own the same way a start does, for the run left behind.</summary>
	public virtual void OnResumeRequested()
	{
		if (EndTimedOutRun())
		{
			return;
		}

		RunSnapshot saved = AthMaster.Services.Snapshots.Saved;

		if (saved == null)
		{
			return;
		}

		Gamemode gamemode = AthMaster.Services.Gamemodes.Resolve(saved.GamemodeId, saved.Settings);

		if (gamemode == null)
		{
			FrogNotification.Error("This hunt cannot be resumed - stop it instead");
			return;
		}

		Controller.TransitionTo(new StateMasterConnectingToServer(AthMaster, gamemode, saved, LobbyPurpose.Hunt));
	}

	/// <summary>ATH is turned off or the game closes, with whatever runs still running.</summary>
	public virtual void OnShutdown()
	{
	}

	public virtual void OnSkipBrokenRequested()
	{
	}

	/// <summary>
	///     Every start builds the hunt its own lobby, even for a player already hosting one - a lobby ATH opened
	///     itself is the only one it knows the state of. A run left behind is resumed or stopped first.
	/// </summary>
	public virtual void OnStartRequested()
	{
		if (HeldByUnfinishedRun())
		{
			return;
		}

		Gamemode gamemode = AthMaster.Services.Gamemodes.ForRun();

		Controller.TransitionTo(new StateMasterConnectingToServer(AthMaster, gamemode, null, LobbyPurpose.Hunt));
	}

	public virtual void OnStopRequested()
	{
		FrogNotification.Warn("ATH is not running");
	}

	/// <summary>A run left behind in overtime is over: it goes into the history. False when there is none.</summary>
	protected bool EndTimedOutRun()
	{
		if (!AthMaster.Services.Snapshots.TimeIsUp)
		{
			return false;
		}

		RunArchive.SaveTimedOut(AthMaster.Services);
		FrogNotification.Info("You left your hunt in overtime, so it is over - its recap is in the ATH Menu", _timedOutSeconds);

		return true;
	}

	/// <summary>Whether a run left behind holds the start back. If so, the player is told and asked what becomes of it.</summary>
	protected bool HeldByUnfinishedRun()
	{
		if (AthMaster.Services.Snapshots.Saved == null)
		{
			return false;
		}

		FrogNotification.Warn("Resume or end the unfinished hunt first");
		AthMaster.Services.Menu.ShowPlay();

		return true;
	}

	/// <summary>Leaves wherever the player is and opens a public lobby for a Community Medal Hunt.</summary>
	protected void OpenCommunityLobby()
	{
		if (HeldByUnfinishedRun())
		{
			return;
		}

		Gamemode gamemode = AthMaster.Services.Gamemodes.ForRun();

		Controller.TransitionTo(new StateMasterConnectingToServer(AthMaster, gamemode, null, LobbyPurpose.Community));
	}
}
