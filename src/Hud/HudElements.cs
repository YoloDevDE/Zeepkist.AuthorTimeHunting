using System;
using System.Collections.Generic;
using System.Linq;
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
///     Draws the HUD elements, in the order they stand in when they share a place and a priority: each where its settings put it,
///     after the Hunt Bar and the others in the same place (<see cref="HudStack" />).
/// </summary>
public class HudElements(List<HudElement> elements) : IZeepGUIDrawer
{
	/// <summary>How long an attempt has to have been driven before the elements turn Compact, in seconds.</summary>
	private const float _compactDelaySeconds = 1.5f;

	/// <summary>How long the HUD Editor shows what Compact looks like, in seconds.</summary>
	private const float _previewSeconds = 3f;

	/// <summary>Comes in after the Hunt Bar.</summary>
	private readonly UiFadeIn _fade = new(1.5f);

	/// <summary>Whether something went wrong that belongs to no element. Nothing shows until the next hunt starts.</summary>
	private bool _failed;

	/// <summary>Until when the elements are as they are while driving, to show it.</summary>
	private float _previewUntil;

	/// <summary>What was on the screen last frame.</summary>
	private List<HudElement> _shown = [];

	public IHuntRun ActiveRun { get; set; }

	/// <summary>Whether the hunt is on the HUD, which a pause takes off. What needs no hunt of your own stays.</summary>
	public bool Visible { get; set; } = true;

	/// <summary>Whether everything on the HUD looks as it does while driving, to show it.</summary>
	public bool PreviewsCompact => Time.unscaledTime < _previewUntil;

	private static bool IsDriving =>
		GameStateObserver.IsDrivingAttempt && GameStateObserver.RunTime >= _compactDelaySeconds && !GameStateObserver.HasFinished;

	/// <summary>A hunt starts, so the elements fade in once. After that they come and go at once.</summary>
	public void FadeIn()
	{
		_fade.Restart();
		_failed = false;
		elements.ForEach(element => element.Retry());
	}

	public void OnZeepGUI(ImGui gui)
	{
		UiTheme.Read(gui);

		if (_failed)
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
			_failed = true;
		}
	}

	/// <summary>For a moment the elements look as they do while driving.</summary>
	public void PreviewCompact()
	{
		_previewUntil = Time.unscaledTime + _previewSeconds;
	}

	/// <summary>Every element is measured before the first is placed, since those in the same place make room for each other.</summary>
	private static void DrawAll(ImGui gui, List<HudElement> shown, RunHudView view, AthCtx ctx)
	{
		List<Vector2> sizes = [.. shown.Select(element => element.Measure(gui, ctx))];
		List<ImRect?> docks = [.. shown.Select((element, index) => element.Dock(gui, sizes[index]))];
		List<(HudWindow Window, Vector2 Size)> stack =
		[
			(Plugin.Instance.MyConfig.RunBarWindow, Plugin.Instance.Services.RunOverlay.Footprint),
			.. shown.Select((element, index) => (element.Window, docks[index] == null ? sizes[index] : Vector2.zero)),
		];

		for (int index = 0; index < shown.Count; index++)
		{
			ImRect rect = docks[index] ?? OnScreen(gui, HudStack.Place(gui, stack, index + 1, HudElement.Spacing(gui)));

			shown[index].Draw(gui, rect, view, ctx);
		}
	}

	/// <summary>Moved back in where its offsets would take it off the screen.</summary>
	private static ImRect OnScreen(ImGui gui, ImRect rect)
	{
		ImRect screen = gui.Canvas.SafeScreenRect;
		float x = Mathf.Clamp(rect.X, screen.Left, Mathf.Max(screen.Left, screen.Right - rect.W));
		float y = Mathf.Clamp(rect.Y, Mathf.Min(screen.Bottom, screen.Top - rect.H), screen.Top - rect.H);

		return new ImRect(x, y, rect.W, rect.H);
	}

	private void Draw(ImGui gui)
	{
		RunHudView view = Visible ? RunHudView.ForFrame(ActiveRun) : null;
		AthCtx ctx = view == null ? null : ActiveRun.Ctx;
		bool driving = IsDriving || PreviewsCompact;
		List<HudElement> shown = [.. elements.Where(element => !element.Failed && element.Shows(view))];

		elements.ForEach(element => element.Follow(driving));
		elements.Except(shown).ToList().ForEach(element => element.Rest());
		KeepUnderEditor(shown);

		if (shown.Count == 0)
		{
			return;
		}

		_fade.Begin(gui);

		try
		{
			DrawAll(gui, shown, view, ctx);
		}
		finally
		{
			_fade.End(gui);
		}
	}

	/// <summary>Imui puts a window that appears on top, which would cover the HUD Editor.</summary>
	private void KeepUnderEditor(List<HudElement> shown)
	{
		bool appeared = shown.Except(_shown).Any();

		_shown = shown;

		if (!appeared || !Plugin.Instance.Services.AdjustUi.Visible)
		{
			return;
		}

		Plugin.Instance.Services.AdjustUi.Raise();
	}
}
