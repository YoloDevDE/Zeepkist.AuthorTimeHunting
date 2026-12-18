using HarmonyLib;

namespace AuthorTimeHunting.Patches;

/// <summary>Puts the run's ATH buttons into the game's pause menu, after the game has set up its own.</summary>
[HarmonyPatch(typeof(PauseMenuUI), nameof(PauseMenuUI.OnOpen))]
public class PauseMenuUiOpenPatch
{
	private static void Postfix(PauseMenuUI __instance)
	{
		Plugin.Instance.Services?.PauseMenu.OnOpen(__instance);
	}
}
