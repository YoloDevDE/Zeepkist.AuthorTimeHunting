using AuthorTimeHunting.GameUi;
using HarmonyLib;

namespace AuthorTimeHunting.Patches;

/// <summary>While a random hunt runs, accepting the game's playlist only closes its menu: nothing is sent.</summary>
[HarmonyPatch(typeof(PlaylistMenu), nameof(PlaylistMenu.AcceptPlaylist))]
public class PlaylistMenuAcceptPatch
{
	private static bool Prefix(PlaylistMenu __instance)
	{
		if (!PlaylistLock.IsLocked())
		{
			return true;
		}

		__instance.UltraQuit();
		__instance.acceptPlayListEvent.Invoke();

		return false;
	}
}
