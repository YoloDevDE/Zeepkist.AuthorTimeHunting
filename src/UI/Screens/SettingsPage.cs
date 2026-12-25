using AuthorTimeHunting.UI.Hud;
using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.Util;
using Imui.Controls;
using Imui.Core;
using UnityEngine;

namespace AuthorTimeHunting.UI.Screens;

/// <summary>The Settings page both ATH menus share: every entry of the plugin's config and the reset.</summary>
public class SettingsPage
{
	/// <summary>How long the reset button waits for the second click that makes it delete.</summary>
	private const float _resetConfirmSeconds = 4f;

	/// <summary>How wide the prompt before turning ATH off is, in rows.</summary>
	private const float _promptRows = 30f;

	private const float _headingRows = 0.85f;

	private const string _resetLabel = "Reset All Progress";

	private const string _resetDescription = "Deletes every run in your History, and the trophies and medals counted "
	                                         + "from them. Click it twice within a few seconds to be sure.";

	private const string _nothingPointed = "Point at a setting to read what it does. LB and RB on the controller "
	                                       + "switch the tabs.";

	private static readonly MedalListMode[] _medalModes =
	[
		MedalListMode.FromMinimum, MedalListMode.Relevant, MedalListMode.Next, MedalListMode.Adjacent,
		MedalListMode.All, MedalListMode.None
	];

	private static readonly SplitRowMode[] _splitRows =
		[SplitRowMode.All, SplitRowMode.Adjacent, SplitRowMode.Driven, SplitRowMode.Last, SplitRowMode.None];

	private static readonly SplitColumnMode[] _splitColumns =
	[
		SplitColumnMode.Full, SplitColumnMode.Time, SplitColumnMode.Delta, SplitColumnMode.Speed,
		SplitColumnMode.Compact
	];

	private static readonly SettingsTab[] _tabs =
		[SettingsTab.General, SettingsTab.Sound, SettingsTab.Hud, SettingsTab.Community, SettingsTab.Backend];

	/// <summary>The settings on the left, what the pointed one does on the right.</summary>
	private readonly UiDescribedPage _page = new();

	private readonly UiTabs _tabBar = new();

	/// <summary>ATH enabled was unticked: the page asks first, since turning off closes the menu.</summary>
	private bool _confirmingOff;

	/// <summary>The prompt just opened: its first button takes the focus.</summary>
	private bool _focusPrompt;

	/// <summary>Until when a second click on the reset button deletes everything.</summary>
	private float _resetArmedUntil;

	private SettingsTab _tab = SettingsTab.General;

