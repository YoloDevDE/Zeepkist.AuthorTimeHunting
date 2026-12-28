using AuthorTimeHunting.Community.States;
using AuthorTimeHunting.Gamemodes;
using AuthorTimeHunting.RunBar;
using AuthorTimeHunting.Service;
using AuthorTimeHunting.States;
using AuthorTimeHunting.Util;
using ZeepkistClient;
using ZeepkistNetworking;
using ZeepSDK.Level;
using ZeepSDK.Multiplayer;
using ZeepSDK.Racing;
using Object = UnityEngine.Object;

namespace AuthorTimeHunting.Community;

/// <summary>
///     The machine of a Community Medal Hunt, run by the host for the whole lobby. Its frame loop lives in a
///     <see cref="TickBehaviour" />; it subscribes to the game's events once and forwards them.
/// </summary>
public class CommunityController : StateMachineBase
{
	private TickBehaviour _behaviour;

	/// <summary>A level loaded, and the game has yet to hand it over: the states hear of it once it does.</summary>
	private bool _levelLoaded;

	public CommunityController(ModServices services, RunSettings settings)
	{
		Services = services;
		Ctx = new CommunityCtx(settings.ForNewRun());
		RuleCode = services.Gamemodes.CodeOf(Ctx.Settings);
		Logger.LogInfo($"CommunityController: A {Ctx.Settings.Mode} hunt with the rules {RuleCode}.");
		Broadcast = new CommunityBroadcast(Ctx, RuleCode);
		Leaderboard = new CommunityLeaderboard(Ctx);
		Info = new CommunityInfo(Ctx);
		Lineup = new CommunityLineup(this);
		RandomLevels = new RandomLevelService(services.GraphQL, services.LocalLevelCache, settings.Pool,
			settings.UnbeatenMedal);
		InitialState = new StateCommunityStarting(this);
		FinalState = new StateCommunityStopping(this);

		RacingApi.LevelLoaded += OnLevelLoaded;
		ZeepkistNetwork.LeaderboardUpdated += OnLeaderboardUpdated;
		MultiplayerApi.PlayerJoined += OnPlayerJoined;
		services.Watch.Cleared += Broadcast.Resend;
		services.Playlist.ForeignLevelFound += OnForeignLevelFound;
		_behaviour = TickBehaviour.Create(nameof(CommunityController), Tick);
	}

	public ModServices Services { get; }

	public CommunityCtx Ctx { get; }

	/// <summary>The code of the hunt's rules, which stay the same until it ends.</summary>
	public string RuleCode { get; }

	public CommunityBroadcast Broadcast { get; }

	public CommunityLeaderboard Leaderboard { get; }

	public CommunityInfo Info { get; }

	public CommunityLineup Lineup { get; }

	public RandomLevelService RandomLevels { get; }

	public override StateBase InitialState { get; }

	public override StateBase FinalState { get; }

	/// <summary>Whether the lobby races one of the hunt's levels, the only time Skip, Broken and Pause work.</summary>
	public bool Racing => CurrentState is StateCommunityRacing;

	private CommunityState Current => CurrentState as CommunityState;

	public void Dispose()
	{
		RacingApi.LevelLoaded -= OnLevelLoaded;
		ZeepkistNetwork.LeaderboardUpdated -= OnLeaderboardUpdated;
		MultiplayerApi.PlayerJoined -= OnPlayerJoined;
		Services.Watch.Cleared -= Broadcast.Resend;
		Services.Playlist.ForeignLevelFound -= OnForeignLevelFound;
		Info.Dispose();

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

		LeaveLevel();
	}

	/// <summary>
	///     Moves the lobby off the level being raced: a level left without the target is a skip and is priced like
	///     one. The hunt ends instead when the clock is out or the targets or levels it ends after are in.
	/// </summary>
	public void LeaveLevel()
	{
		LeaveLevelFor(new StateCommunityNextLevel(this));
	}

