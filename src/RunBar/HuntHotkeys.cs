using System;
using AuthorTimeHunting.Commands;
using AuthorTimeHunting.Menu;
using AuthorTimeHunting.Service;
using AuthorTimeHunting.States;
using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.Util;
using BepInEx.Configuration;
using Imui.Core;
using UnityEngine;
using ZeepSDK.UI;

namespace AuthorTimeHunting.RunBar;

/// <summary>
///     The hunt's own hotkeys, none of them taken until the player picks a key. Each does what its button does, and only
///     while that button works. Restart and Stop are held.
/// </summary>
public class HuntHotkeys : IZeepGUIDrawer
{
	/// <summary>The hotkey being held, and since when; null while none is.</summary>
	private ConfigEntry<KeyCode> _held;

	private float _since;

	private static PluginConfig Config => Plugin.Instance.MyConfig;

	public void OnZeepGUI(ImGui gui)
	{
		IHuntRun run = Plugin.Instance.Services.RunOverlay.ActiveRun;
		RunHudView view = RunHudView.ForFrame(run);

		if (view == null || IsBlocked(view))
		{
			_held = null;
			return;
		}

		CheckLevel(gui, run, view);
		CheckAutoskip(gui, run);
		CheckAutorespawn(gui);

		if (!view.Controls)
		{
			return;
		}

		CheckHold(gui, Config.StopKey, "Hold the Stop Hunt key to stop the hunt", AthRequests.Stop);

		if (!view.CanRestart)
		{
			return;
		}

		CheckHold(gui, Config.RestartKey, "Hold the Restart Hunt key to restart the hunt", AthRequests.Restart);
	}

	/// <summary>
	///     An ATH screen or the HUD Editor is open, or the game's pause menu - but for a break, which has that menu open
	///     and is what the Pause key ends.
	/// </summary>
	private static bool IsBlocked(RunHudView view)
	{
		ModServices services = Plugin.Instance.Services;

		return services.KeepsPauseMenuShut || services.AdjustUi.Visible
		                                   || (GameStateObserver.IsGamePaused && !view.Paused);
	}

	private static void CheckLevel(ImGui gui, IHuntRun run, RunHudView view)
	{
		if (UiFields.Pressed(gui, Config.PauseKey) && ControlPanel.CanPause(view))
		{
			Act(run.TogglePause);
			return;
		}

		if (UiFields.Pressed(gui, Config.SkipKey) && ControlPanel.CanSkip(view))
		{
			Act(() => ControlPanel.Skip(view));
			return;
		}

		if (!UiFields.Pressed(gui, Config.BrokenKey) || !ControlPanel.Counting(view))
		{
			return;
		}

		Act(AthRequests.SkipBroken);
	}

	/// <summary>A duel always skips by itself, so the key only says so there.</summary>
	private static void CheckAutoskip(ImGui gui, IHuntRun run)
	{
		if (!UiFields.Pressed(gui, Config.AutoskipKey))
		{
			return;
		}

		if (run.Ctx.Settings.Duel)
		{
			Say("Autoskip is always on in a duel");
			return;
		}

		Config.NextAutoskip();
		Say($"Autoskip {SettingsRows.AutoskipName(Config.Autoskip.Value)}");
	}

	private static void CheckAutorespawn(ImGui gui)
	{
		if (!UiFields.Pressed(gui, Config.AutorespawnKey))
		{
			return;
		}

		Config.Autorespawn.Value = !Config.Autorespawn.Value;
		Say(Config.Autorespawn.Value ? "Autorespawn On" : "Autorespawn Off");
	}

	/// <summary>A key let go too soon says to hold it, like the button does.</summary>
	private void CheckHold(ImGui gui, ConfigEntry<KeyCode> hotkey, string hint, Action action)
	{
		if (UiFields.Pressed(gui, hotkey))
		{
			_held = hotkey;
			_since = Time.unscaledTime;
			return;
		}

		if (_held != hotkey)
		{
			return;
		}

		if (!Input.GetKey(hotkey.Value))
		{
			_held = null;
			FrogNotification.Warn(hint);
			return;
		}

		if (Time.unscaledTime - _since < UiHold.Seconds)
		{
			return;
		}

		_held = null;
		Act(action);
	}

	/// <summary>Closes the pause menu of a break first, as the menu's own buttons do.</summary>
	private static void Act(Action action)
	{
		Plugin.Instance.Services.PauseMenu.Close();
		action();
	}

	private static void Say(string message)
	{
		RunMessage.Show(message, Color.Style.Status.Positive);
	}
}
