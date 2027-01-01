using System;
using System.Collections.Generic;
using System.Linq;
using AuthorTimeHunting.Entities;
using AuthorTimeHunting.Enums;
using AuthorTimeHunting.Util;
using UnityEngine;
using UnityEngine.SceneManagement;
using ZeepkistClient;
using ZeepkistNetworking;
using ZeepSDK.Level;
using Logger = AuthorTimeHunting.Util.Logger;
using Object = UnityEngine.Object;

namespace AuthorTimeHunting.Service;

/// <summary>
///     Answers whether a race is actually running, from the moment the mod loads.
///     Polls every frame, because "the level is still loading" is a flag nothing announces.
/// </summary>
public class GameStateObserver
{
	private const string _mainMenuScene = "3D_MainMenu";
	private const string _onlineMenuScene = "Online Lobby";
	private const string _editorScene = "LevelEditor2";
	private const string _workshopEditorScene = "WorkshopEditor";

	/// <summary>What turns meters a second into km/h, the way the game's own speedometer does.</summary>
	private const float _speedToKmh = 3.6f;

	/// <summary>The zeepkist state in which the arms-up key pitches the zeepkist instead.</summary>
	private const int _flyingState = 3;

	/// <summary>How far the wheels may turn, in degrees, before a hands-free attempt counts as steered.</summary>
	private const float _handsFreeDegrees = 0.5f;

	private TickBehaviour _behaviour;
	private bool _lastIsRacing;
	private bool _lastKnownStateValid;
	private string _lastLobbyId;

	private ZeepkistLobbyState? _lastLobbyState;
	private GameLocation? _lastLocation;

	public GameStateObserver()
	{
		_behaviour = TickBehaviour.Create(nameof(GameStateObserver), Tick);
	}

	/// <summary>
	///     Whether the player is in a game lobby. The game never clears its last lobby after leaving it, so the
	///     connection is asked as well.
	/// </summary>
	public static bool IsInOnlineLobby => ZeepkistNetwork.IsConnected && ZeepkistNetwork.LobbyType == LobbyType.Game
	                                                                  && ZeepkistNetwork.CurrentLobby != null;

	/// <summary>
	///     Connected to the lobby server and told who the player is - the only state a lobby can be created from.
	///     Before the player is known, creating one throws inside the game.
	/// </summary>
	public static bool IsOnLobbyServer => ZeepkistNetwork.IsConnected && ZeepkistNetwork.LobbyType == LobbyType.Master
	                                                                  && ZeepkistNetwork.LocalPlayer != null;

	/// <summary>Whether the lobby is ours to run - everything a hunt does to a lobby is a host power.</summary>
	public static bool IsLobbyHost => IsInOnlineLobby && ZeepkistNetwork.IsMasterClient;

	/// <summary>The server's id of the lobby the player is in, or null outside of one.</summary>
	public static string LobbyId => IsInOnlineLobby ? ZeepkistNetwork.CurrentLobby.ID : null;

	public static GameLocation Location
	{
		get
		{
			if (IsInOnlineLobby)
			{
				return GameLocation.Lobby;
			}

			return SceneManager.GetActiveScene().name switch
			{
				_mainMenuScene => GameLocation.MainMenu,
				_onlineMenuScene => GameLocation.OnlineMenu,
				_editorScene => GameLocation.Editor,
				_workshopEditorScene => GameLocation.Editor,
				_ => GameLocation.Offline
			};
		}
	}

	public static ZeepkistLobbyState? LobbyState
	{
		get
		{
			if (ZeepkistNetwork.CurrentLobby == null)
			{
				return null;
			}

			return (ZeepkistLobbyState)ZeepkistNetwork.CurrentLobby.GameState;
		}
	}

	public static bool IsRacing => IsInOnlineLobby && LobbyState == ZeepkistLobbyState.Racing && IsLevelReady;

	/// <summary>
	///     Whether the local player has every checkpoint. A finish without them does not count,
	///     so the level's clock keeps running. A level with no checkpoints is always satisfied.
	/// </summary>
	public static bool AllCheckpointsPassed
	{
		get
		{
			GameMaster master = PlayerManager.Instance == null ? null : PlayerManager.Instance.currentMaster;

			if (master == null || master.playerResults == null || master.playerResults.Count == 0)
			{
				return false;
			}

			return master.playerResults[0].racepoints >= master.racePoints;
		}
	}

	/// <summary>How many of the level's checkpoints the local player has not driven through yet.</summary>
	public static int CheckpointsLeft
	{
		get
		{
			GameMaster master = Master;

			if (master == null || master.playerResults == null || master.playerResults.Count == 0)
			{
				return 0;
			}

			return Math.Max(0, master.racePoints - master.playerResults[0].racepoints);
		}
	}

	/// <summary>Whether the local player drove through the finish on this attempt, with or without every checkpoint.</summary>
	public static bool HasFinished
	{
		get
		{
			GameMaster master = Master;

			if (master == null || master.playerResults == null || master.playerResults.Count == 0)
			{
				return false;
			}

			return master.playerResults[0].time > 0f;
		}
	}

