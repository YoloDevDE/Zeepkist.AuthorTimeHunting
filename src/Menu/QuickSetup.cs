using System;
using System.Collections.Generic;
using System.Linq;
using AuthorTimeHunting.Gamemodes;
using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.Util;
using Imui.Controls;
using Imui.Core;
using UnityEngine;

namespace AuthorTimeHunting.Menu;

/// <summary>
///     The panel under a gamemode's card: its most important rules to change for the next hunt, without saving anything,
///     and the buttons to change all of them and to play. A rule the gamemode has no use for is left out.
/// </summary>
public static class QuickSetup
{
	private const float _headingRows = 0.9f;

	/// <summary>How tall the buttons are, against a normal one.</summary>
	private const float _buttonSize = 1.25f;

	private static readonly LobbyKind[] _lobbies = [LobbyKind.Public, LobbyKind.Private];

	private static readonly LevelPool[] _pools =
		[LevelPool.Any, LevelPool.NoRecords, LevelPool.Unbeaten, LevelPool.Beaten];

	public static float Height(ImGui gui, RunSettings rules)
	{
		float row = UiMetrics.ButtonHeight(gui) + gui.Style.Layout.Spacing;
		float heading = gui.GetRowHeight() * _headingRows + gui.Style.Layout.Spacing;

		return heading + row * Rows(rules) + ButtonHeight(gui) + UiMetrics.Gap(gui) * 3f;
	}

	/// <summary>
	///     Draws the panel into <paramref name="area" /> and changes the rules of <paramref name="mode" />. While no hunt can
	///     start, Play is gray.
	/// </summary>
	public static QuickAction Draw(ImGui gui, ImRect area, ModeDetail mode, bool canStart)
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

