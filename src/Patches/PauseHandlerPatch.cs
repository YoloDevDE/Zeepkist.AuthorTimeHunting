using HarmonyLib;

namespace AuthorTimeHunting.Patches;

/// <summary>No pause menu while an ATH screen has the controller: Start, B and Escape belong to ATH then.</summary>
[HarmonyPatch(typeof(PauseHandler), "Update")]
public class PauseHandlerPatch
{
	private static bool Prefix()
	{
		return Plugin.Instance.Services?.ControllerOwned != true;
	}
}
