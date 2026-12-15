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
///     Two labelled groups in the Run Controls under <see cref="RunOverlay" />, icon tiles on the main menu.
/// </summary>
public static class ControlPanel
{
	private const int _buttons = 5;

	/// <summary>Barely wider than tall: the caption under the icon sets the width.</summary>
	private const float _tileAspect = 1.05f;

	/// <summary>How tall the Run Controls' buttons are, as a multiple of a normal button.</summary>
	private const float _drawerButtons = 1.45f;

	/// <summary>How tall the group headings over them are, in rows.</summary>
	private const float _headingRows = 0.75f;

	/// <summary>How much of the width the skips take. The run gets the rest.</summary>
	private const float _skipShare = 0.44f;

	/// <summary>Skip is pressed far more than Broken, so it gets most of its group.</summary>
	private static readonly float[] _skipWeights = [0.64f, 0.36f];

	/// <summary>Pause first and widest. Stop ends the hour, so it is the smallest to hit.</summary>
	private static readonly float[] _runWeights = [0.42f, 0.31f, 0.27f];

	/// <summary>How tall <see cref="Drawer" /> is.</summary>
	public static float DrawerHeight(ImGui gui)
	{
		return gui.GetRowHeight() * _headingRows + gui.Style.Layout.InnerSpacing
		                                         + UiMetrics.ButtonHeight(gui) * _drawerButtons;
	}

	/// <summary>
	///     The Run Controls: the skips on the left, the run itself on the right, each under its heading. The
	///     buttons are sized by how often they are pressed.
	/// </summary>
	public static void Drawer(ImGui gui, ImRect rect, AthController run, RunHudView view)
	{
		float groupGap = gui.Style.Layout.Spacing * 4f;
		float skipWidth = (rect.W - groupGap) * _skipShare;
		float runWidth = rect.W - groupGap - skipWidth;
		ImRect heads = rect.TakeTop(gui.GetRowHeight() * _headingRows, gui.Style.Layout.InnerSpacing,
			out ImRect buttons);

		UiWidgets.Heading(gui, new ImRect(heads.X, heads.Y, skipWidth, heads.H), "SKIP");
		UiWidgets.Heading(gui, new ImRect(heads.X + skipWidth + groupGap, heads.Y, runWidth, heads.H), "RUN");

		DrawSkipGroup(gui, new ImRect(buttons.X, buttons.Y, skipWidth, buttons.H));
		DrawRunGroup(gui, new ImRect(buttons.X + skipWidth + groupGap, buttons.Y, runWidth, buttons.H), run, view);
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
	private static void DrawSkipGroup(ImGui gui, ImRect group)
	{
		bool racing = GameStateObserver.IsRacing;

		if (UiWidgets.ActionButton(gui, Part(gui, group, _skipWeights, 0), UiIcon.Skip, "Skip",
			    Color.Style.Action.Skip, racing))
		{
			ChatApi.SendMessage("/fs");
		}

		if (UiWidgets.ActionButton(gui, Part(gui, group, _skipWeights, 1), UiIcon.Warning, "Broken",
			    Color.Style.Action.Broken, racing))
		{
			AthRequests.SkipBroken();
		}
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
}
