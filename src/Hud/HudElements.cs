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
///     after the others in the same place (<see cref="HudStack" />). The Hunt Bar is the first, as others hang on it.
/// </summary>
public class HudElements(List<HudElement> elements) : IZeepGUIDrawer
{
	/// <summary>How long an attempt has to have been driven before the elements make room, in seconds.</summary>
	private const float _drivingDelaySeconds = 1.5f;

	/// <summary>How long the HUD Editor shows what a While Driving setting does, in seconds.</summary>
	private const float _previewSeconds = 3f;

	private const int _sampleVotes = 1;

	private const int _sampleVotesNeeded = 3;

	/// <summary>Brings in every element without a fade of its own, after the Hunt Bar.</summary>
	private readonly UiFadeIn _fade = new(1.5f);

	/// <summary>Whether something went wrong that belongs to no element. Nothing shows until the next hunt starts.</summary>
	private bool _failed;

	/// <summary>Until when the elements are as they are while driving, to show it.</summary>
	private float _previewUntil;

	/// <summary>A hunt put on the HUD shows, also after one that was paused.</summary>
	public IHuntRun ActiveRun
	{
		get;
		set
		{
			field = value;
			Visible = Visible || value != null;
		}
	}

	/// <summary>Whether the hunt is on the HUD, which a pause takes off. What needs no hunt of your own stays.</summary>
	public bool Visible { get; set; } = true;

	/// <summary>The look the Simulate window asks for. Standing leaves it to the race.</summary>
	public HudLook Simulated { get; private set; }

	/// <summary>Whether everything on the HUD looks as it does while driving, to show it.</summary>
	public bool PreviewsDriving => Time.unscaledTime < _previewUntil;

	/// <summary>
	///     Whether the game's pause menu is open. It lies over the HUD, but ATH can only draw over all of the game, so the HUD goes
	///     away for it.
	/// </summary>
	private static bool IsCovered => GameStateObserver.IsGamePaused && !Plugin.Instance.Services.AdjustUi.Visible;

	private static bool IsDriving =>
		GameStateObserver.IsDrivingAttempt && GameStateObserver.RunTime >= _drivingDelaySeconds && !GameStateObserver.HasFinished;

	/// <summary>A hunt starts, so the elements fade in once. After that they come and go at once.</summary>
	public void FadeIn()
	{
		_fade.Restart();
		_failed = false;
		elements.ForEach(element => element.Start());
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
	public void PreviewDriving()
	{
		_previewUntil = Time.unscaledTime + _previewSeconds;
	}

	/// <summary>Keeps the HUD in that look until the next one. With everything out the votes to skip are made up.</summary>
	public void Simulate(HudLook look)
	{
		Simulated = look;
		VoteMessage.Clear();

		if (look != HudLook.AllOut)
		{
			return;
		}

		VoteMessage.Count(_sampleVotes, _sampleVotesNeeded);
	}

	/// <summary>How much room the others leave it: none where it hangs on another element, unless it wants it.</summary>
	private static Vector2 Room(HudElement element, ImRect? dock, Vector2 size)
	{
		return dock == null || element.KeepsRoom ? size : Vector2.zero;
	}

	private void Draw(ImGui gui)
	{
		RunHudView view = Visible ? RunHudView.ForFrame(ActiveRun) : null;
		AthCtx ctx = view == null ? null : ActiveRun.Ctx;
		HudLook look = Look();
		List<HudElement> shown = IsCovered ? [] : [.. elements.Where(element => !element.Failed && element.Shows(view))];

		elements.ForEach(element => element.Follow(view, look));
		elements.Except(shown).ToList().ForEach(element => element.Rest());

		if (shown.Count == 0)
		{
			return;
		}

		DrawAll(gui, shown, view, ctx);
	}

	/// <summary>Every element is measured before the first is placed, since those in the same place make room for each other.</summary>
	private void DrawAll(ImGui gui, List<HudElement> shown, RunHudView view, AthCtx ctx)
	{
		List<Vector2> sizes = [.. shown.Select(element => element.Measure(gui, view, ctx))];
		List<ImRect?> docks = [.. shown.Select((element, index) => element.Dock(gui, sizes[index]))];
		List<(HudWindow Window, Vector2 Size)> stack =
		[
			.. shown.Select((element, index) => (element.Window, Room(element, docks[index], sizes[index]))),
		];

		// The Hunt Bar last: its buttons can end the hunt the others still draw.
		for (int index = shown.Count - 1; index >= 0; index--)
		{
			ImRect rect = docks[index] ?? HudStack.OnScreen(gui, HudStack.Place(gui, stack, index, HudElement.Spacing(gui)));
			UiFadeIn fade = shown[index].OwnFade ?? _fade;

			fade.Begin(gui);

			try
			{
				shown[index].Draw(gui, rect, view, ctx);
			}
			finally
			{
				fade.End(gui);
			}
		}
	}

	private HudLook Look()
	{
		if (Simulated != HudLook.Standing)
		{
			return Simulated;
		}

		return IsDriving || PreviewsDriving ? HudLook.Driving : HudLook.Standing;
	}
}
