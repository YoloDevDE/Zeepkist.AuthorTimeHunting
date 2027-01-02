using System;
using System.Collections.Generic;
using System.Linq;
using AuthorTimeHunting.Gamemodes;
using AuthorTimeHunting.UI.Toolkit;
using Imui.Core;

namespace AuthorTimeHunting.Menu;

/// <summary>
///     The rules both Quick Edit and Create Gamemode can change. A rule has the same name, values, note and side effects in both;
///     only the look of its row is the page's own.
/// </summary>
public class SharedRuleRows(IRuleRowStyle style)
{
	private const int _msPerSecond = 1000;

	private const int _msPerMinute = 60000;

	private static readonly LobbyKind[] _lobbies = [LobbyKind.Public, LobbyKind.Private];

	private static readonly LevelPool[] _pools = [LevelPool.Any, LevelPool.NoRecords, LevelPool.Unbeaten, LevelPool.Beaten];

	/// <summary>Whether there is a medal under the target that could earn the Consolation Skip.</summary>
	public static bool HasConsolation(RunSettings rules)
	{
		return rules.SkipsCost && Steps(rules) > 1;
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

	/// <summary>Who gets into the lobby.</summary>
	public void DrawAccess(ImGui gui, RunSettings rules, RunSettings standard)
	{
		rules.Lobby = Choice(
			gui,
			"Access",
			rules.Lobby,
			standard.Lobby,
			_lobbies,
			kind => kind.ToString(),
			RuleNames.AccessNote(rules.Lobby)
		);
	}

	/// <summary>The medal under the target that skips for free. A step past the last medal stays set, for a faster target.</summary>
	public void DrawConsolation(ImGui gui, RunSettings rules, RunSettings standard)
	{
		int goal = RunSettings.LadderIndex(rules.Goal);
		int shown = RunSettings.LadderIndex(rules.SkipMedal) - goal;
		int preset = Math.Min(standard.SkipStep, Steps(rules) - 1);
		int picked = style.Row(
			gui,
			shown,
			preset,
			step => ConsolationName(goal, step),
			() => UiFields.Choice(
				gui,
				"Consolation Skip",
				shown,
				Enumerable.Range(0, Steps(rules)).ToList(),
				step => ConsolationName(goal, step),
				step => step == 0 ? null : RuleNames.MedalPicture(RunSettings.Ladder[goal + step]),
				$"{RuleNames.ConsolationNote} {SkipsNote(rules)}"
			)
		);

		if (picked == shown)
		{
			return;
		}

		rules.SkipStep = picked;
	}

	public void DrawFreeSkips(ImGui gui, RunSettings rules, RunSettings standard)
	{
		rules.FreeSkips = Number(
			gui,
			"Free Skips",
			RuleNumbers.FreeSkips,
			rules.FreeSkips,
			standard.FreeSkips,
			RuleCode.FreeSkipCounts,
			count => count.ToString(),
			$"{RuleNames.FreeSkipsNote} {SkipsNote(rules)}"
		);
	}

	public void DrawOvertime(ImGui gui, RunSettings rules, RunSettings standard)
	{
		rules.Overtime = style.Row(
			gui,
			rules.Overtime,
			standard.Overtime,
			on => on ? "Enabled" : "Disabled",
			() => UiFields.Switch(gui, "Overtime", rules.Overtime, RuleNames.OvertimeNote)
		);
	}

	public void DrawPenalty(ImGui gui, RunSettings rules, RunSettings standard)
	{
		rules.PenaltyTimeMs = Number(
			gui,
			"Skip Penalty",
			RuleNumbers.Penalty,
			rules.PenaltyTimeMs / _msPerSecond,
			standard.PenaltyTimeMs / _msPerSecond,
			RuleCode.PenaltySeconds,
			seconds => seconds == 0 ? "None" : RuleNames.SecondsName(seconds),
			$"{RuleNames.PenaltyNote} {SkipsNote(rules)}"
		) * _msPerSecond;
	}

	/// <summary>Which random levels come up.</summary>
	public void DrawPool(ImGui gui, RunSettings rules, RunSettings standard)
	{
		rules.Pool = Choice(
			gui,
			"Level Pool",
			rules.Pool,
			standard.Pool,
			_pools,
			RuleNames.PoolName,
			UiCardText.Plain(GamemodeRules.Levels(rules))
		);
	}

	/// <summary>The medal that takes a level. <paramref name="set" /> is what a newly picked one does to the other rules.</summary>
	public void DrawTarget(ImGui gui, RunSettings rules, RunSettings standard, Action<RunSettings, HuntMedal> set)
	{
		HuntMedal picked = style.Row(
			gui,
			rules.Goal,
			standard.Goal,
			RuleNames.MedalChoiceName,
			() => UiFields.Choice(
				gui,
				"Target",
				rules.Goal,
				RunSettings.Ladder,
				RuleNames.MedalChoiceName,
				RuleNames.MedalPicture,
				GamemodeRules.Goal(rules)
			)
		);

		if (picked == rules.Goal)
		{
			return;
		}

		set(rules, picked);
	}

	public void DrawTimeLimit(ImGui gui, RunSettings rules, RunSettings standard)
	{
		int picked = Number(
			gui,
			"Time Limit",
			RuleNumbers.TimeLimit,
			rules.DurationMs / _msPerMinute,
			standard.DurationMs / _msPerMinute,
			RuleCode.ClockMinutes,
			RuleNames.MinutesName,
			RuleNames.TimeLimitNote
		) * _msPerMinute;

		if (picked == rules.DurationMs)
		{
			return;
		}

		SetTimeLimit(rules, picked);
	}

	/// <summary>The medal so many steps under the target, by its place on the ladder.</summary>
	private static string ConsolationName(int goal, int step)
	{
		return step == 0 ? "None" : RuleNames.MedalChoiceName(RunSettings.Ladder[goal + step]);
	}

	/// <summary>What the skips of these rules cost, in words.</summary>
	private static string SkipsNote(RunSettings rules)
	{
		return UiCardText.Plain(string.Join(" ", GamemodeRules.Skips(rules)));
	}

	/// <summary>How many choices the Consolation Skip has: none, and every medal under the target.</summary>
	private static int Steps(RunSettings rules)
	{
		return RunSettings.Ladder.Length - RunSettings.LadderIndex(rules.Goal);
	}

	private T Choice<T>(
		ImGui gui,
		string label,
		T value,
		T standard,
		IReadOnlyList<T> options,
		Func<T, string> name,
		string description
	)
	{
		return style.Row(gui, value, standard, name, () => UiFields.Choice(gui, label, value, options, name, description));
	}

	private int Number(
		ImGui gui,
		string label,
		RuleNumber number,
		int value,
		int standard,
		IReadOnlyList<int> steps,
		Func<int, string> name,
		string description
	)
	{
		return style.Row(
			gui,
			value,
			standard,
			name,
			() => UiFields.Steps(gui, label, value, steps, number.Most, name, $"{description} {number.TypeHint}")
		);
	}
}
