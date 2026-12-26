using AuthorTimeHunting.Commands;
using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.Util;
using Imui.Core;
using UnityEngine;
using ZeepSDK.Settings;
using ZeepSDK.Settings.Drawers;

namespace AuthorTimeHunting.Menu;

/// <summary>
///     The note on top of the HUD tab in the game's mod settings: that the HUD is best set up in Adjust UI, that these
///     are the same settings as ATH's own, and a button that opens Adjust UI.
/// </summary>
public class HudSettingsNotice : IZeepSettingsDrawer
{
	private const string _text = "The HUD is best set up in the HUD Editor, where every change shows on a made-up "
	                             + "hunt as you make it: ATH Menu > Settings > HUD, or the button below. The settings "
	                             + "under it are the same ones the HUD Editor changes, kept in step with ATH's own.";

	public void Draw(ImGui gui, ZeepSettingsDrawContext context)
	{
		UiTheme.Read(gui);
		UiText.Paragraph(gui, _text, Color.Style.Status.Warning);

		if (!UiWidgets.IconButton(gui, UiMetrics.ButtonRow(gui), UiIcon.Sliders, "Open HUD Editor",
			    Color.Style.Action.Resume))
		{
			return;
		}

		SettingsApi.CloseModSettings();
		AthRequests.AdjustUi();
	}
}
