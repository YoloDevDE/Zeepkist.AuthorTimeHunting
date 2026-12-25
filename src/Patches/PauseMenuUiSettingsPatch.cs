using HarmonyLib;

namespace AuthorTimeHunting.Patches;

/// <summary>Tells the run's ATH buttons that the settings are about to open from the game's pause menu.</summary>
[HarmonyPatch(typeof(PauseMenuUI), nameof(PauseMenuUI.OnSettings))]
public class PauseMenuUiSettingsPatch
{
	private static void Prefix()
	{
		Plugin.Instance.Services?.PauseMenu.OnSettings();
	}
}
