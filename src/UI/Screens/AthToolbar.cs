using System;
using AuthorTimeHunting.Service;
using BepInEx.Configuration;
using Imui.Controls;
using Imui.Core;
using ZeepSDK.UI;
using Logger = AuthorTimeHunting.Util.Logger;

namespace AuthorTimeHunting.UI.Screens;

/// <summary>ATH's dropdown in the game's top bar: the Mini Menu, and checkboxes for every window and on/off setting.</summary>
public class AthToolbar : IZeepToolbarDrawer
{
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
		_services.MiniMenu.Visible = Item(gui, "Mini Menu", _services.MiniMenu.Visible);
		DrawQuickstart(gui);
		DrawHistory(gui);
		DrawUi(gui);
		DrawSettings(gui);
	}

	/// <summary>Classic ATH straight away, the same as the menu's Quickstart tile. Gone while a hunt is running.</summary>
	private void DrawQuickstart(ImGui gui)
	{
		if (_services.SoloRun != null)
		{
			return;
		}

		if (!gui.Menu("Quickstart Hunt".AsSpan()))
		{
			return;
		}

		_services.Menu.Quickstart();
	}

	/// <summary>The menu, opened on every hunt this machine has recorded.</summary>
	private void DrawHistory(ImGui gui)
	{
		if (!gui.Menu("Challenge History".AsSpan()))
		{
			return;
		}

		_services.Menu.ShowHistory();
	}

	private void DrawUi(ImGui gui)
	{
		if (!gui.BeginMenu("UI"))
		{
			return;
		}

		_services.RunOverlay.Visible = Item(gui, "Run Bar", _services.RunOverlay.Visible);
		_services.LevelCard.Visible = Item(gui, "Level Card", _services.LevelCard.Visible);
		_services.Status.Visible = Item(gui, "Status", _services.Status.Visible);
		_services.LobbyMonitor.Visible = Item(gui, "Lobby Monitor", _services.LobbyMonitor.Visible);
		_services.Welcome.Visible = Item(gui, "Welcome", _services.Welcome.Visible);
		_services.Help.Visible = Item(gui, "Help", _services.Help.Visible);

		gui.EndMenu();
	}

	private static void DrawSettings(ImGui gui)
	{
		if (!gui.BeginMenu("Settings"))
		{
			return;
		}

		PluginConfig config = Plugin.Instance.MyConfig;

		Setting(gui, "Start Lights", config.StartLights);
		Setting(gui, "Checkpoint Splits", config.Splits);
		Setting(gui, "Medals in the Leaderboard", config.LeaderboardMedals);
		Setting(gui, "Save Playlist on Run End", config.SavePlaylistOnRunEnd);

		gui.EndMenu();
	}

	private static void Setting(ImGui gui, string label, ConfigEntry<bool> entry)
	{
		bool value = entry.Value;

		if (gui.Menu(label.AsSpan(), ref value))
		{
			entry.Value = value;
		}
	}

	/// <returns>The flipped state when the item was clicked, the given one otherwise.</returns>
	private static bool Item(ImGui gui, string label, bool on)
	{
		gui.Menu(label.AsSpan(), ref on);

		return on;
	}
}
