using HarmonyLib;
using ZeepkistClient;
using ZeepkistNetworking;

namespace AuthorTimeHunting.Patches;

/// <summary>Drops the server's answer to a chat command ATH sent itself, before the chat shows it.</summary>
[HarmonyPatch(typeof(ZeepkistNetwork), "OnChatMessage")]
public class ZeepkistNetworkChatMessagePatch
{
	private static bool Prefix(ChatMessagePacket packet)
	{
		if (packet.Sender != 0U || packet.Message == null || Plugin.Instance.Services == null)
		{
			return true;
		}

		return !Plugin.Instance.Services.ServerReplies.Swallows(packet.Message);
	}
}
