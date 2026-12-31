using AuthorTimeHunting.GameUi;
using AuthorTimeHunting.States.Master.States;
using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.Util;
using Imui.Core;
using ZeepSDK.UI;

namespace AuthorTimeHunting.Service;

/// <summary>
///     Takes everything ATH shows off the screen and brings it back, by a hotkey that works everywhere. The game has its
///     own HUD and its controls meanwhile, and a hunt goes on. ATH always starts with its UI on.
/// </summary>
public class UiSwitch : IZeepGUIDrawer
{
	private const float _noteSeconds = 5f;

	private readonly ModServices _services;

	private bool _hidden;

	public UiSwitch(ModServices services)
	{
		_services = services;
	}

	public static bool Hidden => Plugin.Instance.Services?.UiSwitch._hidden == true;

	/// <summary>Registered by itself, as the other drawers rest while the UI is hidden.</summary>
	public void OnZeepGUI(ImGui gui)
	{
		if (UiFields.Pressed(gui, Plugin.Instance.MyConfig.HideUiKey))
		{
			Toggle();
		}

		if (!_hidden)
		{
			return;
		}

		KeepBreak(gui);
	}

	public void Toggle()
	{
		_hidden = !_hidden;
		_services.PlayMenu.Refresh();
		_services.PauseMenu.Redraw();
		_services.Stay.Refresh();

		if (StateMasterHunting.IsActive)
		{
			GameHud.MakeRoom();
		}

		if (_hidden)
		{
			FrogNotification.Info("ATH UI hidden - press the key again to bring it back", _noteSeconds);
			return;
		}

		FrogNotification.Success("ATH UI is back");
	}

	/// <summary>A break draws nothing itself: it keeps the game's pause menu open, the only way to end it.</summary>
	private void KeepBreak(ImGui gui)
	{
		_services.Break.OnZeepGUI(gui);
	}
}
