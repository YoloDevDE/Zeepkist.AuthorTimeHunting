using AuthorTimeHunting.Service;
using HarmonyLib;

namespace AuthorTimeHunting.Patches;

/// <summary>Remembers every cat that comes into the level, so nothing has to search for them.</summary>
[HarmonyPatch(typeof(AnimalController), "Start")]
public class AnimalControllerStartPatch
{
	private static void Postfix(AnimalController __instance)
	{
		GameCats.Add(__instance);
	}
}
