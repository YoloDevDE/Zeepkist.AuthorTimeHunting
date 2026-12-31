using System.Linq;
using UnityEngine;
using Logger = AuthorTimeHunting.Util.Logger;

namespace AuthorTimeHunting.Service;

/// <summary>
///     Holds the game in photo mode while the run is on a break. Online that takes the soapbox out of the level, so
///     nothing drives or finishes on its own, and leaving it restarts the level for a clean attempt. The camera's
///     controls are switched off; the pause menu and the level's picture hide the rest.
/// </summary>
public class PhotoModeLock
{
	/// <summary>The game's camera behind a soapbox, and the field of view it has with it.</summary>
	private const int _behindCamera = 5;

	private const float _behindFieldOfView = 90f;

	private FlyingCameraScript _camera;

	/// <summary>Whether the camera went to the player to watch. From then on it is the player's own to move.</summary>
	private bool _follows;

	public bool IsHeld { get; private set; }

	/// <summary>Whether a call to leave photo mode has to be refused. The end of a round always gets through.</summary>
	public bool Refuses(EnableFlyingCamera2 photoMode, bool endOfRound)
	{
		return IsHeld && photoMode.isPhotoMode && !endOfRound;
	}

	/// <summary>
	///     Whether a restart has to be refused, as it would put a soapbox back into the level. A level that just loaded is not
	///     in photo mode, and its first soapbox comes with a restart too.
	/// </summary>
	public bool RefusesRestart(GameMaster master)
	{
		return IsHeld && master.flyingCamera != null && master.flyingCamera.isPhotoMode;
	}

	public void Hold()
	{
		EnableFlyingCamera2 photoMode = PhotoMode();

		if (photoMode == null)
		{
			Logger.LogWarning("PhotoModeLock: No level to hold photo mode in.");
			return;
		}

		if (!photoMode.isPhotoMode)
		{
			photoMode.ToggleFlyingCamera();
		}

		if (!photoMode.isPhotoMode)
		{
			Logger.LogWarning("PhotoModeLock: The game refused photo mode, the soapbox stays in the level.");
			return;
		}

		IsHeld = true;
		_camera = Object.FindObjectOfType<FlyingCameraScript>();
		SetCameraControls(false);
		Logger.LogDebug("PhotoModeLock: Holding photo mode.");
	}

	/// <summary>
	///     Holds photo mode to watch another player, with the camera free. Called again and again: a new level starts without
	///     photo mode, which the game can only go into once the soapbox stands on the start, and the other player may not be
	///     in it yet.
	/// </summary>
	public void Watch(ulong steamId)
	{
		EnableFlyingCamera2 photoMode = PhotoMode();

		if (photoMode == null)
		{
			return;
		}

		if (!photoMode.isPhotoMode && !HasSpawned())
		{
			IsHeld = false;
			return;
		}

		if (!photoMode.isPhotoMode)
		{
			_follows = false;
			photoMode.ToggleFlyingCamera();
		}

		IsHeld = photoMode.isPhotoMode;

		if (!IsHeld || _follows)
		{
			return;
		}

		_follows = Follow(steamId);
	}

	/// <summary>Lets go and leaves photo mode, which online restarts the level. A round that ended has already left it.</summary>
	public void Release()
	{
		if (!IsHeld)
		{
			return;
		}

		IsHeld = false;
		_follows = false;
		SetCameraControls(true);
		_camera = null;

		EnableFlyingCamera2 photoMode = PhotoMode();

		if (photoMode == null || !photoMode.isPhotoMode)
		{
			Logger.LogDebug("PhotoModeLock: Released, photo mode was already over.");
			return;
		}

		photoMode.ToggleFlyingCamera();
		Logger.LogDebug("PhotoModeLock: Released, leaving photo mode.");
	}

	/// <summary>Puts the camera behind the player. False while they are not in the level.</summary>
	private static bool Follow(ulong steamId)
	{
		FlyingCameraScript camera = Object.FindObjectOfType<FlyingCameraScript>();

		if (camera == null)
		{
			return false;
		}

		camera.SetCurrentZeepkist();

		SpectatorZeepkistTarget target =
			camera.targetList.FirstOrDefault(other => other.ghost != null && other.ghost.player.SteamID == steamId);

		if (target == null)
		{
			return false;
		}

		camera.currentTarget = target;
		camera.currentCameraState = _behindCamera;
		camera.GetTheCamera().fieldOfView = _behindFieldOfView;
		Logger.LogInfo($"PhotoModeLock: Watching {steamId}.");

		return true;
	}

	/// <summary>Whether the level is built and the player's soapbox stands in it.</summary>
	private static bool HasSpawned()
	{
		GameMaster master = PlayerManager.Instance.currentMaster;

		return master.carSetups.Count > 0 && !master.restartDebouce;
	}

	private void SetCameraControls(bool on)
	{
		if (_camera == null)
		{
			return;
		}

		_camera.enabled = on;
	}

	private static EnableFlyingCamera2 PhotoMode()
	{
		GameMaster master = PlayerManager.Instance == null ? null : PlayerManager.Instance.currentMaster;

		return master == null ? null : master.flyingCamera;
	}
}
