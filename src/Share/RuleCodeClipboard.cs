using AuthorTimeHunting.Util;
using UnityEngine;

namespace AuthorTimeHunting.Share;

/// <summary>Puts a rule code into the clipboard and says so.</summary>
public static class RuleCodeClipboard
{
	public static void Copy(string code)
	{
		GUIUtility.systemCopyBuffer = code;
		FrogNotification.Success("Code copied");
	}
}
