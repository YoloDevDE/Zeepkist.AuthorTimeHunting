using HarmonyLib;

namespace AuthorTimeHunting.Patches;

/// <summary>Keeps the game from writing the time and checkpoints of a finish that ATH shows itself.</summary>
[HarmonyPatch(typeof(ReadyToReset), "SetLocalResults")]
public class ReadyToResetResultPatch
{
	private static bool Prefix(ReadyToReset __instance, float time)
	{
		return Plugin.Instance.Services?.RaceTime.TakesResult(__instance, time) != true;
	}
}
