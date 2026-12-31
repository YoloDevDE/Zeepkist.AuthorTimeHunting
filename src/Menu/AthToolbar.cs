using System;
using AuthorTimeHunting.Commands;
using AuthorTimeHunting.Enums;
using AuthorTimeHunting.Service;
using AuthorTimeHunting.States.Master.States;
using AuthorTimeHunting.UI.Toolkit;
using BepInEx.Configuration;
using Imui.Controls;
using Imui.Core;
using UnityEngine;
using ZeepSDK.UI;
using Logger = AuthorTimeHunting.Util.Logger;

namespace AuthorTimeHunting.Menu;

/// <summary>
///     ATH's dropdown in the game's menu bar: a hunt to start or resume, the ATH Menu and its Settings, the HUD with
///     its editor and windows, and the settings changed most. What starts something is held, and switches leave the dropdown
///     open.
/// </summary>
public class AthToolbar : IZeepToolbarDrawer
{
	/// <summary>The room for the lines beside a heading, in text sizes.</summary>
	private const float _headingLines = 4f;

	private readonly ModServices _services;

	public AthToolbar(ModServices services)
	{
		_services = services;
	}

	public string MenuTitle => "ATH";

	public void DrawMenuItems(ImGui gui)
	{
		try
		{
			DrawItems(gui);
		}
		catch (Exception e)
		{
			Logger.LogError($"AthToolbar: Draw failed: {e.Message}\n{e.StackTrace}");
		}
	}

	private void DrawItems(ImGui gui)
	{
		if (UiSwitch.Hidden)
		{
			DrawShowUi(gui);
			return;
		}

		DrawStart(gui);
		DrawMenuItem(gui);
		DrawSettings(gui);

		gui.Separator();
		DrawHud(gui);
		DrawGameplay(gui);
	}

	/// <summary>The only item while ATH's UI is hidden, for whoever forgot the key.</summary>
	private void DrawShowUi(ImGui gui)
	{
		if (!gui.Menu("Show ATH UI".AsSpan()))
		{
			return;
		}

		_services.UiSwitch.Toggle();
	}

	/// <summary>
	///     Quickstart, or Resume Run while a run is left behind. Neither while a hunt runs, a lobby still loads, or the
	///     ATH Menu is open, which has both.
	/// </summary>
	private void DrawStart(ImGui gui)
	{
		bool loading = GameStateObserver.IsInOnlineLobby && !GameStateObserver.IsLevelReady;

		if (_services.RunOverlay.ActiveRun != null || StateMasterCommunityHunt.IsActive || loading || _services.Menu.Visible)
		{
			return;
		}

		if (_services.Snapshots.Saved == null)
		{
			DrawQuickstart(gui);
			return;
		}

		if (!HoldItem(gui, "Resume Hunt", "Hold Resume Hunt to resume it"))
		{
			return;
		}

		AthRequests.Resume();
	}

	private void DrawQuickstart(ImGui gui)
	{
		if (!HoldItem(gui, "Quickstart", "Hold Quickstart to start a hunt"))
		{
			return;
		}

		_services.Menu.Quickstart();
	}

	private void DrawSettings(ImGui gui)
	{
		if (!gui.Menu("Settings".AsSpan()))
		{
			return;
		}

		_services.Menu.ShowSettings();
	}

	private void DrawMenuItem(ImGui gui)
	{
		string label = _services.Menu.Visible ? "Close ATH Menu" : "ATH Menu";

		if (!gui.Menu(label.AsSpan()))
		{
			return;
		}

		_services.Menu.Toggle();
	}

	/// <summary>The HUD Editor, Quick Edit and Simulate, without their heading while there is none of them to show.</summary>
	private void DrawEditors(ImGui gui)
	{
		if (!EditorOpens() && !_services.AdjustUi.Visible && !_services.QuickEdit.CanOpen)
		{
			return;
		}

		Heading(gui, "HUD Editor");
		DrawHudEditor(gui);
		DrawQuickEdit(gui);
		DrawSimulate(gui);
	}

	/// <summary>
	///     On the level it is driven on, or from the game's menus, where it brings a lobby of its own. Not from the level
	///     editor, which it would leave, and not over the ATH Menu, which has it too.
	/// </summary>
	private bool EditorOpens()
	{
		if (AdjustUiWindow.OpensInLevel)
		{
			return true;
		}

		bool inMenus = GameStateObserver.Location is GameLocation.MainMenu or GameLocation.OnlineMenu;

		return inMenus && !_services.Menu.Visible;
	}

	/// <summary>The HUD Editor: held to open, a click to close it like its X.</summary>
	private void DrawHudEditor(ImGui gui)
	{
		if (_services.AdjustUi.Visible)
		{
			DrawCloseEditor(gui);
			return;
		}

		if (!EditorOpens() || !HoldItem(gui, "Open HUD Editor", "Hold Open HUD Editor to open it"))
		{
			return;
		}

		AthRequests.AdjustUi();
	}

