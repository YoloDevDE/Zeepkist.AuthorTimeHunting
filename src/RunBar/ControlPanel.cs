using AuthorTimeHunting.Commands;
using AuthorTimeHunting.Gamemodes;
using AuthorTimeHunting.Service;
using AuthorTimeHunting.States;
using AuthorTimeHunting.States.Ath.StateMachine;
using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.Util;
using Imui.Core;
using UnityEngine;
using ZeepSDK.Chat;

namespace AuthorTimeHunting.RunBar;

/// <summary>
///     The five things a player does to a running hunt: skip, report broken, pause, restart, stop.
///     Skip and Broken sit in the Hunt Bar, the run's three in the Hunt Controls under it, icon tiles on the menu.
/// </summary>
public static class ControlPanel
{
	private const int _buttons = 5;

	/// <summary>Barely wider than tall: the caption under the icon sets the width.</summary>
	private const float _tileAspect = 1.05f;

	/// <summary>
	///     The five buttons, laid into whatever strip they are handed. Shared with the main menu,
	///     which names the stop button differently because it also has a Quit.
	/// </summary>
	public static void Buttons(ImGui gui, ImRect strip, IHuntRun run, RunHudView view, string stopLabel)
	{
		bool counting = Counting(view);

		if (UiWidgets.IconTile(gui, Tile(gui, strip, 0), UiIcon.Skip, view.SkipLabel, Color.Style.Action.Skip, CanSkip(view)))
		{
			Skip(view);
		}

		if (UiWidgets.IconTile(gui, Tile(gui, strip, 1), UiIcon.Warning, "Broken", Color.Style.Action.Broken, counting))
		{
			AthRequests.SkipBroken();
		}

		// Resume Hunt on the rail is the one way back.
		if (UiWidgets.IconTile(
			    gui,
			    Tile(gui, strip, 2),
			    UiIcon.Pause,
			    view.Paused ? "Paused" : "Pause",
			    Color.Style.Action.Pause,
			    CanPause(view) && !view.Paused
		    ))
		{
			run.TogglePause();
		}

		ImRect restart = Tile(gui, strip, 3);
		ImRect stop = Tile(gui, strip, 4);

		stopLabel = view.InDuel ? view.StopLabel : stopLabel;

		if (UiHold.Button(
			    gui,
			    restart,
			    "Hold Restart to restart the hunt",
			    () => UiWidgets.IconTile(gui, restart, UiIcon.Restart, "Restart", Color.Style.Action.Restart, view.CanRestart)
		    ) && view.CanRestart)
		{
			AthRequests.Restart();
		}

		if (UiHold.Button(
			    gui,
			    stop,
			    $"Hold {stopLabel} to stop the hunt",
			    () => UiWidgets.IconTile(gui, stop, UiIcon.Stop, stopLabel, Color.Style.Action.Stop, view.Controls)
		    ) && view.Controls)
		{
			AthRequests.Stop();
		}
	}

	/// <summary>
	///     Pause while the clock counts, Resume while it is paused - for a player who may act on the hunt, under rules
	///     that allow a pause.
	/// </summary>
	public static bool CanPause(RunHudView view)
	{
		return view.Controls && view.PauseAllowed && (Counting(view) || view.Paused);
	}

	/// <summary>Whether Skip works: while a level is raced and the rules let the player skip it or vote for it.</summary>
	public static bool CanSkip(RunHudView view)
	{
		return (view.Votes || view.Controls) && !view.SkipClosed && OnLevel(view);
	}

	/// <summary>Five tiles of the given height, centered in the row.</summary>
	public static ImRect Centred(ImGui gui, ImRect row, float height)
	{
		float side = height * _tileAspect;
		float gap = gui.Style.Layout.InnerSpacing;
		float width = side * _buttons + gap * (_buttons - 1);

		return new ImRect(row.X + (row.W - width) * 0.5f, row.Y, width, height);
	}

	/// <summary>
	///     Racing with the clock still running. In overtime a break or a refunded level would hand back time the
	///     run no longer has, so Broken and Pause wait for this; Skip, which only ends the run there, does not.
	/// </summary>
	public static bool Counting(RunHudView view)
	{
		return Racing(view) && !view.Overtime;
	}

	/// <summary>
	///     Whether the lobby is racing one of the hunt's levels - the only time Broken and Pause work - and the player
	///     may act on the hunt.
	/// </summary>
	public static bool Racing(RunHudView view)
	{
		return view.Controls && OnLevel(view);
	}

	/// <summary>
	///     Skips the level the way the game does: by its command in the chat. For a guest it is one vote of many.
	///     A hunt with cards deals them first.
	/// </summary>
	public static void Skip(RunHudView view)
	{
		if (view.Votes)
		{
			Plugin.Instance.Services.CommunityRun.VoteSkip();
			return;
		}

		AthController solo = Plugin.Instance.Services.SoloRun;

		if (solo != null && solo.Ctx.Settings.DealsCards)
		{
			solo.SkipLevel();
			return;
		}

		Plugin.Instance.Services.Votes.Forget();
		ChatApi.SendMessage("/fs");
	}

	/// <summary>
	///     Why the skip costs what it does: the medal that made it free, the coin of a free skip, a red skull for the
	///     penalty, a brighter one when it ends the run.
	/// </summary>
	public static void SkipBadge(ImGui gui, ImRect rect, SkipKind kind, MedalArt medals, HuntMedal goal, HuntMedal skipMedal)
	{
		switch (kind)
		{
			case SkipKind.Author:
				UiWidgets.Medal(gui, rect, medals.Of(goal), MedalColours.Of(goal));
				break;

			case SkipKind.Gold:
				UiWidgets.Medal(gui, rect, medals.Of(skipMedal), MedalColours.Of(skipMedal));
				break;

			case SkipKind.FreeSkip:
				UiWidgets.Medal(gui, rect, medals.Supercoin, Color.Style.Skip.Free);
				break;

			case SkipKind.Penalty:
				UiIcons.Draw(gui, rect, UiIcon.Skull, Color.Style.Skip.Penalty);
				break;

			case SkipKind.EndsRun:
				UiIcons.Draw(gui, rect, UiIcon.Skull, Color.Style.Skip.EndsHunt);
				break;

			case SkipKind.Life:
				UiIcons.Draw(gui, rect, UiIcon.Heartbreak, Color.Style.Skip.Penalty);
				break;

			case SkipKind.Broken:
				UiIcons.Draw(gui, rect, UiIcon.Warning, Color.Style.Skip.Broken);
				break;
		}
	}

	/// <summary>The tile at <paramref name="index" /> of a strip laid out by <see cref="Centred" />.</summary>
	public static ImRect Tile(ImGui gui, ImRect strip, int index)
	{
		float side = strip.H * _tileAspect;
		float gap = gui.Style.Layout.InnerSpacing;

		return new ImRect(strip.X + index * (side + gap), strip.Y, side, strip.H);
	}

	private static bool OnLevel(RunHudView view)
	{
		return GameStateObserver.IsRacing && view.HasLevel && !view.Over;
	}
}
