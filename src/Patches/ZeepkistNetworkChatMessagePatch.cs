using AuthorTimeHunting.Community;
using AuthorTimeHunting.Service;
using AuthorTimeHunting.Util;
using HarmonyLib;
using ZeepkistClient;
using ZeepkistNetworking;

namespace AuthorTimeHunting.Patches;

/// <summary>
///     Drops what the server says in the chat and ATH already shows, before the chat has it: the answer to a command
///     ATH sent itself, and a multiplayer hunt's lines about the level.
/// </summary>
[HarmonyPatch(typeof(ZeepkistNetwork), "OnChatMessage")]
public class ZeepkistNetworkChatMessagePatch
{
	private static bool Prefix(ChatMessagePacket packet)
	{
		ModServices services = Plugin.Instance.Services;

		if (packet.Sender != 0U || packet.Message == null || services == null)
		{
			return true;
		}

		services.Watch.ReadServerChat(packet.Message);

		return !services.ServerReplies.Swallows(packet.Message) && !Hides(services, packet.Message);
	}

	/// <summary>Whether it is a hunt's line about the level, or that its votes opened or closed, while ATH's own HUD shows the hunt.</summary>
	private static bool Hides(ModServices services, string text)
	{
		if (Plugin.Instance.MyConfig.ShowHuntChat.Value || services.Watch.Message == null || !services.CommunityOverlay.Visible
		    || UiSwitch.Hidden)
		{
			return false;
		}

		if (!text.Contains(CommunityMessage.LevelChatMark) && !ServerReplyFilter.IsVoteNotice(text))
		{
			return false;
		}

		Logger.LogDebug($"ZeepkistNetworkChatMessagePatch: Kept out of the chat: {RichText.Plain(text)}");

		return true;
	}
}
