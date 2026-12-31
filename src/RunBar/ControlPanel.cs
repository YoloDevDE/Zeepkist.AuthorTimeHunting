using AuthorTimeHunting.Commands;
using AuthorTimeHunting.Community;
using AuthorTimeHunting.Gamemodes;
using AuthorTimeHunting.GameUi;
using AuthorTimeHunting.Service;
using AuthorTimeHunting.States;
using AuthorTimeHunting.States.Ath.StateMachine;
using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.Util;
using Imui.Controls;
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

	/// <summary>How tall the Hunt Controls' buttons are, as a multiple of a normal button.</summary>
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

	/// <summary>The Hunt Controls: pause, restart and stop, sized by how often they are pressed.</summary>
	public static void Drawer(ImGui gui, ImRect rect, IHuntRun run, RunHudView view)
	{
		DrawRunGroup(gui, rect, run, view);
	}

	/// <summary>
	///     The two ways off a level, stacked: Skip on top with what it would cost, Broken under it. Dead unless the
	///     lobby is racing one of the hunt's levels.
	/// </summary>
	public static void Skips(ImGui gui, ImRect rect, RunHudView view, MedalArt medals)
	{
		bool counting = Counting(view);
		ImRect skip = rect.TakeTop(rect.H * _skipShare, gui.Style.Layout.InnerSpacing, out ImRect broken);

		if (UiWidgets.ValueButton(gui, skip, UiIcon.Skip, view.SkipLabel, view.NextSkip, view.SkipCostColour,
			    badge => SkipBadge(gui, badge, view.NextSkipKind, medals, view.Goal, view.SkipMedal), CanSkip(view)))
		{
			Skip(view);
		}

		if (UiWidgets.ActionButton(gui, broken, UiIcon.Warning, "Broken", Color.Style.Action.Broken, counting))
		{
			AthRequests.SkipBroken();
		}

		UiSpotlight.Draw(gui, skip, HudSpot.Skip);
		UiSpotlight.Draw(gui, broken, HudSpot.Broken);
	}

	/// <summary>
	///     The five buttons, laid into whatever strip they are handed. Shared with the main menu,
	///     which names the stop button differently because it also has a Quit.
	/// </summary>
	public static void Buttons(ImGui gui, ImRect strip, IHuntRun run, RunHudView view, string stopLabel)
	{
		bool counting = Counting(view);

		if (UiWidgets.IconTile(gui, Tile(gui, strip, 0), UiIcon.Skip, view.SkipLabel, Color.Style.Action.Skip,
			    CanSkip(view)))
		{
			Skip(view);
		}

		if (UiWidgets.IconTile(gui, Tile(gui, strip, 1), UiIcon.Warning, "Broken", Color.Style.Action.Broken,
			    counting))
		{
			AthRequests.SkipBroken();
		}

		if (UiWidgets.IconTile(gui, Tile(gui, strip, 2), view.Paused ? UiIcon.Play : UiIcon.Pause,
			    view.Paused ? "Resume" : "Pause",
			    view.Paused ? Color.Style.Action.Resume : Color.Style.Action.Pause, CanPause(view)))
		{
			TogglePauseFromMenu(run, view);
		}

		ImRect restart = Tile(gui, strip, 3);
		ImRect stop = Tile(gui, strip, 4);

		stopLabel = view.InDuel ? view.StopLabel : stopLabel;

		if (UiHold.Button(gui, restart, "Hold Restart to restart the hunt",
			    () => UiWidgets.IconTile(gui, restart, UiIcon.Restart, "Restart", Color.Style.Action.Restart, view.CanRestart))
		    && view.CanRestart)
		{
			AthRequests.Restart();
		}

		if (UiHold.Button(gui, stop, $"Hold {stopLabel} to stop the hunt",
			    () => UiWidgets.IconTile(gui, stop, UiIcon.Stop, stopLabel, Color.Style.Action.Stop, view.Controls))
		    && view.Controls)
		{
			AthRequests.Stop();
		}
	}

	/// <summary>
	///     During a break, Resume wide over the five tiles, so it is the first thing on the page and takes the
	///     focus. Nothing otherwise.
	/// </summary>
	public static void ResumeRow(ImGui gui, IHuntRun run, RunHudView view)
	{
		if (!view.Paused)
		{
			return;
		}

		if (!UiWidgets.IconButton(gui, UiMetrics.ButtonRow(gui), UiIcon.Play, "Resume", Color.Style.Action.Resume,
			    CanPause(view)))
		{
			return;
		}

		TogglePauseFromMenu(run, view);
	}

	/// <summary>Five tiles of the given height, centered in the row.</summary>
	public static ImRect Centred(ImGui gui, ImRect row, float height)
	{
		float side = height * _tileAspect;
		float gap = gui.Style.Layout.InnerSpacing;
		float width = side * _buttons + gap * (_buttons - 1);

		return new ImRect(row.X + (row.W - width) * 0.5f, row.Y, width, height);
	}

	/// <summary>The tile at <paramref name="index" /> of a strip laid out by <see cref="Centred" />.</summary>
	public static ImRect Tile(ImGui gui, ImRect strip, int index)
	{
		float side = strip.H * _tileAspect;
		float gap = gui.Style.Layout.InnerSpacing;

		return new ImRect(strip.X + index * (side + gap), strip.Y, side, strip.H);
	}

	/// <summary>
	///     Whether the lobby is racing one of the hunt's levels - the only time Broken and Pause work - and the player
	///     may act on the hunt.
	/// </summary>
	public static bool Racing(RunHudView view)
	{
		return view.Controls && OnLevel(view);
	}

	/// <summary>Whether Skip works: while a level is raced and the rules let the player skip it or vote for it.</summary>
	public static bool CanSkip(RunHudView view)
	{
		return (view.Votes || view.Controls) && !view.SkipClosed && OnLevel(view);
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

	/// <summary>Pauses, or resumes and closes the ATH Menu, so the player is back in the race.</summary>
	private static void TogglePauseFromMenu(IHuntRun run, RunHudView view)
	{
		if (view.Paused)
		{
			Plugin.Instance.Services.Menu.Visible = false;
		}

		run.TogglePause();
	}

	/// <summary>
	///     Pause while the clock counts, Resume while it is paused - for a player who may act on the hunt, under rules
	///     that allow a pause.
	/// </summary>
	public static bool CanPause(RunHudView view)
	{
		return view.Controls && view.PauseAllowed && (Counting(view) || view.Paused);
	}

	/// <summary>
	///     Why the skip costs what it does: the medal that made it free, the coin of a free skip, a red skull for the
	///     penalty, a brighter one when it ends the run.
	/// </summary>
	public static void SkipBadge(ImGui gui, ImRect rect, SkipKind kind, MedalArt medals, HuntMedal goal,
		HuntMedal skipMedal)
	{
		switch (kind)
		{
			case SkipKind.Author:
				UiWidgets.Medal(gui, rect, medals.Of(goal), Color.Zeepkist.Medal.AuthorText);
				break;

			case SkipKind.Gold:
				UiWidgets.Medal(gui, rect, medals.Of(skipMedal), Color.Zeepkist.Medal.Gold);
				break;

			case SkipKind.FreeSkip:
				UiWidgets.Medal(gui, rect, medals.Supercoin, Color.Style.Status.FreeSkip);
				break;

			case SkipKind.Penalty:
				UiIcons.Draw(gui, rect, UiIcon.Skull, Color.Style.Status.Penalty);
				break;

			case SkipKind.EndsRun:
				UiIcons.Draw(gui, rect, UiIcon.Skull, Color.Style.Status.Alert);
				break;

			case SkipKind.Life:
				UiIcons.Draw(gui, rect, UiIcon.Heartbreak, Color.Style.Status.Bad);
				break;

			case SkipKind.Broken:
				UiIcons.Draw(gui, rect, UiIcon.Warning, Color.Style.Status.Negative);
				break;
		}
	}

	/// <summary>
	///     Pause only while a level is being raced - a break needs a level to hold the game in photo mode on. Once
	///     the run is over there is nothing left to pause, and the first button opens the recap instead.
	/// </summary>
	private static void DrawRunGroup(ImGui gui, ImRect group, IHuntRun run, RunHudView view)
	{
		DrawFirstButton(gui, Part(gui, group, _runWeights, 0), run, view);

		ImRect restart = Part(gui, group, _runWeights, 1);
		ImRect stop = Part(gui, group, _runWeights, 2);
		string stopLabel = view.StopLabel;

		if (UiHold.Button(gui, restart, "Hold Restart to restart the hunt",
			    () => UiWidgets.ActionButton(gui, restart, UiIcon.Restart, "Restart", Color.Style.Action.Restart,
				    view.CanRestart))
		    && view.CanRestart)
		{
			AthRequests.Restart();
		}

		if (UiHold.Button(gui, stop, $"Hold {stopLabel} to stop the hunt",
			    () => UiWidgets.ActionButton(gui, stop, UiIcon.Stop, stopLabel, Color.Style.Action.Stop, view.Controls))
		    && view.Controls)
		{
			AthRequests.Stop();
		}
	}

	private static bool OnLevel(RunHudView view)
	{
		return GameStateObserver.IsRacing && view.HasLevel && !view.Over;
	}

	private static void DrawFirstButton(ImGui gui, ImRect rect, IHuntRun run, RunHudView view)
	{
		if (view.Over)
		{
			DrawRecapButton(gui, rect, run);
			return;
		}

		if (UiWidgets.ActionButton(gui, rect, view.Paused ? UiIcon.Play : UiIcon.Pause,
			    view.Paused ? "Resume" : "Pause", view.Paused ? Color.Style.Action.Resume : Color.Style.Action.Pause,
			    CanPause(view)))
		{
			run.TogglePause();
		}
	}

	private static void DrawRecapButton(ImGui gui, ImRect rect, IHuntRun run)
	{
		if (!UiWidgets.ActionButton(gui, rect, UiIcon.Info, "Recap", Color.Style.Action.Resume, true))
		{
			return;
		}

		run.ShowReport();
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
}
