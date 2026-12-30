using HarmonyLib;

namespace AuthorTimeHunting.Patches;

/// <summary>
///     The main menu reads A, B and the d-pad itself, past the game's navigation, so it stands still while an ATH
///     screen has the controller and does not turn or zoom behind it.
/// </summary>
[HarmonyPatch(typeof(MainMenuUI), "Update")]
public class MainMenuUiPatch
{
	private static bool Prefix()
	{
		return Plugin.Instance.Services?.KeepsPauseMenuShut != true;
	}
}
