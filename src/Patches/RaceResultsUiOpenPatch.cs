using HarmonyLib;

namespace AuthorTimeHunting.Patches;

/// <summary>
///     Takes the finish panel away for the game's race results and puts "Grind This Level" into them, after the game has
///     focused Retry.
/// </summary>
[HarmonyPatch(typeof(RaceResultsUI), nameof(RaceResultsUI.OnOpen))]
public class RaceResultsUiOpenPatch
{
	private static void Postfix(RaceResultsUI __instance, GenericButton ___RetryButton, GenericButton ___ContinueButton)
	{
		Plugin.Instance.Services?.RaceTime.DismissFinish();
		Plugin.Instance.Services?.Stay.OnOpen(__instance, ___RetryButton, ___ContinueButton);
	}
}
