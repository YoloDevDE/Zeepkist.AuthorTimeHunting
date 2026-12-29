using AuthorTimeHunting.Entities;
using AuthorTimeHunting.Enums;
using AuthorTimeHunting.Gamemodes;
using AuthorTimeHunting.States.Master.States;
using AuthorTimeHunting.Util;

namespace AuthorTimeHunting.States.Master.StateMachine;

/// <summary>
///     A state of the master machine with one overridable method per request and per move of the player,
///     forwarded by <see cref="AthMasterController" />. By default it follows the game and starts on request.
/// </summary>
public abstract class MasterState : StateBase
{
	protected MasterState(AthMasterController controller) : base(controller)
	{
		AthMaster = controller;
	}

	public AthMasterController AthMaster { get; }

	public virtual void OnLocationChanged()
	{
		AthMaster.FollowGame();
	}

	/// <summary>
	///     Every start builds the hunt its own lobby, even for a player already hosting one - a lobby ATH opened
	///     itself is the only one it knows the state of. A run left behind is resumed or stopped first.
	/// </summary>
	public virtual void OnStartRequested()
	{
		if (AthMaster.Services.Snapshots.Saved != null)
		{
			FrogNotification.Warn("Resume or stop the unfinished run first");
			AthMaster.Services.Menu.ShowPlay();
			return;
		}

		Gamemode gamemode = AthMaster.Services.Gamemodes.ForRun();

		Controller.TransitionTo(new StateMasterConnectingToServer(AthMaster, gamemode, null, LobbyPurpose.Hunt));
	}

	/// <summary>A resume opens a lobby of its own the same way a start does, for the run left behind.</summary>
	public virtual void OnResumeRequested()
	{
		RunSnapshot saved = AthMaster.Services.Snapshots.Saved;

		if (saved == null)
		{
			return;
		}

		Gamemode gamemode = AthMaster.Services.Gamemodes.Resolve(saved.GamemodeId, saved.Settings);

		if (gamemode == null)
		{
			FrogNotification.Error("This run cannot be resumed - stop it instead");
			return;
		}

		Controller.TransitionTo(new StateMasterConnectingToServer(AthMaster, gamemode, saved, LobbyPurpose.Hunt));
	}

	/// <summary>Outside a lobby, a Community Medal Hunt opens a public lobby of its own.</summary>
	public virtual void OnCommunityStartRequested()
	{
		OpenCommunityLobby();
	}

	/// <summary>The player chose a new lobby over the one they are in but do not host. Only that lobby asks.</summary>
	public virtual void OnCommunityLobbyRequested()
	{
	}

	/// <summary>The player became the host of a lobby with a hunt in it. Only the state of such a lobby runs it on.</summary>
	public virtual void OnCommunityTakeOverRequested()
	{
	}

	public virtual void OnRestartRequested()
	{
		OnStartRequested();
	}

	public virtual void OnStopRequested()
	{
		FrogNotification.Warn("ATH is not running");
	}

	public virtual void OnSkipBrokenRequested()
	{
	}

	/// <summary>Without a hunt, Adjust UI opens a private lobby of its own, the way a start does.</summary>
	public virtual void OnAdjustUiRequested()
	{
		Controller.TransitionTo(new StateMasterConnectingToServer(AthMaster, null, null, LobbyPurpose.AdjustUi));
	}

	/// <summary>ATH is turned off or the game closes, with whatever runs still running.</summary>
	public virtual void OnShutdown()
	{
	}

	/// <summary>Leaves wherever the player is and opens a public lobby for a Community Medal Hunt.</summary>
	protected void OpenCommunityLobby()
	{
		Gamemode gamemode = AthMaster.Services.Gamemodes.ForRun();

		Controller.TransitionTo(new StateMasterConnectingToServer(AthMaster, gamemode, null, LobbyPurpose.Community));
	}
}
