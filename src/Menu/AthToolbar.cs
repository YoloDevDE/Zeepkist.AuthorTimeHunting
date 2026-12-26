using System;
using AuthorTimeHunting.Service;
using Imui.Controls;
using Imui.Core;
using ZeepSDK.UI;
using Logger = AuthorTimeHunting.Util.Logger;

namespace AuthorTimeHunting.Menu;

/// <summary>ATH's dropdown in the game's top bar: the ATH Menu, Quickstart, the History and the HUD's windows.</summary>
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
		_services.Menu.Visible = Item(gui, "ATH Menu", _services.Menu.Visible);
		DrawQuickstart(gui);
		DrawHistory(gui);
		DrawUi(gui);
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

		PluginConfig config = Plugin.Instance.MyConfig;

		config.ShowRunBar.Value = Item(gui, "Run Bar", config.ShowRunBar.Value);
		config.ShowLevelCard.Value = Item(gui, "Level Card", config.ShowLevelCard.Value);
		config.ShowLevelCardMedals.Value = Item(gui, "Medals", config.ShowLevelCardMedals.Value);
		config.Splits.Value = Item(gui, "Splits", config.Splits.Value);
		config.ShowStopwatch.Value = Item(gui, "Stopwatch", config.ShowStopwatch.Value);

		DrawQuickEdit(gui);

		gui.EndMenu();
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

	/// <returns>The flipped state when the item was clicked, the given one otherwise.</returns>
	private static bool Item(ImGui gui, string label, bool on)
	{
		gui.Menu(label.AsSpan(), ref on);

		return on;
	}
}
