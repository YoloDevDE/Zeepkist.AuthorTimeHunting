using HarmonyLib;

namespace AuthorTimeHunting.Patches;

/// <summary>Continue in the game's pause menu ends a break, and so do Escape and B.</summary>
[HarmonyPatch(typeof(PauseMenuUI), nameof(PauseMenuUI.OnContinue))]
public class PauseMenuUiContinuePatch
{
	private static bool Prefix()
	{
		return Plugin.Instance.Services?.Break.Resume() != true;
	}
}
