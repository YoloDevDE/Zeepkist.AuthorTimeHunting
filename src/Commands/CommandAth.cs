using System;
using ZeepSDK.ChatCommands;

namespace AuthorTimeHunting.Commands;

/// <summary>
///     The mod's front door: /ath shows or hides the ATH window, exactly like the menu bar's ATH entry.
/// </summary>
public class CommandAth : ILocalChatCommand
{
	/// <summary>The player typed /ath in the chat: the ATH Menu opens or closes.</summary>
	public static event Action CommandTrigger;

	public string Prefix => "/";
	public string Command => "ath";

	public string Description => "Shows or hides the Author-Time-Hunting window.";

	public static void Raise()
	{
		CommandTrigger?.Invoke();
	}

	public void Handle(string arguments)
	{
		if (!string.IsNullOrWhiteSpace(arguments))
		{
			return;
		}

		Raise();
	}
}