		return DrawButtons(gui, new ImRect(inner.X, inner.Y, inner.W, buttons), area, canStart);
	}

	/// <summary>
	///     Hunts another medal, the way the medal hunts do: the time gain follows, and as not every level has a WR, Apex or
	///     Expert, only levels that have one come up.
	/// </summary>
	public static void SetTarget(RunSettings rules, HuntMedal goal)
	{
		bool hadRecord = RunSettings.IsRecordMedal(rules.Goal);
		bool hasRecord = RunSettings.IsRecordMedal(goal);

		rules.BonusMedal = rules.BonusMedal == rules.Goal ? goal : rules.BonusMedal;
		rules.Goal = goal;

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

	/// <summary>Changes how long the hunt runs. A clock that never holds more than its start keeps to that.</summary>
	public static void SetTimeLimit(RunSettings rules, int durationMs)
	{
		if (rules.ClockCapMs > 0)
		{
			rules.ClockCapMs = rules.ClockCapMs == rules.DurationMs ? durationMs : Math.Max(rules.ClockCapMs, durationMs);
		}

		rules.DurationMs = durationMs;
	}

	private static int Rows(RunSettings rules)
	{
		return new[]
		{
			ShowsTarget(rules), rules.Timed, rules.Timed, ShowsPenalty(rules), rules.SkipsCost, ShowsConsolation(rules),
			rules.RandomPlaylist, rules.Multiplayer
		}.Count(shown => shown);
	}

	private static bool ShowsTarget(RunSettings rules)
	{
		return !rules.HuntsRandomTargets;
	}

	/// <summary>In a duel a skip never costs time.</summary>
	private static bool ShowsPenalty(RunSettings rules)
	{
		return rules.Timed && !rules.Duel;
	}

	/// <summary>Only while a skip costs something, and with a medal under the target.</summary>
	private static bool ShowsConsolation(RunSettings rules)
	{
		return rules.SkipsCost && Steps(rules) > 1;
	}

	/// <summary>How many choices the Consolation Skip has: none, and every medal under the target.</summary>
	private static int Steps(RunSettings rules)
	{
		return RunSettings.Ladder.Length - RunSettings.LadderIndex(rules.Goal);
	}

	private static void DrawRows(ImGui gui, RunSettings rules, RunSettings standard)
	{
		if (ShowsTarget(rules))
		{
			DrawTarget(gui, rules, standard);
		}

		if (rules.Timed)
		{
			DrawTimeLimit(gui, rules, standard);
			rules.Overtime = Row(gui, rules.Overtime, standard.Overtime,
				() => UiFields.Switch(gui, "Overtime", rules.Overtime, ""));
		}

		if (ShowsPenalty(rules))
		{
			rules.PenaltyTimeMs = Row(gui, rules.PenaltyTimeMs, standard.PenaltyTimeMs, () => UiFields.Steps(gui, "Skip Penalty",
				rules.PenaltyTimeMs / 1000, RuleCode.PenaltySeconds, RuleNumbers.Penalty.Most,
				seconds => seconds == 0 ? "None" : PlayPage.SecondsName(seconds), "") * 1000);
		}

		if (rules.SkipsCost)
		{
			rules.FreeSkips = Row(gui, rules.FreeSkips, standard.FreeSkips, () => UiFields.Steps(gui, "Free Skips",
				rules.FreeSkips, RuleCode.FreeSkipCounts, RuleNumbers.FreeSkips.Most, count => count.ToString(), ""));
		}

		if (ShowsConsolation(rules))
		{
			DrawConsolation(gui, rules, standard);
		}

		if (rules.RandomPlaylist)
		{
			rules.Pool = Row(gui, rules.Pool, standard.Pool,
				() => UiFields.Choice(gui, "Level Pool", rules.Pool, _pools, PlayPage.PoolName, ""));
		}

		if (!rules.Multiplayer)
		{
			return;
		}

		rules.Lobby = Row(gui, rules.Lobby, rules.Lobby,
			() => UiFields.Choice(gui, "Lobby", rules.Lobby, _lobbies, kind => kind.ToString(), ""));
	}

	private static void DrawTarget(ImGui gui, RunSettings rules, RunSettings standard)
	{
		HuntMedal picked = Row(gui, rules.Goal, standard.Goal, () => UiFields.Choice(gui, "Target", rules.Goal,
			RunSettings.Ladder, PlayPage.MedalChoiceName, PlayPage.MedalPicture, ""));

		if (picked == rules.Goal)
		{
			return;
		}

		SetTarget(rules, picked);
	}

	/// <summary>The medal under the target that skips for free. A step past the last medal stays set, for a faster target.</summary>
	private static void DrawConsolation(ImGui gui, RunSettings rules, RunSettings standard)
	{
		int goal = RunSettings.LadderIndex(rules.Goal);
		int shown = RunSettings.LadderIndex(rules.SkipMedal) - goal;
		int picked = Row(gui, shown, Math.Min(standard.SkipStep, Steps(rules) - 1), () => UiFields.Choice(gui,
			"Consolation Skip", shown, Enumerable.Range(0, Steps(rules)).ToList(),
			step => step == 0 ? "None" : PlayPage.MedalChoiceName(RunSettings.Ladder[goal + step]),
			step => step == 0 ? null : PlayPage.MedalPicture(RunSettings.Ladder[goal + step]), ""));

		if (picked == shown)
		{
			return;
		}

		rules.SkipStep = picked;
	}

	private static void DrawTimeLimit(ImGui gui, RunSettings rules, RunSettings standard)
	{
		int picked = Row(gui, rules.DurationMs, standard.DurationMs, () => UiFields.Steps(gui, "Time Limit",
			rules.DurationMs / 60000, RuleCode.ClockMinutes, RuleNumbers.TimeLimit.Most, PlayPage.MinutesName, "") * 60000);

		if (picked == rules.DurationMs)
		{
			return;
		}

		SetTimeLimit(rules, picked);
	}

	/// <summary>A row with a button at its right that puts the gamemode's own value back, while it differs.</summary>
	private static T Row<T>(ImGui gui, T value, T standard, Func<T> draw)
	{
		T drawn = value;
		bool reset = UiFields.Resettable(gui, !EqualityComparer<T>.Default.Equals(value, standard), () => drawn = draw());

		return reset ? standard : drawn;
	}

	/// <summary>Advanced Edits and Play. Play is where the controller comes into the panel.</summary>
	private static QuickAction DrawButtons(ImGui gui, ImRect row, ImRect area, bool canStart)
	{
		bool edits = UiWidgets.IconButton(gui, UiWidgets.Column(gui, row, 0, 2), UiIcon.Sliders, "Advanced Edits",
			Color.Style.Action.Skip);
		bool plays = UiWidgets.IconButton(gui, UiWidgets.Column(gui, row, 1, 2), UiIcon.Play, "Play",
			Color.Style.Action.Resume, canStart);

		UiFocus.Entry(area);

		if (edits)
		{
			return QuickAction.EditAll;
		}

		return plays ? QuickAction.Play : QuickAction.None;
	}

	private static float ButtonHeight(ImGui gui)
	{
		return UiMetrics.ButtonHeight(gui) * _buttonSize;
	}
}
