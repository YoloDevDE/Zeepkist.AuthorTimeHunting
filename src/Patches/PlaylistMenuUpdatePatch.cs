using HarmonyLib;

namespace AuthorTimeHunting.Patches;

/// <summary>Locks the game's playlist menu while a random hunt runs.</summary>
[HarmonyPatch(typeof(PlaylistMenu), "Update")]
public class PlaylistMenuUpdatePatch
{
	private static void Postfix(PlaylistMenu __instance)
	{
		Plugin.Instance.Services?.PlaylistLock.Update(__instance);
	}
}
