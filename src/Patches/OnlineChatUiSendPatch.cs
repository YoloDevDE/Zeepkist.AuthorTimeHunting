using HarmonyLib;

namespace AuthorTimeHunting.Patches;

/// <summary>
///     Turns a skip the host types during a multiplayer hunt into a vote. Only what is typed comes here: what ATH sends
///     itself goes straight to the server.
/// </summary>
[HarmonyPatch(typeof(OnlineChatUI), nameof(OnlineChatUI.SendChatMessage))]
public class OnlineChatUiSendPatch
{
	private static bool Prefix(string message)
	{
		return Plugin.Instance.Services?.CommunityRun.CatchesTyped(message) != true;
	}
}
