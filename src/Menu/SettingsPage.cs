using AuthorTimeHunting.Service;
using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.Util;
using Imui.Controls;
using Imui.Core;
using UnityEngine;

namespace AuthorTimeHunting.Menu;

/// <summary>The Settings page both ATH menus share: the settings, the switch that turns ATH off and the reset.</summary>
public class SettingsPage
{
	/// <summary>How long the reset button waits for the second click that makes it delete.</summary>
	/// <summary>How long Reset All Progress is held, longer than anything else.</summary>
	private const float _resetSeconds = 2f;

	/// <summary>How wide the prompt before turning ATH off is, in rows.</summary>
	private const float _promptRows = 30f;

	private const string _resetLabel = "Reset All Progress";

	private const string _resetDescription = "Clears your History, your trophies and the medals counted from them. Hold it. ATH "
	                                         + "makes a backup first, and the old files move to the folder \"deleted\".";

	private const string _backupLabel = "Open Backup Folder";

	private const string _backupDescription =
		"Opens the folder with ATH's files. \"backups\" has your hunts, trophies, gamemodes and settings of the last 20 days you "
		+ "played, \"deleted\" everything you deleted. To go back to a backup, close Zeepkist and copy its .json files into the "
		+ "folder this opens.";

	private const string _nothingPointed = "Point at a setting to read what it does. LB and RB on the controller "
	                                       + "switch the tabs.";

	private static readonly SettingsTab[] _tabs =
		[SettingsTab.General, SettingsTab.Sound, SettingsTab.Hotkeys, SettingsTab.Developer];

	/// <summary>The settings on the left, what the pointed one does on the right.</summary>
	private readonly UiDescribedPage _page = new();

	private readonly UiTabs _tabBar = new();

	/// <summary>ATH was switched to Disabled: the page asks first, since turning off closes the menu.</summary>
	private bool _confirmingOff;

	/// <summary>The prompt just opened: its first button takes the focus.</summary>
	private bool _focusPrompt;

	private SettingsTab _tab = SettingsTab.General;

	/// <summary>
	///     Grouped and named the way the game's mod settings show them, in a column on the left that scrolls; on the
	///     right, what the setting under the pointer or the focus does, as the game's mod settings say it.
	/// </summary>
	public void Draw(ImGui gui)
	{
		PluginConfig config = Plugin.Instance.MyConfig;

		if (_confirmingOff)
		{
			DrawTurnOffPrompt(gui, config);

			return;
		}

		_page.Draw(gui, () => DrawTabs(gui), () => DrawSettings(gui, config), "Settings", _nothingPointed);
	}

	public void Open(SettingsTab tab)
	{
		_tab = tab;
		_page.Forget();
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

	private void DrawTabs(ImGui gui)
	{
		SettingsTab open = _tab;

		_tab = _tabBar.Bar(gui, _tabs, open, tab => tab.ToString(), _ => false);

		if (_tab == open)
		{
			return;
		}

		_page.Forget();
	}

	/// <summary>The settings of the open tab in the folder under the tabs.</summary>
	private bool DrawSettings(ImGui gui, PluginConfig config)
	{
		_tabBar.Begin(gui);

		DrawTab(gui, config);
		_tabBar.End(gui);

		return false;
	}

	/// <summary>The settings of the open tab. Only General turns ATH off and resets the progress.</summary>
	private void DrawTab(ImGui gui, PluginConfig config)
	{
		SettingsRows.Draw(gui, _tab);

		if (_tab != SettingsTab.General)
		{
			return;
		}

		UiFields.Group(gui, "MOD");
		DrawEnabled(gui, config);
		DrawBackups(gui);
		DrawReset(gui);
	}

	/// <summary>Disabled does not turn ATH off yet: it opens the prompt that asks first.</summary>
	private void DrawEnabled(ImGui gui, PluginConfig config)
	{
		if (UiFields.Switch(gui, SettingsRows.EnabledLabel, config.Enabled.Value,
			    config.Enabled.Description.Description))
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
		string message = "Are you sure? The menu will close, and ATH stays off until you enable it again in the "
		                 + "game's mod settings.";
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

	/// <summary>Takes every hunt and trophy away once held, after a backup. Nothing is lost: the files move to the deleted ones.</summary>
	private static void DrawReset(ImGui gui)
	{
		ImRect button = UiMetrics.ButtonRow(gui);

		UiFields.Describe(gui, button, _resetLabel, _resetDescription);

		if (!UiHold.Button(gui, button, $"Hold {_resetLabel} to clear your History and your trophies", _resetSeconds,
			    () => UiWidgets.IconButton(gui, button, UiIcon.Warning, _resetLabel, Color.Style.Action.Stop)))
		{
			return;
		}

		ModServices services = Plugin.Instance.Services;

		if (!ProgressVault.BackUp(Plugin.Instance.Config) || !services.History.Clear() || !services.Trophies.Clear())
		{
			FrogNotification.Error("Not everything could be reset. The log says why");
			return;
		}

		FrogNotification.Info("A fresh start. Your old hunts and trophies are in the backup folder");
	}

	private static void DrawBackups(ImGui gui)
	{
		ImRect button = UiMetrics.ButtonRow(gui);

		UiFields.Describe(gui, button, _backupLabel, _backupDescription);

		if (!UiWidgets.IconButton(gui, button, UiIcon.History, _backupLabel, Color.Style.Action.Skip))
		{
			return;
		}

		ProgressVault.OpenFolder();
	}
}
