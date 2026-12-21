using AuthorTimeHunting.Gamemodes;
using AuthorTimeHunting.Service;
using AuthorTimeHunting.States.Community.States;
using AuthorTimeHunting.Util;
using ZeepkistClient;
using ZeepSDK.Racing;
using Object = UnityEngine.Object;

namespace AuthorTimeHunting.States.Community;

/// <summary>
///     The machine of a Community Medal Hunt, run by the host for the whole lobby. Its frame loop lives in a
///     <see cref="TickBehaviour" />; it subscribes to the game's events once and forwards them.
/// </summary>
public class CommunityController : StateMachineBase
{
	private TickBehaviour _behaviour;

	public CommunityController(ModServices services, CommunitySettings settings)
	{
		Services = services;
		Ctx = new CommunityCtx(settings.Copy());
		Broadcast = new CommunityBroadcast(Ctx);
		RandomLevels = new RandomLevelService(services.GraphQL, services.LocalLevelCache, LevelPool.Any);
		InitialState = new StateCommunityStarting(this);
		FinalState = new StateCommunityStopping(this);

		RacingApi.RoundStarted += OnRoundStarted;
		ZeepkistNetwork.LeaderboardUpdated += OnLeaderboardUpdated;
		_behaviour = TickBehaviour.Create(nameof(CommunityController), Update);
	}

	public ModServices Services { get; }

	public CommunityCtx Ctx { get; }

	public CommunityBroadcast Broadcast { get; }

	public RandomLevelService RandomLevels { get; }

	public override StateBase InitialState { get; }

	public override StateBase FinalState { get; }

	/// <summary>Whether the lobby races one of the hunt's levels, the only time Skip, Broken and Pause work.</summary>
	public bool Racing => CurrentState is StateCommunityRacing;

	private CommunityState Current => CurrentState as CommunityState;

	public void Dispose()
	{
		RacingApi.RoundStarted -= OnRoundStarted;
		ZeepkistNetwork.LeaderboardUpdated -= OnLeaderboardUpdated;

		if (_behaviour == null)
		{
			return;
		}

		Object.Destroy(_behaviour.gameObject);
		_behaviour = null;
	}

	/// <summary>The host moves the lobby on to the next level.</summary>
	public void SkipLevel()
	{
		if (!Racing)
		{
			return;
		}

		TransitionTo(new StateCommunityNextLevel(this));
	}

	/// <summary>The level cannot be finished: its time goes back on the clock and the next level comes.</summary>
	public void SkipBroken()
	{
		if (!Racing)
		{
			return;
		}

		Ctx.RefundLevel();
		Broadcast.Broken();
		TransitionTo(new StateCommunityNextLevel(this));
	}

	public void TogglePause()
	{
		Ctx.Paused = !Ctx.Paused;
		Broadcast.PauseChanged();
	}

	private void OnRoundStarted()
	{
		Current?.OnRoundStarted();
	}

	private void OnLeaderboardUpdated()
	{
		Current?.OnLeaderboardUpdated();
	}
}
