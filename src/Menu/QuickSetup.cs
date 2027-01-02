using System;
using System.Linq;
using AuthorTimeHunting.Gamemodes;
using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.Util;
using Imui.Controls;
using Imui.Core;
using UnityEngine;

namespace AuthorTimeHunting.Menu;

/// <summary>
///     The panel under the gamemodes: the shown one's most important rules to change for the next hunt, without saving
///     anything, and the buttons to change all of them and to play. A rule the gamemode has no use for is left out.
/// </summary>
public static class QuickSetup
{
	private const float _headingRows = 0.9f;

	/// <summary>How tall the buttons are, against a normal one.</summary>
	private const float _buttonSize = 1.25f;

	private static readonly SharedRuleRows _rows = new(new QuickRowStyle());

	/// <summary>
	///     Draws the panel into <paramref name="area" /> and changes the rules of <paramref name="mode" />. While no hunt can
	///     start, Play is gray. With <paramref name="focusPlay" /> the controller's focus goes there.
	/// </summary>
	public static QuickAction Draw(ImGui gui, ImRect area, ModeDetail mode, bool canStart, bool focusPlay)
	{
		float pad = UiMetrics.Gap(gui);
		ImRect inner = area.WithPadding(pad);
		float buttons = ButtonHeight(gui);

		gui.Canvas.Rect(area, Color.Style.Surface.Panel, pad * 0.5f);
		gui.Layout.Push(ImAxis.Vertical, new ImRect(inner.X, inner.Y + buttons + pad, inner.W, inner.H - buttons - pad));

		try
		{
			UiWidgets.Heading(gui, UiMetrics.Row(gui, _headingRows), "QUICK EDIT");
			DrawRows(gui, mode.Settings, mode.Standard);
		}
		finally
		{
			gui.Layout.Pop();
		}

		return DrawButtons(gui, new ImRect(inner.X, inner.Y, inner.W, buttons), canStart, focusPlay);
	}

	public static float Height(ImGui gui, RunSettings rules)
	{
		float row = UiMetrics.ButtonHeight(gui) + gui.Style.Layout.Spacing;
		float heading = gui.GetRowHeight() * _headingRows + gui.Style.Layout.Spacing;

		return heading + row * Rows(rules) + ButtonHeight(gui) + UiMetrics.Gap(gui) * 3f;
	}

	/// <summary>
	///     Hunts another medal, the way the medal hunts do: the time gain follows, and as not every level has a WR, Apex or
	///     Expert, only levels that have one come up.
	/// </summary>
	public static void SetTarget(RunSettings rules, HuntMedal goal)
	{
		bool hadRecord = RunSettings.IsRecordMedal(rules.Goal);
		bool hasRecord = RunSettings.IsRecordMedal(goal);

		rules.SetGoal(goal);

		if (hasRecord && rules.Pool == LevelPool.Any)
		{
			rules.Pool = LevelPool.Beaten;
			return;
		}

		if (!hadRecord || hasRecord || rules.Pool != LevelPool.Beaten)
		{
			return;
		}

		rules.Pool = LevelPool.Any;
	}

	private static float ButtonHeight(ImGui gui)
	{
		return UiMetrics.ButtonHeight(gui) * _buttonSize;
	}

	/// <summary>
	///     Advanced Edits, and Play, which is held like everything that starts a hunt. Play is where right on a gamemode leads with
	///     the controller.
	/// </summary>
	private static QuickAction DrawButtons(ImGui gui, ImRect row, bool canStart, bool focusPlay)
	{
		bool edits = UiWidgets.IconButton(
			gui,
			UiWidgets.Column(gui, row, 0, 2),
			UiIcon.Sliders,
			"Advanced Edits",
			Color.Style.Action.Skip
		);
		ImRect play = UiWidgets.Column(gui, row, 1, 2);
		bool plays = UiHold.Button(
			gui,
			play,
			"Hold Play to start the hunt",
			UiHold.StartSeconds,
			() => UiWidgets.IconButton(gui, play, UiIcon.Play, "Play", Color.Style.Action.Resume, canStart)
		) && canStart;

		if (focusPlay)
		{
			UiFocus.FocusLast();
		}

		if (edits)
		{
			return QuickAction.EditAll;
		}

		return plays ? QuickAction.Play : QuickAction.None;
	}

	private static void DrawIf(bool shown, Action row)
	{
		if (!shown)
		{
			return;
		}

		row();
	}

	private static void DrawRows(ImGui gui, RunSettings rules, RunSettings standard)
	{
		DrawIf(ShowsTarget(rules), () => _rows.DrawTarget(gui, rules, standard, SetTarget));
		DrawIf(rules.Timed, () => _rows.DrawTimeLimit(gui, rules, standard));
		DrawIf(rules.Timed, () => _rows.DrawOvertime(gui, rules, standard));
		DrawIf(ShowsPenalty(rules), () => _rows.DrawPenalty(gui, rules, standard));
		DrawIf(rules.SkipsCost, () => _rows.DrawFreeSkips(gui, rules, standard));
		DrawIf(SharedRuleRows.HasConsolation(rules), () => _rows.DrawConsolation(gui, rules, standard));
		DrawIf(rules.RandomPlaylist, () => _rows.DrawPool(gui, rules, standard));

		// The lobby is what the player picked last, not the gamemode's, so there is nothing to put back.
		DrawIf(rules.Multiplayer, () => _rows.DrawAccess(gui, rules, rules));
	}

	private static int Rows(RunSettings rules)
	{
		return new[]
		{
			ShowsTarget(rules), rules.Timed, rules.Timed, ShowsPenalty(rules), rules.SkipsCost,
			SharedRuleRows.HasConsolation(rules), rules.RandomPlaylist, rules.Multiplayer,
		}.Count(shown => shown);
	}

	/// <summary>In a duel a skip never costs time.</summary>
	private static bool ShowsPenalty(RunSettings rules)
	{
		return rules.Timed && !rules.Duel;
	}

	private static bool ShowsTarget(RunSettings rules)
	{
		return !rules.HuntsRandomTargets;
	}
}