	/// <summary>
	///     The lobby went to the level at <paramref name="index" /> by the game's own skip, a vote skip or the host's
	///     playlist menu: the level being raced is left like any other, and the hunt goes on where the lobby is, with
	///     the playlist as it now is.
	/// </summary>
	public void FollowLobby(int index)
	{
		Services.Playlist.AdoptLobbyPlaylist();
		Ctx.PlaylistIndex = index;
		LeaveLevelFor(new StateCommunityRacing(this));
	}

	/// <summary>
	///     Whether <paramref name="loaded" /> is the level listed as <paramref name="uid" />. Some levels load with
	///     another UID than the backend lists, so the name is the fallback.
	/// </summary>
	public static bool IsSame(LevelScriptableObject loaded, string uid, string name)
	{
		return loaded.UID == uid || loaded.Name == name;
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
		MoveOn(new StateCommunityNextLevel(this));
	}

	/// <summary>A Free4All scores the level being raced as it stands. A Lobby Hunt has nothing to score.</summary>
	public void ScoreLevel()
	{
		if (!Ctx.Settings.IsFree4All)
		{
			return;
		}

		Broadcast.LevelScored(Ctx.AwardPoints());
	}

	public void TogglePause()
	{
		Ctx.Paused = !Ctx.Paused;
		Broadcast.PauseChanged();
	}

	private void LeaveLevelFor(StateBase next)
	{
		ScoreLevel();
		SkipKind kind = Ctx.LeaveLevel();
		Logger.LogInfo($"CommunityController: Leaving '{Ctx.LevelName}', it counts as {kind}.");
		Broadcast.LevelLeft(kind);
		MoveOn(next);
	}

	/// <summary>Ends the hunt when it has reached its end, else goes on with <paramref name="next" />.</summary>
	private void MoveOn(StateBase next)
	{
		if (Ctx.IsTimeOver || Ctx.Overtime || Ctx.HasReachedEnd)
		{
			TransitionTo(new StateCommunityOver(this));
			return;
		}

		TransitionTo(next);
	}

	private void OnLevelLoaded()
	{
		_levelLoaded = true;
	}

	private void Tick()
	{
		HandOverLevel();
		Update();
	}

	/// <summary>Right after a load the game may not have the level yet, so it is handed over on the first frame it does.</summary>
	private void HandOverLevel()
	{
		LevelScriptableObject loaded = LevelApi.CurrentLevel;

		if (!_levelLoaded || loaded == null)
		{
			return;
		}

		_levelLoaded = false;
		int index = ZeepkistNetwork.CurrentLobby.CurrentPlaylistIndex;
		Logger.LogInfo($"CommunityController: The lobby loaded '{loaded.Name}' (UID {loaded.UID}) at index {index}; "
		               + $"the hunt is on '{Ctx.LevelName}' at {Ctx.PlaylistIndex}, next up "
		               + $"'{Lineup.NextLevel?.Name}' at {Lineup.NextIndex}.");
		Current?.OnLevelLoaded(loaded, index);
	}

	private void OnPlayerJoined(ZeepkistNetworkPlayer player)
	{
		Logger.LogInfo($"CommunityController: {player.Username} joined, {ZeepkistNetwork.PlayerList.Count} in the lobby.");
		Broadcast.PlayerJoined(player);
		Leaderboard.PlayerJoined(player);
		Info.Welcome(player, Broadcast.Hidden(Lineup.Upcoming()));
	}

	/// <summary>
	///     Another mod or player put a level into a random hunt: it goes on, but it is invalid, and the server message
	///     tells everyone. Devmode may add levels.
	/// </summary>
	private void OnForeignLevelFound(OnlineZeeplevel level)
	{
		if (Ctx.Invalid || !Ctx.Settings.RandomPlaylist || Developer.Developer.On)
		{
			return;
		}

		Ctx.Invalid = true;
		Logger.LogWarning($"CommunityController: '{level.Name}' (UID {level.UID}) is none of ATH's levels, the hunt is invalid.");
	}

	private void OnLeaderboardUpdated()
	{
		Current?.OnLeaderboardUpdated();
	}
}
