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

	/// <summary>How wide the prompt before turning ATH off is, in rows.</summary>
	private const float _promptRows = 30f;

	/// <summary>ATH enabled was unticked: the page asks first, since turning off closes the menu.</summary>
	private bool _confirmingOff;

	/// <summary>The prompt just opened: its first button takes the focus.</summary>
	private bool _focusPrompt;

	/// <summary>Until when a second click on the reset button deletes everything.</summary>
	private float _resetArmedUntil;

	/// <summary>Grouped and named the way the game's mod settings show them.</summary>
	/// <returns>True once every recorded run was deleted.</returns>
	public bool Draw(ImGui gui)
	{
		PluginConfig config = Plugin.Instance.MyConfig;

		if (_confirmingOff)
		{
			DrawTurnOffPrompt(gui, config);

			return false;
		}

		UiWidgets.Heading(gui, UiMetrics.Row(gui, 0.85f), "GENERAL");
		DrawEnabled(gui, config);
		UiText.Paragraph(gui, "Turned off, ATH is gone until you turn it on again in File > Settings.",
			Color.Style.Text.Muted);
		UiFields.Toggle(gui, "Quick Reset", config.QuickReset);
		UiText.Paragraph(gui, "After an author time, respawn for the next level. Grind This Level keeps it.",
			Color.Style.Text.Muted);
		UiFields.Toggle(gui, "Skip Tutorial", config.SkipTutorial);
		UiText.Paragraph(gui, "The start window opens on its overview, not on the tutorial's first page.",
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
		UiWidgets.Heading(gui, UiMetrics.Row(gui, 0.85f), "COMMUNITY HUNT");
		UiFields.Toggle(gui, "Hide Server Message", config.HideServerMessage);
		UiFields.Toggle(gui, "Count Manual Levels", config.CountManualLevels);
		UiFields.Text(gui, "Lobby Name", config.LobbyName);
		UiFields.Toggle(gui, "Live Times", config.LiveTimes);
		UiFields.Toggle(gui, "Debug Whispers", config.DebugWhispers);

		gui.AddSpacing();
		UiWidgets.Heading(gui, UiMetrics.Row(gui, 0.85f), "MISC");
		UiFields.Toggle(gui, "Save Playlist on Run End", config.SavePlaylistOnRunEnd);

		gui.AddSpacing();
		UiWidgets.Heading(gui, UiMetrics.Row(gui, 0.85f), "BACKEND");
		UiFields.Text(gui, "GraphQL URL", config.GraphQlUrl);
		UiFields.Text(gui, "GTR URL", config.GtrUrl);

		gui.AddSpacing();
		bool reset = DrawReset(gui);

		gui.AddSpacing();
		DrawHelpButtons(gui);

		return reset;
	}

	/// <summary>B while the prompt is open closes it. False when there was none.</summary>
	public bool Dismiss()
	{
		if (!_confirmingOff)
		{
			return false;
		}

		_confirmingOff = false;

		return true;
	}

	/// <summary>Unticking it does not turn ATH off yet: it opens the prompt that asks first.</summary>
	private void DrawEnabled(ImGui gui, PluginConfig config)
	{
		if (UiFields.Toggle(gui, "ATH enabled", config.Enabled.Value))
		{
			return;
		}

		_confirmingOff = true;
		_focusPrompt = true;
	}

	/// <summary>
	///     A card in the middle of the page, alone on it, so nothing behind it can be clicked: turning ATH off closes
	///     the menu and only the game's mod settings bring it back.
	/// </summary>
	private void DrawTurnOffPrompt(ImGui gui, PluginConfig config)
	{
		ImRect view = gui.Layout.GetBoundsRect();
		float pad = UiMetrics.Gap(gui) * 2f;
		float width = Mathf.Min(view.W, gui.GetRowHeight() * _promptRows);
		float text = gui.Style.Layout.TextSize;
		string message = "Are you sure? The menu will close, and ATH stays off until you turn it on again in the "
		                 + "General Mod Settings.";
		float words = UiText.WrappedHeight(gui, message, text, width - pad * 2f);
		float button = UiMetrics.ButtonHeight(gui);
		float title = gui.GetRowHeight() * 1.6f;
		float height = pad * 3f + title + words + button + gui.Style.Layout.InnerSpacing;
		ImRect card = new(view.X + (view.W - width) * 0.5f, view.Center.y - height * 0.5f, width, height);
		UiColumn rows = new(card.WithPadding(pad), 1f);

		gui.Canvas.Rect(card, Color.Style.Surface.Panel, pad * 0.3f);
		gui.Canvas.RectOutline(card, Color.Style.Action.Stop, 2f, pad * 0.3f);
		UiText.Draw(gui, "TURN ATH OFF?", Color.Style.Text.Strong, rows.Row(title), text * 1.4f, 0f);
		UiText.Wrapped(gui, message, Color.Style.Text.Default, rows.Row(words), text);
		rows.Space(pad + gui.Style.Layout.InnerSpacing);
		DrawPromptButtons(gui, rows.Row(button), config);
	}

	private void DrawPromptButtons(ImGui gui, ImRect row, PluginConfig config)
	{
		FocusPrompt();

		if (UiWidgets.IconButton(gui, UiWidgets.Column(gui, row, 0, 2), UiIcon.Back, "Keep ATH On",
			    Color.Style.Action.Restart))
		{
			_confirmingOff = false;
		}

		if (!UiWidgets.IconButton(gui, UiWidgets.Column(gui, row, 1, 2), UiIcon.Exit, "Turn ATH Off",
			    Color.Style.Action.Stop))
		{
			return;
		}

		_confirmingOff = false;
		config.Enabled.Value = false;
	}

	private void FocusPrompt()
	{
		if (!_focusPrompt)
		{
			return;
		}

		_focusPrompt = false;
		UiFocus.FocusNext();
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
