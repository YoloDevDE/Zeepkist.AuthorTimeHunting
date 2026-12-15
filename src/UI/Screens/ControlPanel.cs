using AuthorTimeHunting.Commands;
using AuthorTimeHunting.Service;
using AuthorTimeHunting.States.Ath.StateMachine;
using AuthorTimeHunting.UI.Hud;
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
///     Skip and Broken sit in the Run Bar, the run's three in the Run Controls under it, icon tiles on the menu.
/// </summary>
public static class ControlPanel
{
	private const int _buttons = 5;

	/// <summary>Barely wider than tall: the caption under the icon sets the width.</summary>
	private const float _tileAspect = 1.05f;

	/// <summary>How tall the Run Controls' buttons are, as a multiple of a normal button.</summary>
	private const float _drawerButtons = 1.2f;

	/// <summary>Skip is pressed far more than Broken, so it gets most of the column.</summary>
	private const float _skipShare = 0.56f;

	/// <summary>Pause first and widest. Stop ends the hour, so it is the smallest to hit.</summary>
	private static readonly float[] _runWeights = [0.42f, 0.31f, 0.27f];

	/// <summary>How tall <see cref="Drawer" /> is.</summary>
	public static float DrawerHeight(ImGui gui)
	{
		return UiMetrics.ButtonHeight(gui) * _drawerButtons;
	}

	/// <summary>The Run Controls: pause, restart and stop, sized by how often they are pressed.</summary>
	public static void Drawer(ImGui gui, ImRect rect, AthController run, RunHudView view)
	{
		DrawRunGroup(gui, rect, run, view);
	}

	/// <summary>
	///     The two ways off a level, stacked: Skip on top with what it would cost, Broken under it. Dead unless the
	///     lobby is racing one of the hunt's levels.
	/// </summary>
	public static void Skips(ImGui gui, ImRect rect, RunHudView view, MedalArt medals)
	{
		bool racing = GameStateObserver.IsRacing && view.HasLevel;
		ImRect skip = rect.TakeTop(rect.H * _skipShare, gui.Style.Layout.InnerSpacing, out ImRect broken);

		if (UiWidgets.ValueButton(gui, skip, UiIcon.Skip, "Skip", view.NextSkip, view.SkipCostColour,
			    badge => SkipBadge(gui, badge, view.NextSkipKind, medals), racing))
		{
			ChatApi.SendMessage("/fs");
		}

		if (UiWidgets.ActionButton(gui, broken, UiIcon.Warning, "Broken", Color.Style.Action.Broken, racing))
		{
			AthRequests.SkipBroken();
		}
	}

	/// <summary>
	///     The five buttons, laid into whatever strip they are handed. Shared with the main menu,
	///     which names the stop button differently because it also has a Quit.
	/// </summary>
	public static void Buttons(ImGui gui, ImRect strip, AthController run, RunHudView view, string stopLabel)
	{
		bool racing = GameStateObserver.IsRacing && view.HasLevel;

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
			    view.Paused ? Color.Style.Action.Resume : Color.Style.Action.Pause, view.HasLevel))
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

	private static void DrawRunGroup(ImGui gui, ImRect group, AthController run, RunHudView view)
	{
		if (UiWidgets.ActionButton(gui, Part(gui, group, _runWeights, 0), view.Paused ? UiIcon.Play : UiIcon.Pause,
			    view.Paused ? "Resume" : "Pause", view.Paused ? Color.Style.Action.Resume : Color.Style.Action.Pause,
			    true))
		{
			TogglePause(run, view);
		}

		if (UiWidgets.ActionButton(gui, Part(gui, group, _runWeights, 1), UiIcon.Restart, "Restart",
			    Color.Style.Action.Restart, true))
		{
			AthRequests.Restart();
		}

		if (UiWidgets.ActionButton(gui, Part(gui, group, _runWeights, 2), UiIcon.Stop, "Stop",
			    Color.Style.Action.Stop, true))
		{
			AthRequests.Stop();
		}
	}

	/// <summary>One button's share of its group, with a gap on every side that has a neighbor.</summary>
	private static ImRect Part(ImGui gui, ImRect group, float[] weights, int index)
	{
		float gap = gui.Style.Layout.InnerSpacing;
		float width = group.W - gap * (weights.Length - 1);
		float x = group.X + gap * index;

		for (int i = 0; i < index; i++)
		{
			x += width * weights[i];
		}

		return new ImRect(x, group.Y, width * weights[index], group.H);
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

	/// <summary>
	///     Why the skip costs what it does: the medal that made it free, the coin of a free skip, a red skull for the
	///     penalty, a white one when it ends the run.
	/// </summary>
	private static void SkipBadge(ImGui gui, ImRect rect, SkipKind kind, MedalArt medals)
	{
		switch (kind)
		{
			case SkipKind.Author:
				UiWidgets.Medal(gui, rect, medals.Author, Color.Zeepkist.Medal.AuthorText);
				break;

			case SkipKind.Gold:
				UiWidgets.Medal(gui, rect, medals.Gold, Color.Zeepkist.Medal.Gold);
				break;

			case SkipKind.FreeSkip:
				UiWidgets.Medal(gui, rect, medals.Supercoin, Color.Style.Status.FreeSkip);
				break;

			case SkipKind.Penalty:
				UiIcons.Draw(gui, rect, UiIcon.Skull, Color.Style.Status.Penalty);
				break;

			case SkipKind.EndsRun:
				UiIcons.Draw(gui, rect, UiIcon.Skull, Color.Style.Surface.White);
				break;
		}
	}
}
