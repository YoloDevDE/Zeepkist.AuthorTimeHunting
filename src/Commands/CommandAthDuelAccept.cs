using ZeepSDK.ChatCommands;

namespace AuthorTimeHunting.Commands;

/// <summary>Joins the duel the player is invited to, or says yes to what the opponent asks for in one.</summary>
public class CommandAthDuelAccept : ILocalChatCommand
{
	public string Prefix => "/";
	public string Command => "ath duel accept";

	public string Description => "Joins the duel you are invited to, or says yes to your opponent.";

	public void Handle(string arguments)
	{
		Plugin.Instance.Services.Duel.Accept();
	}
}
