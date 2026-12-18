using HarmonyLib;

namespace AuthorTimeHunting.Patches;

/// <summary>Puts "Stay on this map for a while" into the game's race results, after the game has focused Retry.</summary>
[HarmonyPatch(typeof(RaceResultsUI), nameof(RaceResultsUI.OnOpen))]
public class RaceResultsUiOpenPatch
{
	private static void Postfix(RaceResultsUI __instance, GenericButton ___RetryButton, GenericButton ___ContinueButton)
	{
		Plugin.Instance.Services?.Stay.OnOpen(__instance, ___RetryButton, ___ContinueButton);
	}
}
