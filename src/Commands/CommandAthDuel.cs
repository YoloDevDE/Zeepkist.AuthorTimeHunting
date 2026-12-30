using ZeepSDK.ChatCommands;

namespace AuthorTimeHunting.Commands;

/// <summary>Asks whom in the lobby to challenge to a duel.</summary>
public class CommandAthDuel : ILocalChatCommand
{
	public string Prefix => "/";
	public string Command => "ath duel";

	public string Description => "Challenges someone in your lobby to a duel.";

	public void Handle(string arguments)
	{
		Plugin.Instance.Services.Duel.ChooseFromChat();
	}
}
