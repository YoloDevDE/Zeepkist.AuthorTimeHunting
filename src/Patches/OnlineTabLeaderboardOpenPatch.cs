using HarmonyLib;

namespace AuthorTimeHunting.Patches;

/// <summary>Keeps the game's Tab leaderboard that opened last, so ATH can step aside while it is up.</summary>
[HarmonyPatch(typeof(OnlineTabLeaderboardUI), nameof(OnlineTabLeaderboardUI.OnOpen))]
public class OnlineTabLeaderboardOpenPatch
{
	/// <summary>The gameplay and the spectator camera each have one. Unity's null covers one gone with its scene.</summary>
	private static OnlineTabLeaderboardUI _last;

	/// <summary>Whether the game's Tab leaderboard, with GTR's tabs in it, is on screen.</summary>
	public static bool Showing => _last != null && _last.IsOpen;

	private static void Postfix(OnlineTabLeaderboardUI __instance)
	{
		_last = __instance;
	}
}
