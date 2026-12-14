using System;
using AuthorTimeHunting.Commands;
using AuthorTimeHunting.Service;
using AuthorTimeHunting.States.Ath.StateMachine;
using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.UI.Views;
using AuthorTimeHunting.Util;
using Imui.Controls;
using Imui.Core;
using UnityEngine;
using ZeepSDK.Chat;

namespace AuthorTimeHunting.UI.Screens;

/// <summary>
///     The five things a player does to a running hunt: skip, report broken, pause, restart, stop.
///     Plain buttons in the drawer under <see cref="RunOverlay" />, icon tiles on the main menu.
/// </summary>
public static class ControlPanel
{
	private const int _buttons = 5;

	private const string _stopLabel = "Stop";

	/// <summary>Barely wider than tall: the caption under the icon sets the width.</summary>
	private const float _tileAspect = 1.05f;

	/// <summary>The skip price over a row of the five as plain buttons, each a fifth of the width.</summary>
	public static void Draw(ImGui gui, AthController run, RunHudView view)
	{
		ImTextSettings caption = new(gui.Style.Layout.TextSize * 0.8f, 0.5f);
		float width = (gui.GetLayoutWidth() - gui.Style.Layout.Spacing * (_buttons - 1)) / _buttons;
		ImSize size = new(width, UiMetrics.ButtonHeight(gui));

		gui.Text(view.SkipType.AsSpan(), in caption, view.SkipColour);
		gui.BeginHorizontal();
		DrawSkips(gui, size);

		if (gui.Button((view.Paused ? "Resume" : "Pause").AsSpan(), size))
		{
			TogglePause(run, view);
		}

		if (gui.Button("Restart".AsSpan(), size))
		{
			AthRequests.Restart();
		}

		if (gui.Button(_stopLabel.AsSpan(), size))
		{
			AthRequests.Stop();
		}

		gui.EndHorizontal();
	}

	/// <summary>
	///     The five buttons, laid into whatever strip they are handed. Shared with the main menu,
	///     which names the stop button differently because it also has a Quit.
	/// </summary>
	public static void Buttons(ImGui gui, ImRect strip, AthController run, RunHudView view, string stopLabel)
	{
		bool racing = GameStateObserver.IsRacing;

		if (UiWidgets.IconTile(gui, Tile(gui, strip, 0), UiIcon.Skip, "Skip", Color.Style.Action.Skip, racing))
		{
			ChatApi.SendMessage("/fs");
		}

		if (UiWidgets.IconTile(gui, Tile(gui, strip, 1), UiIcon.Warning, "Broken", Color.Style.Action.Broken, racing))
		{
			AthRequests.SkipBroken();
		}

		if (UiWidgets.IconTile(gui, Tile(gui, strip, 2), view.Paused ? UiIcon.Play : UiIcon.Pause,
			    view.Paused ? "Resume" : "Pause",
			    view.Paused ? Color.Style.Action.Resume : Color.Style.Action.Pause, true))
		{
			TogglePause(run, view);
		}

		if (UiWidgets.IconTile(gui, Tile(gui, strip, 3), UiIcon.Restart, "Restart", Color.Style.Action.Restart, true))
		{
			AthRequests.Restart();
		}

		if (UiWidgets.IconTile(gui, Tile(gui, strip, 4), UiIcon.Stop, stopLabel, Color.Style.Action.Stop, true))
		{
			AthRequests.Stop();
		}
	}

	/// <summary>Five tiles of the given height, centered in the row.</summary>
	public static ImRect Centred(ImGui gui, ImRect row, float height)
	{
		float side = height * _tileAspect;
		float gap = gui.Style.Layout.InnerSpacing;
		float width = side * _buttons + gap * (_buttons - 1);

		return new ImRect(row.X + (row.W - width) * 0.5f, row.Y, width, height);
	}

	/// <summary>The two ways off a level, dead unless the lobby is racing.</summary>
	private static void DrawSkips(ImGui gui, ImSize size)
	{
		gui.BeginReadOnly(!GameStateObserver.IsRacing);

		if (gui.Button("Skip".AsSpan(), size))
		{
			ChatApi.SendMessage("/fs");
		}

		if (gui.Button("Broken".AsSpan(), size))
		{
			AthRequests.SkipBroken();
		}

		gui.EndReadOnly();
	}

	private static void TogglePause(AthController run, RunHudView view)
	{
		if (view.Paused)
		{
			run.ResumeRun();

			return;
		}

		run.PauseRun();
	}

	private static ImRect Tile(ImGui gui, ImRect strip, int index)
	{
		float side = strip.H * _tileAspect;
		float gap = gui.Style.Layout.InnerSpacing;

		return new ImRect(strip.X + index * (side + gap), strip.Y, side, strip.H);
	}
}
