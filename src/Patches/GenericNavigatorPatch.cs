using HarmonyLib;

namespace AuthorTimeHunting.Patches;

/// <summary>
///     The game's own menu navigation stands still while an ATH screen has the controller, so A and the d-pad only
///     reach ATH and not the game's menu behind it.
/// </summary>
[HarmonyPatch(typeof(GenericNavigator), "Update")]
public class GenericNavigatorPatch
{
	private static bool Prefix()
	{
		return Plugin.Instance.Services?.KeepsPauseMenuShut != true;
	}
}
