using AuthorTimeHunting.Service;
using HarmonyLib;

namespace AuthorTimeHunting.Patches;

/// <summary>Keeps the game in photo mode while <see cref="PhotoModeLock" /> holds it: the key, Continue and a restart.</summary>
[HarmonyPatch(typeof(EnableFlyingCamera2), nameof(EnableFlyingCamera2.ToggleFlyingCamera), typeof(bool))]
public class EnableFlyingCamera2Patch
{
	private static bool Prefix(EnableFlyingCamera2 __instance, bool endOfRound)
	{
		PhotoModeLock photoLock = Plugin.Instance.Services?.PhotoLock;

		return photoLock == null || !photoLock.Refuses(__instance, endOfRound);
	}
}