	/// <summary>How many checkpoints the level has. The finish is not one of them.</summary>
	public static int CheckpointCount
	{
		get
		{
			GameMaster master = Master;

			return master == null ? 0 : master.racePoints;
		}
	}

	/// <summary>
	///     The checkpoints the current attempt has already taken, copied into plain numbers so
	///     everything downstream can be tested without the game.
	/// </summary>
	public static SplitSet CurrentSplits
	{
		get
		{
			List<WinCompare.SplitTime> splits = LocalSplits;

			if (splits == null)
			{
				return SplitSet.Empty;
			}

			double[] times = new double[splits.Count];
			double[] speeds = new double[splits.Count];

			for (int i = 0; i < splits.Count; i++)
			{
				times[i] = splits[i].time;
				speeds[i] = splits[i].velocity;
			}

			return new SplitSet(times, speeds);
		}
	}

	/// <summary>How long the attempt being driven has been running, or -1 when none is. The game's own clock.</summary>
	public static double RunTime
	{
		get
		{
			GameMaster master = Master;

			if (master == null || master.currentLevelPhysicsTime < 0f || master.PlayersReady == null ||
			    master.PlayersReady.Count == 0)
			{
				return -1d;
			}

			ReadyToReset player = master.PlayersReady[0];

			return player?.ticker == null ? -1d : player.ticker.GetTicker();
		}
	}

	/// <summary>Whether an attempt is on the track, finished or wrecked included: not between two levels, at a start or in photo mode.</summary>
	public static bool IsDrivingAttempt => IsRacing && RunTime >= 0d && !Master.isPhotoMode;

	/// <summary>
	///     How fast the driver goes, or 0 while there is none. After a crash that is the ragdoll, not the wreck: the body is
	///     what still reaches the finish.
	/// </summary>
	public static float DriverSpeedKmh
	{
		get
		{
			GameMaster master = Master;

			if (master == null || master.PlayersReady == null || master.PlayersReady.Count == 0)
			{
				return 0f;
			}

			DamageCharacterScript driver = master.PlayersReady[0]?.character;

			if (driver == null)
			{
				return 0f;
			}

			Rigidbody body = driver.IsDead() ? driver.topRB : driver.rb;

			return body == null ? 0f : body.velocity.magnitude * _speedToKmh;
		}
	}

	public static bool IsLevelReady
	{
		get
		{
			if (PlayerManager.Instance == null || PlayerManager.Instance.currentMaster == null)
			{
				return false;
			}

			if (PlayerManager.Instance.currentMaster.loadNewLevel)
			{
				return false;
			}

			return LevelApi.CurrentLevel != null;
		}
	}

	private static GameMaster Master => PlayerManager.Instance == null ? null : PlayerManager.Instance.currentMaster;

	/// <summary>Whether one of the game's own menus, like the pause menu or the settings, is open.</summary>
	public static bool IsGamePaused =>
		AreSettingsOpen || (Master != null && Master.pauseMenuHandler != null && Master.pauseMenuHandler.IsPaused);

	/// <summary>Asked for on their own: the game counts its open menus, and a count another mod lowers would hide them.</summary>
	private static bool AreSettingsOpen
	{
		get
		{
			GameObject settings = PlayerManager.Instance == null ? null : PlayerManager.Instance.currentOpenSettingsMenu;

			return settings != null && settings.activeInHierarchy;
		}
	}

	/// <summary>How many wheels the player's zeepkist still has, or -1 while there is none.</summary>
	public static int WheelsLeft
	{
		get
		{
			GameMaster master = Master;

			if (master == null || master.PlayersReady == null || master.PlayersReady.Count == 0)
			{
				return -1;
			}

			New_ControlCar car = master.PlayersReady[0]?.character?.cc;

			return car == null ? -1 : car.GetWheels().Count(wheel => wheel != null && wheel.enabled);
		}
	}

	/// <summary>
	///     What the player's zeepkist does this frame: how fast it goes, whether the arms are up, how fast it
	///     spins. Null while there is none, or it is wrecked.
	/// </summary>
	public static DrivingSample CurrentDriving
	{
		get
		{
			GameMaster master = Master;

			if (master == null || master.PlayersReady == null || master.PlayersReady.Count == 0)
			{
				return null;
			}

			New_ControlCar car = master.PlayersReady[0]?.character?.cc;

			if (car == null || car.GetRB() == null || car.GetDead())
			{
				return null;
			}

			float spin = Mathf.Abs(car.GetLocalAngularVelocity().y) * Mathf.Rad2Deg;
			bool armsUp = car.currentZeepkistState != _flyingState && car.GetArmsUpHeld();
			int grounded = car.GetWheels().Count(wheel => wheel != null && wheel.enabled && wheel.IsGrounded());
			float speedKmh = car.GetRB().velocity.magnitude * _speedToKmh;
			bool steered = SteerDegrees(car, speedKmh) > _handsFreeDegrees;
			bool touched = steered || car.GetBrakeHeld() || car.GetArmsUpHeld();
			int steerDirection = steered ? Math.Sign(car.lerpedSteering) : 0;
			double catMeters = GameCats.NearestMeters(car.GetRB().position);

			return new DrivingSample(speedKmh, armsUp, grounded, spin, GameSurfaces.UnderWheels(car), touched, steerDirection,
				catMeters);
		}
	}

