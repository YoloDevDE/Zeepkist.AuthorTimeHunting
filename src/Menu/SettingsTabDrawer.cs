using System.Text;
using AuthorTimeHunting.UI.Toolkit;
using BepInEx.Configuration;
using Imui.Controls;
using Imui.Core;
using ZeepSDK.Settings.Drawers;

namespace AuthorTimeHunting.Menu;

/// <summary>
///     One tab of ATH in the game's mod settings: the same rows as in the ATH Menu, with what the pointed one does as
///     a tooltip. While ATH is disabled, only the switch that enables it again.
/// </summary>
public class SettingsTabDrawer(SettingsTab tab) : IZeepSettingsDrawer
{
	/// <summary>How many characters a line of the tooltip takes, since it does not break lines itself.</summary>
	private const int _tooltipColumns = 70;

	public void Draw(ImGui gui, ZeepSettingsDrawContext context)
	{
		UiTheme.Read(gui);
		UiFields.Pointed = null;
		DrawRows(gui);
		DrawTooltip(gui);
	}

	private static void DrawEnabled(ImGui gui)
	{
		ConfigEntry<bool> enabled = Plugin.Instance.MyConfig.Enabled;

		enabled.Value = UiFields.Switch(gui, SettingsRows.EnabledLabel, enabled.Value, enabled.Description.Description);
	}

	private static void DrawTooltip(ImGui gui)
	{
		if (UiFields.Pointed == null)
		{
			return;
		}

		gui.Tooltip(
			Wrapped(UiFields.Pointed.Value.Description),
			gui.Input.MousePosition + gui.Style.Tooltip.OffsetPixels / gui.Canvas.ScreenScale
		);
	}

	private static string Wrapped(string text)
	{
		StringBuilder lines = new();
		int column = 0;

		foreach (string word in text.Split(' '))
		{
			bool breaks = column + word.Length > _tooltipColumns;

			lines.Append(breaks ? "\n" : "").Append(word).Append(' ');
			column = (breaks ? 0 : column) + word.Length + 1;
		}

		return lines.ToString();
	}

	private void DrawRows(ImGui gui)
	{
		if (Plugin.Instance.Services == null)
		{
			DrawEnabled(gui);
			return;
		}

		SettingsRows.Draw(gui, tab);

		if (tab != SettingsTab.General)
		{
			return;
		}

		UiFields.Group(gui, "MOD");
		DrawEnabled(gui);
	}
}
