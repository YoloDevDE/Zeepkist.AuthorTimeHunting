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

/// <summary>Create Gamemode's tab Clock: when the hunt ends, how its clock runs, and what stops it.</summary>
public static class SetupClockTab
{
	private const int _clockStartMs = 3600000;

	private const int _clockPenaltyMs = 300000;

	/// <summary>The medals or levels a hunt ends after, once they are switched on.</summary>
	private const int _endCountStart = 10;

	private const string _endDescription =
		"Check as many as you like: the first one reached ends the hunt. Time reached: the clock runs out. X Medals: " +
		"enough medals are taken. X Levels: enough levels are played.";

	private const string _endlessDescription =
		"Turns the other three off: the hunt runs until you end it, or its playlist is through.";

	private const string _endHint = "Pick one or more. The first one reached ends the hunt.";

	private static readonly int[] _lives = [0, 1, 2, 3, 5, 10];

	private static readonly FinishPause[] _finishPauses = [FinishPause.FinishLine, FinishPause.AllCheckpoints, FinishPause.Never];

	/// <summary>What can end a hunt, together or alone. Without any of them it has no limit.</summary>
	private static readonly HuntEnd[] _huntEnds = [HuntEnd.Time, HuntEnd.Medals, HuntEnd.Levels];

	/// <summary>The counts that can end a hunt, without the 0 that means it is switched off.</summary>
	private static readonly int[] _endCounts = RuleCode.EndCounts.Where(count => count > 0).ToArray();

	/// <summary>The same with a clock, for the rows that need one: the hour's, when the preset has none.</summary>
	public static RunSettings TimedPreset => SetupRows.Preset.Timed ? SetupRows.Preset : ClockPreview(SetupRows.Preset);

	/// <summary>The setup with the hour's clock a switched-on time limit starts with.</summary>
	public static RunSettings ClockPreview(RunSettings settings)
	{
		RunSettings preview = settings.Copy();

		SetClock(preview, true);

		return preview;
	}

	/// <summary>What ends the hunt, its clock if it has one, and what stops that clock.</summary>
	public static void Draw(ImGui gui, RunSettings setup)
	{
		DrawEnd(gui, setup);
		SetupRows.DrawRows(
			gui,
			setup,
			setup.Timed,
			rules =>
			{
				SetupRows.Section(gui, "CLOCK");
				DrawTimeLimit(gui, rules.Timed ? rules : ClockPreview(rules));
			}
		);

		SetupRows.Section(gui, "PAUSES");
		DrawClockStops(gui, setup);
	}

	/// <summary>No cap, then every clock step from the start up.</summary>
	private static List<int> CapSteps(int start)
	{
		return [0, .. RuleCode.ClockMinutes.Where(minutes => minutes >= start)];
	}

	/// <summary>The medal that earns the time gain, and how full the clock may get.</summary>
	private static void DrawBonus(ImGui gui, RunSettings settings)
	{
		settings.BonusMedal = SetupRows.Choice(
			gui,
			"Time Gain Medal",
			settings.BonusMedal,
			SetupRows.Preset.BonusMedal,
			RunSettings.Ladder,
			RuleNames.MedalChoiceName,
			RuleNames.MedalPicture,
			UiCardText.Plain($"The medal that puts the time back. {GamemodeRules.Bonus(settings)}")
		);

		int start = settings.DurationMs / 60000;
		int cap = SetupRows.Number(
			gui,
			"Max Time on Clock",
			RuleNumbers.TimeCap,
			settings.ClockCapMs / 60000,
			SetupRows.Preset.ClockCapMs / 60000,
			CapSteps(start),
			minutes => minutes == 0 ? "No cap" : RuleNames.MinutesName(minutes),
			"The most the clock can hold. No cap lets it grow without a limit."
		);

		settings.ClockCapMs = cap <= 0 ? 0 : Math.Max(cap, start) * 60000;
	}

