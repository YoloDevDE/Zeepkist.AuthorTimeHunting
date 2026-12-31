using HarmonyLib;

namespace AuthorTimeHunting.Patches;

/// <summary>Hides the game's own count of the votes to skip a level while the Hunt Bar shows it.</summary>
[HarmonyPatch]
public class VoteSkipTextPatch
{
	[HarmonyPatch(typeof(OnlineGameplayUI), nameof(OnlineGameplayUI.SetVoteskipMessageText))]
	[HarmonyPrefix]
	private static void HideInRace(ref string text)
	{
		text = Shown(text);
	}

	[HarmonyPatch(typeof(SpectatorCameraUI), nameof(SpectatorCameraUI.SetVoteskipMessageText))]
	[HarmonyPrefix]
	private static void HideWhileSpectating(ref string text)
	{
		text = Shown(text);
	}

	private static string Shown(string text)
	{
		return Plugin.Instance.Services?.CommunityRun.ShowsVotes == true ? "" : text;
	}
}
