using HarmonyLib;

namespace AuthorTimeHunting.Patches;

/// <summary>
///     Aims the camera at the driver in the frame of a finish or crash. The game lifts it there and aims it a frame later,
///     which shows as a jerk.
/// </summary>
[HarmonyPatch(typeof(DamageCharacterScript), nameof(DamageCharacterScript.KillCharacter))]
public class DamageCharacterScriptKillPatch
{
	private static void Postfix(DamageCharacterScript __instance)
	{
		Lookat camera = __instance.lookatScript;

		if (camera == null || !camera.enabled || camera.target == null)
		{
			return;
		}

		camera.transform.LookAt(camera.target);
	}
}