	/// <summary>
	///     Which finish stops the clock until the next attempt - in Singleplayer, with others it never stops for one
	///     player - and whether ATH Pause may stop it.
	/// </summary>
	private static void DrawClockStops(ImGui gui, RunSettings setup)
	{
		SetupRows.DrawRows(
			gui,
			setup,
			!setup.HasOthers,
			rules => rules.FinishPause = SetupRows.Choice(
				gui,
				"Pause at Finish",
				rules.FinishPause,
				SetupRows.Preset.FinishPause,
				_finishPauses,
				RuleNames.FinishPauseName,
				"Finish (Any%): crossing the finish stops the clock until you respawn, even with a " +
				"checkpoint missed. Finish + All CPs: only a finish with every checkpoint does. Never: the clock runs " +
				"on until ATH Pause."
			)
		);
		setup.PauseAllowed = SetupRows.Choice(
			gui,
			"ATH Pause",
			setup.PauseAllowed,
			SetupRows.Preset.PauseAllowed,
			SetupRows.YesNo,
			allowed => allowed ? "Allowed" : "Never",
			"Allowed: ATH Pause in the pause menu stops the clock for a break. Never: no break, the clock always runs."
		);
	}

	/// <summary>
	///     What ends the hunt: the time limit, a count of medals, a count of levels, the first one reached, or no limit
	///     at all. The counts that are on stand under it, the time limit under Clock.
	/// </summary>
	private static void DrawEnd(ImGui gui, RunSettings setup)
	{
		bool changed = _huntEnds.Any(end => Ends(setup, end) != Ends(SetupRows.Preset, end));

		if (SetupRows.ChangeableRow(gui, changed, EndNames(SetupRows.Preset), () => DrawEnds(gui, setup)))
		{
			ResetEnds(setup);
		}

		gui.BeginIndent();
		SetupRows.DrawRows(
			gui,
			setup,
			setup.EndTargets > 0,
			rules => rules.EndTargets = SetupRows.Number(
				gui,
				"Medals",
				RuleNumbers.EndTargets,
				EndCount(rules.EndTargets),
				EndCount(SetupRows.Preset.EndTargets),
				_endCounts,
				count => count.ToString(),
				"The hunt ends once this many medals are taken. In multiplayer a level counts once, however many players take it."
			)
		);
		SetupRows.DrawRows(gui, setup, setup.EndLevels > 0, rules => DrawEndLevels(gui, rules));
		gui.EndIndent();
		SetupRows.DrawRows(
			gui,
			setup,
			!setup.Multiplayer,
			rules => rules.Lives = SetupRows.Number(
				gui,
				"Lives",
				RuleNumbers.Lives,
				rules.Lives,
				SetupRows.Preset.Lives,
				_lives,
				count => count == 0 ? "Unlimited" : count.ToString(),
				"Every level you leave without its target costs a life, and without lives the hunt is over. A free skip or a broken " +
				"level costs none."
			)
		);
		SetupRows.DrawRows(
			gui,
			setup,
			!setup.Multiplayer,
			rules => rules.Cards = SetupRows.Switch(
				gui,
				"Cards",
				rules.Cards,
				SetupRows.Preset.Cards,
				"After every 3 levels you pick 1 of 3 cards: good ones when you took most of them, else bad ones. In a duel after " +
				"every level. They change the next levels."
			)
		);
	}

	private static void DrawEndBox(ImGui gui, ImRect rect, RunSettings setup, HuntEnd end, string description)
	{
		bool on = Ends(setup, end);

		if (UiFields.Toggle(gui, rect, EndName(end), on, description) == on)
		{
			return;
		}

		PressEnd(setup, end);
	}

	/// <summary>How many levels end the hunt, and whether the broken ones are among them.</summary>
	private static void DrawEndLevels(ImGui gui, RunSettings settings)
	{
		settings.EndLevels = SetupRows.Number(
			gui,
			"Levels",
			RuleNumbers.EndLevels,
			EndCount(settings.EndLevels),
			EndCount(SetupRows.Preset.EndLevels),
			_endCounts,
			count => count.ToString(),
			"The hunt ends after this many levels, taken or skipped."
		);
		settings.EndCountsBroken = SetupRows.Choice(
			gui,
			"Broken Levels",
			settings.EndCountsBroken,
			SetupRows.Preset.EndCountsBroken,
			SetupRows.YesNo,
			counted => counted ? "Include" : "Exclude",
			"Exclude: a broken level does not count. Include: a level you report as broken " +
			"counts too. One that ATH writes off by itself, Autobroken, never counts."
		);
	}

