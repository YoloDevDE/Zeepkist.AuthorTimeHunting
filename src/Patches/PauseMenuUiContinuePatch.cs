using HarmonyLib;

namespace AuthorTimeHunting.Patches;

/// <summary>Continue in the game's pause menu ends a break, a multiplayer hunt's too, and so do Escape and B.</summary>
[HarmonyPatch(typeof(PauseMenuUI), nameof(PauseMenuUI.OnContinue))]
public class PauseMenuUiContinuePatch
{
	private static bool Prefix()
	{
		Plugin.Instance.Services?.CommunityRun.EndPause();

		return Plugin.Instance.Services?.Break.Resume() != true;
	}
}
