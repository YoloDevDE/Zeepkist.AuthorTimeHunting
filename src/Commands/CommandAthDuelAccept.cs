using ZeepSDK.ChatCommands;

namespace AuthorTimeHunting.Commands;

/// <summary>Says yes to a challenge, like Accept on its window.</summary>
public class CommandAthDuelAccept : ILocalChatCommand
{
	public string Prefix => "/";
	public string Command => "ath duel accept";

	public string Description => "Accepts the duel you were challenged to.";

	public void Handle(string arguments)
	{
		Plugin.Instance.Services.Duel.Accept();
	}
}
