using System;
using System.Collections.Generic;
using System.Linq;
using AuthorTimeHunting.LevelCard;
using AuthorTimeHunting.QuickEdit;
using AuthorTimeHunting.RunBar;
using AuthorTimeHunting.Service;
using AuthorTimeHunting.States;
using AuthorTimeHunting.States.Ath;
using AuthorTimeHunting.UI.Toolkit;
using Imui.Core;
using UnityEngine;
using ZeepSDK.UI;
using Logger = AuthorTimeHunting.Util.Logger;

namespace AuthorTimeHunting.Hud;

/// <summary>
///     Draws the HUD elements of a hunt: each where its settings put it, after the Hunt Bar and the others in the same place
///     (<see cref="HudStack" />).
/// </summary>
public class HudElements : IZeepGUIDrawer
{
	/// <summary>How long an attempt has to have been driven before Auto turns an element Compact, in seconds.</summary>
	private const float _autoDelaySeconds = 1.5f;

	/// <summary>In the order they stand in when they share a place and a priority.</summary>
	private readonly List<HudElement> _elements;

	/// <summary>Comes in after the Hunt Bar.</summary>
	private readonly UiFadeIn _fade = new(1.5f);

	public HudElements(MedalArt medals)
	{
		_elements = [new LevelCard.LevelCard(), new MedalsCard(medals), new SplitsPanel()];
	}

	public IHuntRun ActiveRun { get; set; }

	public bool Visible { get; set; } = true;

	public void OnZeepGUI(ImGui gui)
	{
		UiTheme.Read(gui);

		if (!Visible)
		{
			return;
		}

		try
		{
			Draw(gui);
		}
		catch (Exception e)
		{
			Logger.LogError($"HudElements: Draw failed, hiding them: {e.Message}\n{e.StackTrace}");
			Visible = false;
		}
	}

	/// <summary>A hunt starts, so the elements fade in once. After that they come and go at once.</summary>
	public void FadeIn()
	{
		_fade.Restart();
	}

	private void Draw(ImGui gui)
	{
		RunHudView view = RunHudView.ForFrame(ActiveRun);

		if (view == null)
		{
			return;
		}

		_fade.Begin(gui);

		try
		{
			DrawElements(gui, view, ActiveRun.Ctx);
		}
		finally
		{
			_fade.End(gui);
		}
	}

	/// <summary>Every element is measured before the first is placed, since those in the same place make room for each other.</summary>
	private void DrawElements(ImGui gui, RunHudView view, AthCtx ctx)
	{
		bool driving = ctx.CurrentLevel?.IsTiming == true && GameStateObserver.RunTime >= _autoDelaySeconds;

		_elements.ForEach(element => element.Follow(driving));

		List<HudElement> shown = [.. _elements.Where(element => element.Enabled)];
		List<Vector2> sizes = [.. shown.Select(element => element.Measure(gui, ctx))];
		List<ImRect?> docks = [.. shown.Select((element, index) => element.Dock(gui, sizes[index]))];
		List<(HudWindow Window, Vector2 Size)> stack =
		[
			(Plugin.Instance.MyConfig.RunBarWindow, Plugin.Instance.Services.RunOverlay.Footprint),
			.. shown.Select((element, index) => (element.Window, docks[index] == null ? sizes[index] : Vector2.zero))
		];

		for (int index = 0; index < shown.Count; index++)
		{
			ImRect rect = docks[index] ?? HudStack.Place(gui, stack, index + 1, HudElement.Spacing(gui));

			shown[index].Draw(gui, rect, view, ctx);
		}
	}
}
