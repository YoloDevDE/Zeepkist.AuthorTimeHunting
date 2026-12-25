using System;
using AuthorTimeHunting.Service;
using AuthorTimeHunting.UI.Views;
using Imui.Controls;
using Imui.Core;
using UnityEngine;
using ZeepSDK.UI;
using Logger = AuthorTimeHunting.Util.Logger;

namespace AuthorTimeHunting.UI.Screens;

/// <summary>
///     The top bar's way into the developer panel. Its own entry rather than a line in the ATH
///     menu, so players never trip over a button that hands out author times.
/// </summary>
public class AthDebugToolbar : IZeepToolbarDrawer
{
	private const float _minScale = 0.25f;
	private const float _maxScale = 1f;
	private const float _scaleStep = 0.05f;

	/// <summary>A menu sizes itself to its items, so the slider brings its own width.</summary>
	private const float _sliderWidth = 200f;

	private readonly ModServices _services;

	public AthDebugToolbar(ModServices services)
	{
		_services = services;
	}

	public string MenuTitle => "ATH Debug";

	public void DrawMenuItems(ImGui gui)
	{
		try
		{
			if (gui.Menu(Label().AsSpan()))
			{
				_services.Debug.Toggle();
			}

			DrawFakeRecap(gui);
			DrawScale(gui);
		}
		catch (Exception e)
		{
			Logger.LogError($"AthDebugToolbar: Draw failed: {e.Message}\n{e.StackTrace}");
		}
	}

	/// <summary>A made-up recap with Legendary and Mythic trophies, to watch how they come on.</summary>
	private static void DrawFakeRecap(ImGui gui)
	{
		if (!gui.Menu("Fake Recap".AsSpan()))
		{
			return;
		}

		DebugPanel.ShowFakeRecap(TrophyTier.Legendary);
	}

	private void DrawScale(ImGui gui)
	{
		DebugPanel panel = _services.Debug;

		gui.Text($"Panel Scale: {Mathf.RoundToInt(panel.Scale * 100f)}%".AsSpan());
		panel.Scale = gui.Slider(panel.Scale, _minScale, _maxScale, new ImSize(_sliderWidth, gui.GetRowHeight()),
			_scaleStep);
	}

	private string Label()
	{
		return _services.Debug.Visible ? "Close Debug Panel" : "Open Debug Panel";
	}
}
