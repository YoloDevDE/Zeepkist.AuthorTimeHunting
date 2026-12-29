using HarmonyLib;

namespace AuthorTimeHunting.Patches;

/// <summary>Quit in the game's race results asks with ATH's prompt during a hunt, instead of the game's Yes and No.</summary>
[HarmonyPatch(typeof(RaceResultsUI), nameof(RaceResultsUI.OnContinue))]
public class RaceResultsUiQuitPatch
{
	private static bool Prefix(RaceResultsUI __instance)
	{
		return Plugin.Instance.Services?.LeavePrompt.Ask(__instance, __instance.OnYes) != true;
	}
}