	/// <summary>The ends as checkboxes, as they go together, and under them No Limit, which clears them all.</summary>
	private static void DrawEnds(ImGui gui, RunSettings setup)
	{
		ImRect row = UiMetrics.ButtonRow(gui);
		ImRect label = row.TakeLeft(UiMetrics.LabelWidth(row.W), out ImRect ends);
		ImRect second = UiMetrics.ButtonRow(gui);
		ImRect or = second.TakeLeft(UiMetrics.LabelWidth(second.W), out ImRect endless);

		UiText.Left(gui, "Hunt Ends After", Color.Style.Text.Muted, label);
		UiText.Left(gui, "or", Color.Style.Text.Muted, or);

		for (int index = 0; index < _huntEnds.Length; index++)
		{
			DrawEndBox(gui, UiWidgets.Column(gui, ends, index, _huntEnds.Length), setup, _huntEnds[index], _endDescription);
		}

		DrawEndBox(gui, UiWidgets.Column(gui, endless, 0, _huntEnds.Length), setup, HuntEnd.Never, _endlessDescription);
		UiText.Paragraph(gui, _endHint, Color.Style.Text.Muted);
	}

	/// <summary>The time limit, its overtime and what a medal puts back.</summary>
	private static void DrawTimeLimit(ImGui gui, RunSettings settings)
	{
		SetupRows.Shared.DrawTimeLimit(gui, settings, TimedPreset);
		SetupRows.Shared.DrawOvertime(gui, settings, SetupRows.Preset);
		settings.TargetBonusMs = SetupRows.Number(
			gui,
			"Time Gain",
			RuleNumbers.TimeGain,
			settings.TargetBonusMs / 1000,
			TimedPreset.TargetBonusMs / 1000,
			RuleCode.BonusSeconds,
			seconds => seconds == 0 ? "Off" : RuleNames.SecondsName(seconds),
			"The time a medal puts back on the clock, once a level."
		) * 1000;
		SetupRows.DrawRows(gui, settings, settings.TargetBonusMs > 0, rules => DrawBonus(gui, rules));
	}

	/// <summary>The count that ends the hunt, or while it is off the one it starts with.</summary>
	private static int EndCount(int count)
	{
		return count > 0 ? count : _endCountStart;
	}

	private static string EndName(HuntEnd end)
	{
		return end switch
		{
			HuntEnd.Time => "Time reached",
			HuntEnd.Medals => "X Medals",
			HuntEnd.Levels => "X Levels",
			_ => "No Limit",
		};
	}

	/// <summary>The ends that are switched on: "Time reached, X Medals".</summary>
	private static string EndNames(RunSettings setup)
	{
		HuntEnd[] on = _huntEnds.Where(end => Ends(setup, end)).ToArray();

		return on.Length == 0 ? EndName(HuntEnd.Never) : string.Join(", ", on.Select(EndName));
	}

	/// <summary>Whether the end is switched on. Never is, while nothing else is.</summary>
	private static bool Ends(RunSettings setup, HuntEnd end)
	{
		return end switch
		{
			HuntEnd.Medals => setup.EndTargets > 0,
			HuntEnd.Levels => setup.EndLevels > 0,
			HuntEnd.Time => setup.Timed,
			_ => setup.EndTargets == 0 && setup.EndLevels == 0 && !setup.Timed,
		};
	}

	/// <summary>A pressed end switches on or off. Never switches every other one off.</summary>
	private static void PressEnd(RunSettings setup, HuntEnd pressed)
	{
		switch (pressed)
		{
			case HuntEnd.Medals:
				setup.EndTargets = setup.EndTargets > 0 ? 0 : _endCountStart;
				break;
			case HuntEnd.Levels:
				setup.EndLevels = setup.EndLevels > 0 ? 0 : _endCountStart;
				break;
			case HuntEnd.Time:
				SetClock(setup, !setup.Timed);
				break;
			default:
				setup.EndTargets = 0;
				setup.EndLevels = 0;
				SetClock(setup, false);
				break;
		}
	}

	private static void ResetEnds(RunSettings setup)
	{
		setup.EndTargets = SetupRows.Preset.EndTargets;
		setup.EndLevels = SetupRows.Preset.EndLevels;

		if (setup.Timed == SetupRows.Preset.Timed)
		{
			return;
		}

		setup.DurationMs = SetupRows.Preset.DurationMs;
		setup.PenaltyTimeMs = SetupRows.Preset.PenaltyTimeMs;
	}

	/// <summary>A time limit switched on starts at the hour, with the Author Time Hunt's penalty.</summary>
	private static void SetClock(RunSettings setup, bool on)
	{
		setup.DurationMs = on ? _clockStartMs : 0;
		setup.PenaltyTimeMs = on ? _clockPenaltyMs : 0;
	}
}
