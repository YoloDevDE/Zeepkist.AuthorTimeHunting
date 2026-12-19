using HarmonyLib;

namespace AuthorTimeHunting.Patches;

/// <summary>Holds the game's replay save back during a hunt, so crossing the finish line does not stall a frame.</summary>
[HarmonyPatch(typeof(ReplayManager), nameof(ReplayManager.SaveReplays))]
public class ReplayManagerSaveReplaysPatch
{
	private static bool Prefix()
	{
		return Plugin.Instance.Services?.ReplaySaves.Defer() != true;
	}
}
