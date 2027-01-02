using HarmonyLib;

namespace AuthorTimeHunting.Patches;

/// <summary>
///     Turns a skip the host types during a multiplayer hunt into a vote, and passes a line on to the opponent of a duel. Only what
///     is typed comes here: what ATH sends
///     itself goes straight to the server.
/// </summary>
[HarmonyPatch(typeof(OnlineChatUI), nameof(OnlineChatUI.SendChatMessage))]
public class OnlineChatUiSendPatch
{
	private static bool Prefix(string message)
	{
		Plugin.Instance.Services?.Duel.PassOn(message);

		return Plugin.Instance.Services?.CommunityRun.CatchesTyped(message) != true;
	}
}
