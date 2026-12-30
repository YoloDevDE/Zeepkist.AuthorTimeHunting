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
	private FlyingCameraScript _camera;

	public bool IsHeld { get; private set; }

	/// <summary>Whether a call to leave photo mode has to be refused. The end of a round always gets through.</summary>
	public bool Refuses(EnableFlyingCamera2 photoMode, bool endOfRound)
	{
		return IsHeld && photoMode.isPhotoMode && !endOfRound;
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

	/// <summary>Lets go and leaves photo mode, which online restarts the level. A round that ended has already left it.</summary>
	public void Release()
	{
		if (!IsHeld)
		{
			return;
		}

		IsHeld = false;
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
