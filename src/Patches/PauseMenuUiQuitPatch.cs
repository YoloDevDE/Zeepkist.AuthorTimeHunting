using HarmonyLib;

namespace AuthorTimeHunting.Patches;

/// <summary>Quit in the game's pause menu asks first during a hunt.</summary>
[HarmonyPatch(typeof(PauseMenuUI), nameof(PauseMenuUI.OnQuit))]
public class PauseMenuUiQuitPatch
{
	private static bool Prefix(PauseMenuUI __instance)
	{
		return Plugin.Instance.Services?.LeavePrompt.Ask(__instance, __instance.OnQuit) != true;
	}
}