	/// <summary>The local player's splits, or null when there is no race to read them off.</summary>
	private static List<WinCompare.SplitTime> LocalSplits
	{
		get
		{
			GameMaster master = Master;

			if (master == null || master.playerResults == null || master.playerResults.Count == 0)
			{
				return null;
			}

			return master.playerResults[0].split_times;
		}
	}

	/// <summary>The scene or the lobby changed - read <see cref="Location" /> and <see cref="LobbyId" /> for the new one.</summary>
	public event Action LocationChanged;

	/// <summary>The lobby went to another state, like Racing or Podium. Null once there is no lobby.</summary>
	public event Action<ZeepkistLobbyState?> LobbyStateChanged;

	/// <summary><see cref="IsRacing" /> turned true: the lobby races, and the level is loaded.</summary>
	public event Action BecameRacing;

	/// <summary><see cref="IsRacing" /> turned false: the podium, a level loading, or the lobby is left.</summary>
	public event Action StoppedRacing;

	/// <summary>The player's best time on a level, from the game's <c>Replays.json</c>, or -1 without one.</summary>
	public static float ReplayTime(string levelUid)
	{
		if (string.IsNullOrEmpty(levelUid) || ReplayManager.Instance == null)
		{
			return -1f;
		}

		ReplayManager.ReplayInfo replay = ReplayManager.Instance.GetReplay(levelUid);

		return replay == null || replay.Time <= 0f ? -1f : replay.Time;
	}

	/// <summary>
	///     The checkpoints of the player's best run on a level, from the game's <c>Replays.json</c>.
	///     Empty where the player has never set a time here.
	/// </summary>
	public static SplitSet ReplaySplits(string levelUid)
	{
		if (string.IsNullOrEmpty(levelUid) || ReplayManager.Instance == null)
		{
			return SplitSet.Empty;
		}

		ReplayManager.ReplayInfo replay = ReplayManager.Instance.GetReplay(levelUid);

		if (replay?.Splits == null)
		{
			return SplitSet.Empty;
		}

		double[] times = new double[replay.Splits.Count];
		double[] speeds = new double[replay.Splits.Count];

		for (int i = 0; i < replay.Splits.Count; i++)
		{
			times[i] = replay.Splits[i];
			speeds[i] = Velocity(replay, i);
		}

		return new SplitSet(times, speeds);
	}

	public void Tick()
	{
		TickLocation();

		ZeepkistLobbyState? state = LobbyState;

		if (!_lastKnownStateValid || state != _lastLobbyState)
		{
			_lastKnownStateValid = true;
			_lastLobbyState = state;
			Logger.LogDebug(
				$"GameStateObserver: Lobby state is now {(state.HasValue ? state.Value.ToString() : "no lobby")}.");
			Raise(() => LobbyStateChanged?.Invoke(state), nameof(LobbyStateChanged));
		}

		bool racing = IsRacing;

		if (racing == _lastIsRacing)
		{
			return;
		}

		_lastIsRacing = racing;
		Logger.LogDebug($"GameStateObserver: {(racing ? "Race is running" : "Race is not running")}.");
		Raise(racing ? BecameRacing : StoppedRacing, racing ? nameof(BecameRacing) : nameof(StoppedRacing));
	}

	public void Dispose()
	{
		if (_behaviour == null)
		{
			return;
		}

		Object.Destroy(_behaviour.gameObject);
		_behaviour = null;
	}

	private void TickLocation()
	{
		GameLocation location = Location;
		string lobbyId = LobbyId;

		if (location == _lastLocation && lobbyId == _lastLobbyId)
		{
			return;
		}

		_lastLocation = location;
		_lastLobbyId = lobbyId;
		Logger.LogInfo($"GameStateObserver: Location is now {location}{(lobbyId == null ? "" : $" ({lobbyId})")}.");
		Raise(LocationChanged, nameof(LocationChanged));
	}

	/// <summary>Older replays were written without the speeds, so a missing one is an ordinary answer.</summary>
	private static double Velocity(ReplayManager.ReplayInfo replay, int index)
	{
		if (replay.velocities == null || index >= replay.velocities.Count)
		{
			return -1d;
		}

		return replay.velocities[index];
	}

	/// <summary>
	///     How far the player turns the wheels, in degrees: the car's smoothed steering times the angle its steering
	///     allows at this speed. The slip catch the game turns them by on its own is left out.
	/// </summary>
	private static float SteerDegrees(New_ControlCar car, float speedKmh)
	{
		return car.steeringModules.Where(module => module != null)
			.Select(module => Mathf.Abs(car.lerpedSteering * module.LerpSteerAngle(speedKmh))).DefaultIfEmpty(0f).Max();
	}

	private static void Raise(Action raise, string eventName)
	{
		try
		{
			raise?.Invoke();
		}
		catch (Exception e)
		{
			Logger.LogError($"GameStateObserver: A subscriber of {eventName} threw: {e.Message}\n{e.StackTrace}");
		}
	}
}
