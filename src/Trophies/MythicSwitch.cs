using AuthorTimeHunting.UI.Toolkit;
using BepInEx.Configuration;
using Imui.Core;

namespace AuthorTimeHunting.Trophies;

/// <summary>The Reveal Mythics checkbox, wherever an earned mythic trophy shows.</summary>
public static class MythicSwitch
{
	/// <summary>Says whether it was switched.</summary>
	public static bool Draw(ImGui gui, ImRect row)
	{
		ConfigEntry<bool> entry = Plugin.Instance.MyConfig.RevealMythics;
		bool before = entry.Value;

		entry.Value = UiFields.Toggle(gui, row, "Reveal Mythics", before, entry.Description.Description);

		return entry.Value != before;
	}
}
