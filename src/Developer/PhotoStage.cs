using AuthorTimeHunting.Service;
using UnityEngine;

namespace AuthorTimeHunting.Developer;

/// <summary>Photo mode with the race's own UI over it in place of the camera's, so nothing drives behind a picture.</summary>
public class PhotoStage(PhotoModeLock photoLock)
{
	private CanvasGroup _cameraUi;

	private OnlineGameplayUI _raceUi;

	/// <summary>Says whether the game went into photo mode.</summary>
	public bool Enter()
	{
		photoLock.Hold();

		if (!photoLock.IsHeld)
		{
			return false;
		}

		_raceUi = PlayerManager.Instance.currentMaster.OnlineGameplayUI;
		_cameraUi = GroupOf(_raceUi.spectatorUI.gameObject);
		_cameraUi.alpha = 0f;
		_raceUi.Open(false);

		return true;
	}

	/// <summary>Leaves photo mode, which restarts the level. The race's UI closes first, as the game opens it again itself.</summary>
	public void Leave()
	{
		if (!photoLock.IsHeld)
		{
			return;
		}

		if (_raceUi != null)
		{
			_raceUi.Close(false);
		}

		if (_cameraUi != null)
		{
			_cameraUi.alpha = 1f;
		}

		photoLock.Release();
	}

	/// <summary>What fades everything under <paramref name="ui" /> at once. An object can only have one.</summary>
	private static CanvasGroup GroupOf(GameObject ui)
	{
		CanvasGroup group = ui.GetComponent<CanvasGroup>();

		return group == null ? ui.AddComponent<CanvasGroup>() : group;
	}
}