	/// <summary>
	///     Grouped and named the way the game's mod settings show them, in a column on the left that scrolls; on the
	///     right, what the setting under the pointer or the focus does, as the game's mod settings say it.
	/// </summary>
	/// <returns>True once every recorded run was deleted.</returns>
	public bool Draw(ImGui gui)
	{
		PluginConfig config = Plugin.Instance.MyConfig;

		if (_confirmingOff)
		{
			DrawTurnOffPrompt(gui, config);

			return false;
		}

		return _page.Draw(gui, () => DrawSettings(gui, config), "Settings", _nothingPointed);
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

	/// <summary>The tabs, then the settings of the open one in the folder under them.</summary>
	private bool DrawSettings(ImGui gui, PluginConfig config)
	{
		_tab = _tabBar.Begin(gui, _tabs, _tab, TabName);

		bool reset = DrawTab(gui, config);

		_tabBar.End(gui);

		return reset;
	}

	/// <summary>The settings of the open tab. Only General resets the progress.</summary>
	private bool DrawTab(ImGui gui, PluginConfig config)
	{
		switch (_tab)
		{
			case SettingsTab.Sound:
				SoundControls.Draw(gui, config);
				return false;
			case SettingsTab.Hud:
				DrawHud(gui, config);
				return false;
			case SettingsTab.Community:
				UiFields.Toggle(gui, "Hide Server Message", config.HideServerMessage);
				UiFields.Toggle(gui, "Count Manual Levels", config.CountManualLevels);
				UiFields.Toggle(gui, "Debug Whispers", config.DebugWhispers);
				return false;
			case SettingsTab.Backend:
				Heading(gui, "DO NOT TOUCH! Only if you know what you are doing!");
				UiFields.Text(gui, "GraphQL URL", config.GraphQlUrl);
				UiFields.Text(gui, "GTR URL", config.GtrUrl);
				return false;
			default:
				return DrawGeneral(gui, config);
		}
	}

	private static string TabName(SettingsTab tab)
	{
		return tab switch
		{
			SettingsTab.Hud => "HUD",
			_ => tab.ToString()
		};
	}

	private bool DrawGeneral(ImGui gui, PluginConfig config)
	{
		DrawEnabled(gui, config);
		UiFields.Toggle(gui, "Quick Reset", config.QuickReset);
		UiFields.Toggle(gui, "Show Tutorial", config.ShowTutorial);
		UiFields.Toggle(gui, "Autostart", config.Autostart);
		UiFields.Slider(gui, "Autostart Countdown", config.AutostartSeconds, 5, PluginConfig.MinAutostartSeconds,
			PluginConfig.MaxAutostartSeconds, " s");
		gui.AddSpacing();

		return DrawReset(gui);
	}

	/// <summary>The race timer's splits, then where the Run Bar sits and how solid the HUD is.</summary>
	private static void DrawHud(ImGui gui, PluginConfig config)
	{
		UiFields.Toggle(gui, "Checkpoint Splits", config.Splits);
		config.SplitRows.Value = UiFields.Choice(gui, "Split Rows", config.SplitRows.Value, _splitRows,
			mode => mode.ToString(), config.SplitRows.Description.Description);
		config.SplitColumns.Value = UiFields.Choice(gui, "Split Columns", config.SplitColumns.Value, _splitColumns,
			mode => mode.ToString(), config.SplitColumns.Description.Description);
		RunBarPicker.Draw(gui, config);
		UiFields.Number(gui, "Run Bar Offset X", config.RunBarOffsetX, 5, -500, 500);
		UiFields.Number(gui, "Run Bar Offset Y", config.RunBarOffsetY, 5, -500, 500);
		UiFields.Slider(gui, "Run Bar Opacity", config.RunBarOpacity, 5, 0, 100, "%");
		UiFields.Slider(gui, "Level Card Opacity", config.LevelCardOpacity, 5, 0, 100, "%");
		config.LevelCardMedals.Value = UiFields.Choice(gui, "Level Card Medals", config.LevelCardMedals.Value,
			_medalModes, MedalModeName, config.LevelCardMedals.Description.Description);
	}

	private static string MedalModeName(MedalListMode mode)
	{
		return mode switch
		{
			MedalListMode.FromMinimum => "Minimum",
			MedalListMode.Adjacent => "Adjacent",
			_ => mode.ToString()
		};
	}

	private static void Heading(ImGui gui, string title)
	{
		gui.AddSpacing();
		UiWidgets.Heading(gui, UiMetrics.Row(gui, _headingRows), title);
	}

	/// <summary>Unticking it does not turn ATH off yet: it opens the prompt that asks first.</summary>
	private void DrawEnabled(ImGui gui, PluginConfig config)
	{
		if (UiFields.Toggle(gui, "ATH enabled", config.Enabled.Value, config.Enabled.Description.Description))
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
		UiWidgets.Heading(gui, UiMetrics.Row(gui, _headingRows), "PROGRESS");

		bool armed = Time.unscaledTime < _resetArmedUntil;
		string label = armed ? "Click again to delete every run" : _resetLabel;
		ImRect button = UiMetrics.ButtonRow(gui);

		UiFields.Describe(gui, button, _resetLabel, _resetDescription);

		if (!UiWidgets.IconButton(gui, button, UiIcon.Warning, label, Color.Style.Action.Stop))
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
}
