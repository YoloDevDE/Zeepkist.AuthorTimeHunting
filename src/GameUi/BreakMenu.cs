using AuthorTimeHunting.Service;
using AuthorTimeHunting.States.Ath.StateMachine;
using Imui.Core;
using UnityEngine;
using ZeepSDK.UI;
using Logger = AuthorTimeHunting.Util.Logger;

namespace AuthorTimeHunting.GameUi;

/// <summary>
///     Keeps the game's pause menu open while a run is on a break, over the level's picture. It comes back once an ATH
///     screen opened from it is closed. Its Continue ends the break.
/// </summary>
public class BreakMenu : IZeepGUIDrawer
{
	private AthController _run;

	/// <summary>The last frame an ATH screen was open. The key that closed it must not reach the pause menu too.</summary>
	private int _coveredFrame;

	public void OnZeepGUI(ImGui gui)
	{
		if (_run == null || GameStateObserver.IsGamePaused)
		{
			return;
		}

		if (Plugin.Instance.Services.KeepsPauseMenuShut)
		{
			_coveredFrame = Time.frameCount;
			return;
		}

		if (Time.frameCount <= _coveredFrame + 1)
		{
			return;
		}

		Open();
	}

	public void Show(AthController run)
	{
		_run = run;
		Open();
	}

	public void Hide()
	{
		_run = null;
	}

	/// <summary>Ends the break and goes straight back to the race. False when there is none.</summary>
	public bool Resume()
	{
		if (_run == null)
		{
			return false;
		}

		_run.ResumeRun();

		return true;
	}

	/// <summary>Without the menu nothing on screen could end the break, so then it ends right away.</summary>
	private void Open()
	{
		if (Plugin.Instance.Services.PauseMenu.OpenOverBreak())
		{
			return;
		}

		Logger.LogWarning("BreakMenu: No pause menu to open, resuming the run.");
		Resume();
	}
}