	private void DrawCloseEditor(ImGui gui)
	{
		string label = _services.AdjustUi.Testing ? "Close Animation Test" : "Close HUD Editor";

		if (!gui.Menu(label.AsSpan()))
		{
			return;
		}

		_services.AdjustUi.Finish();
	}

	private void DrawHud(ImGui gui)
	{
		if (!gui.BeginMenu("HUD"))
		{
			return;
		}

		DrawEditors(gui);
		DrawAthHud(gui);
		DrawPauseMenu(gui);

		gui.EndMenu();
	}

	private static void DrawAthHud(ImGui gui)
	{
		PluginConfig config = Plugin.Instance.MyConfig;

		Heading(gui, "ATH HUD");
		Switch(gui, "Hunt Bar", config.ShowRunBar);
		Switch(gui, "Team Panel", config.ShowTeamPanel);
		Switch(gui, "Duel Progress", config.ShowDuelProgress);
		Switch(gui, "Level Card", config.ShowLevelCard);
		Switch(gui, "Medals", config.ShowLevelCardMedals);
		Switch(gui, "Stopwatch", config.ShowStopwatch);
		Switch(gui, "Splits", config.Splits);
		Switch(gui, "Start Lights", config.StartLights);
		Switch(gui, "Attempt Counter", config.StartAttempt);
	}

	private static void DrawGameplay(ImGui gui)
	{
		PluginConfig config = Plugin.Instance.MyConfig;

		Choice(gui, "Autoskip", config.Autoskip, SettingsRows.AutoskipName);
		Switch(gui, "Autorespawn on Medal Miss", config.Autorespawn);
	}

	/// <summary>What ATH puts into the game's own pause menu.</summary>
	private static void DrawPauseMenu(ImGui gui)
	{
		PluginConfig config = Plugin.Instance.MyConfig;

		Heading(gui, "Zeepkist Pause Menu");
		Choice(gui, "Show \"ATH Menu\" Button in Pause Menu", config.PauseMenuButton, SettingsRows.PauseMenuButtonName);
		Switch(gui, "Show Hunt Buttons in Pause Menu", config.PauseMenuHuntButtons);
	}

	/// <summary>The Simulate window on and off, only while the HUD Editor is open.</summary>
	private void DrawSimulate(ImGui gui)
	{
		if (!_services.AdjustUi.Edits)
		{
			return;
		}

		_services.HudSimulate.Shown = gui.Checkbox(_services.HudSimulate.Shown, "Simulate".AsSpan());
	}

	/// <summary>Quick Edit, only while a hunt is on the HUD.</summary>
	private void DrawQuickEdit(ImGui gui)
	{
		if (!_services.QuickEdit.CanOpen || !gui.Menu("Quick Edit".AsSpan()))
		{
			return;
		}

		_services.QuickEdit.Open();
	}

	/// <summary>A title in a dividing line, wide enough to keep some line on both sides of it.</summary>
	private static void Heading(ImGui gui, string title)
	{
		float size = gui.Style.Layout.TextSize;
		float width = Mathf.Max(gui.GetLayoutWidth(), UiText.Width(gui, title, size) + size * _headingLines);

		gui.AddSpacingIfLayoutFrameNotEmpty();
		ImSeparator.Separator(gui, title.AsSpan(), gui.AddLayoutRect(width, gui.GetRowHeight()));
	}

	/// <summary>A checkbox, whose click leaves the dropdown open for the next one.</summary>
	private static void Switch(ImGui gui, string label, ConfigEntry<bool> entry)
	{
		entry.Value = gui.Checkbox(entry.Value, label.AsSpan());
	}

	/// <summary>A submenu with every option of a setting, as radio buttons. A click leaves it open.</summary>
	private static void Choice<T>(ImGui gui, string label, ConfigEntry<T> entry, Func<T, string> name)
	{
		if (!gui.BeginMenu(label))
		{
			return;
		}

		foreach (T option in Enum.GetValues(typeof(T)))
		{
			bool picked = entry.Value.Equals(option);

			if (gui.Radio(picked, name(option).AsSpan()) != picked)
			{
				entry.Value = option;
			}
		}

		gui.EndMenu();
	}

	/// <summary>An item that starts something: true once held, and only then the dropdown closes.</summary>
	private static bool HoldItem(ImGui gui, string label, string hint)
	{
		uint id = gui.GetNextControlId();
		bool pressed = gui.Menu(label.AsSpan());
		Vector2 corner = gui.GetLayoutPosition();
		ImRect row = new(corner.x, corner.y, gui.GetLayoutWidth(), gui.GetRowHeight());

		StayOpen(gui);

		if (!UiHold.Track(gui, row, id, pressed, hint, UiHold.StartSeconds))
		{
			return false;
		}

		gui.GetCurrentScope<ImMenuState>().Clicked = id;

		return true;
	}

	/// <summary>Imui closes a dropdown that remembers a click, so the click on the item drawn last is forgotten.</summary>
	private static void StayOpen(ImGui gui)
	{
		gui.GetCurrentScope<ImMenuState>().Clicked = 0;
	}
}
