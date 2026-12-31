using AuthorTimeHunting.Service;
using HarmonyLib;

namespace AuthorTimeHunting.Patches;

/// <summary>
///     No restart while <see cref="PhotoModeLock" /> holds photo mode. A restart spawns a fresh soapbox, which would
///     put a car back into the level behind the pause menu.
/// </summary>
[HarmonyPatch(typeof(GameMaster), nameof(GameMaster.RestartLevel))]
public class GameMasterRestartPatch
{
	private static bool Prefix(GameMaster __instance)
	{
		PhotoModeLock photoLock = Plugin.Instance.Services?.PhotoLock;

		return photoLock == null || !photoLock.RefusesRestart(__instance);
	}
}
