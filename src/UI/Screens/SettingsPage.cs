using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.Util;
using Imui.Controls;
using Imui.Core;
using UnityEngine;

namespace AuthorTimeHunting.UI.Screens;

/// <summary>The Settings page both ATH menus share: every entry of the plugin's config, the reset and the help.</summary>
public class SettingsPage
{
	/// <summary>How long the reset button waits for the second click that makes it delete.</summary>
	private const float _resetConfirmSeconds = 4f;

	/// <summary>Until when a second click on the reset button deletes everything.</summary>
	private float _resetArmedUntil;

	/// <summary>Grouped and named the way the game's mod settings show them.</summary>
	/// <returns>True once every recorded run was deleted.</returns>
	public bool Draw(ImGui gui)
	{
		PluginConfig config = Plugin.Instance.MyConfig;

		UiWidgets.Heading(gui, UiMetrics.Row(gui, 0.85f), "GENERAL");
		UiFields.Toggle(gui, "ATH enabled", config.Enabled);
		UiText.Paragraph(gui, "Turned off, ATH is gone until you turn it on again in File > Settings.",
			Color.Style.Text.Muted);
		UiFields.Toggle(gui, "Quick Reset", config.QuickReset);
		UiText.Paragraph(gui, "After an author time, respawn for the next level. Grind This Level keeps it.",
			Color.Style.Text.Muted);

		gui.AddSpacing();
		UiWidgets.Heading(gui, UiMetrics.Row(gui, 0.85f), "START LIGHTS");
		UiFields.Toggle(gui, "Start Lights", config.StartLights);
		UiFields.Number(gui, "Pitch (semitones)", config.StartLightPitch, 1, -12, 12);
		UiFields.Number(gui, "Go Step (semitones)", config.StartLightGoStep, 1, 0, 24);

		gui.AddSpacing();
		UiWidgets.Heading(gui, UiMetrics.Row(gui, 0.85f), "SOUND");
		UiFields.Toggle(gui, "Sounds", config.Sounds);
		UiFields.Number(gui, "Volume (%)", config.SoundVolume, 5, 0, 100);

		gui.AddSpacing();
		UiWidgets.Heading(gui, UiMetrics.Row(gui, 0.85f), "RACE TIMER");
		UiFields.Toggle(gui, "Checkpoint Splits", config.Splits);
		UiFields.Toggle(gui, "Medals in the Leaderboard", config.LeaderboardMedals);

		gui.AddSpacing();
		UiWidgets.Heading(gui, UiMetrics.Row(gui, 0.85f), "HUD");
		RunBarPicker.Draw(gui, config);
		UiFields.Number(gui, "Run Bar Offset X", config.RunBarOffsetX, 5, -500, 500);
		UiFields.Number(gui, "Run Bar Offset Y", config.RunBarOffsetY, 5, -500, 500);
		UiFields.Number(gui, "Run Bar Opacity (%)", config.RunBarOpacity, 5, 0, 100);
		UiFields.Number(gui, "Level Card Opacity (%)", config.LevelCardOpacity, 5, 0, 100);

		gui.AddSpacing();
		UiWidgets.Heading(gui, UiMetrics.Row(gui, 0.85f), "MISC");
		UiFields.Toggle(gui, "Save Playlist on Run End", config.SavePlaylistOnRunEnd);

		gui.AddSpacing();
		UiWidgets.Heading(gui, UiMetrics.Row(gui, 0.85f), "BACKEND");
		UiFields.Url(gui, "GraphQL URL", config.GraphQlUrl);
		UiFields.Url(gui, "GTR URL", config.GtrUrl);

		gui.AddSpacing();
		bool reset = DrawReset(gui);

		gui.AddSpacing();
		DrawHelpButtons(gui);

		return reset;
	}

	/// <summary>Deletes every recorded run. The first click only arms it; the second, within a few seconds, deletes.</summary>
	private bool DrawReset(ImGui gui)
	{
		UiWidgets.Heading(gui, UiMetrics.Row(gui, 0.85f), "PROGRESS");

		bool armed = Time.unscaledTime < _resetArmedUntil;
		string label = armed ? "Click again to delete every run" : "Reset All Progress";

		if (!UiWidgets.IconButton(gui, UiMetrics.ButtonRow(gui), UiIcon.Warning, label, Color.Style.Action.Stop))
		{
			return false;
		}

		if (!armed)
		{
			_resetArmedUntil = Time.unscaledTime + _resetConfirmSeconds;

			return false;
		}

		_resetArmedUntil = 0f;
		Plugin.Instance.Services.History.Clear();
		FrogNotification.Info("Every run deleted - a fresh start");

		return true;
	}

	private static void DrawHelpButtons(ImGui gui)
	{
		ImRect row = UiMetrics.ButtonRow(gui);

		if (UiWidgets.IconButton(gui, UiWidgets.Column(gui, row, 0, 2), UiIcon.Info, "What is ATH?",
			    Color.Style.Action.Restart))
		{
			Plugin.Instance.Services.Welcome.Visible = true;
		}

		if (UiWidgets.IconButton(gui, UiWidgets.Column(gui, row, 1, 2), UiIcon.Info, "How do I use it?",
			    Color.Style.Action.Restart))
		{
			Plugin.Instance.Services.Help.Visible = true;
		}
	}
}
