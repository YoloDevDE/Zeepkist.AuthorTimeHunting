using System;
using AuthorTimeHunting.Commands;
using AuthorTimeHunting.Service;
using Imui.Controls;
using Imui.Core;
using ZeepSDK.UI;
using Logger = AuthorTimeHunting.Util.Logger;

namespace AuthorTimeHunting.Menu;

/// <summary>
///     ATH's dropdown in the game's menu bar: the ATH Menu, which opens from anywhere and leads to everything else, the
///     HUD Editor, and the HUD's windows, with the Simulate window while the HUD Editor is open.
/// </summary>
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
		DrawMenuItem(gui);
		DrawHudEditor(gui);
		DrawUi(gui);
	}

	private void DrawMenuItem(ImGui gui)
	{
		bool open = _services.Menu.Visible;

		if (Item(gui, "ATH Menu", open) == open)
		{
			return;
		}

		_services.Menu.Toggle();
	}

	/// <summary>The HUD Editor on and off, while it is open or can open on the level: off closes it like its X.</summary>
	private void DrawHudEditor(ImGui gui)
	{
		bool open = _services.AdjustUi.Visible;

		if ((!open && !AdjustUiWindow.OpensInLevel) || Item(gui, "HUD Editor", open) == open)
		{
			return;
		}

		if (open)
		{
			_services.AdjustUi.Finish();
			return;
		}

		AthRequests.AdjustUi();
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
		DrawSimulate(gui);

		gui.EndMenu();
	}

	/// <summary>The Simulate window on and off, only while the HUD Editor is open.</summary>
	private void DrawSimulate(ImGui gui)
	{
		if (!_services.AdjustUi.Visible)
		{
			return;
		}

		_services.HudSimulate.Shown = Item(gui, "Simulate", _services.HudSimulate.Shown);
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
