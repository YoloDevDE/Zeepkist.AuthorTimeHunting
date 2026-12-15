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
	///     itself is the only one it knows the state of.
	/// </summary>
	public virtual void OnStartRequested()
	{
		Controller.TransitionTo(new StateMasterConnectingToServer(AthMaster, AthMaster.Services.Gamemodes.Selected));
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
}
