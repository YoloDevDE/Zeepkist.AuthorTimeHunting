using HarmonyLib;

namespace AuthorTimeHunting.Patches;

/// <summary>No online hotkeys while an ATH screen has the controller: chat, drawing others, spectate invisible.</summary>
[HarmonyPatch(typeof(OnlineHotkeyHandler), "Update")]
public class OnlineHotkeyHandlerPatch
{
	private static bool Prefix()
	{
		return Plugin.Instance.Services?.KeepsPauseMenuShut != true;
	}
}
