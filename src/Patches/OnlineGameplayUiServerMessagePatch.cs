using AuthorTimeHunting.Community;
using AuthorTimeHunting.Service;
using AuthorTimeHunting.Util;
using HarmonyLib;
using TMPro;

namespace AuthorTimeHunting.Patches;

/// <summary>Hides a Community Medal Hunt's server message while ATH's own overlay shows the hunt.</summary>
[HarmonyPatch(typeof(OnlineGameplayUI), nameof(OnlineGameplayUI.SetServerMessageText))]
public class OnlineGameplayUiServerMessagePatch
{
	private static bool _described;

	private static void Postfix(string text, TMP_Text ___serverMessageText, TMP_Text ___serverMessageText_alternate)
	{
		Describe(___serverMessageText);
		Plugin plugin = Plugin.Instance;

		if (!plugin.MyConfig.HideServerMessage.Value || plugin.Services == null || !plugin.Services.CommunityOverlay.Visible)
		{
			return;
		}

		if (UiSwitch.Hidden || !CommunityMessage.IsHunt(text))
		{
			return;
		}

		___serverMessageText.text = "";
		___serverMessageText_alternate.text = "";
	}

	/// <summary>Logs the message box once: its size and how it sizes its text, which decide how much fits.</summary>
	private static void Describe(TMP_Text box)
	{
		if (_described || box == null)
		{
			return;
		}

		_described = true;
		Logger.LogDebug($"OnlineGameplayUiServerMessagePatch: The server message box is {box.rectTransform.rect.width:F0} x "
		                + $"{box.rectTransform.rect.height:F0}, font size {box.fontSize:F1}, auto size "
		                + $"{box.enableAutoSizing} ({box.fontSizeMin:F1} to {box.fontSizeMax:F1}), wrapping "
		                + $"{box.enableWordWrapping}, overflow {box.overflowMode}.");
	}
}
