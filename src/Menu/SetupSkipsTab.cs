using AuthorTimeHunting.Gamemodes;
using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.Util;
using Imui.Core;
using UnityEngine;

namespace AuthorTimeHunting.Menu;

/// <summary>Create Gamemode's tab Skips: which skips are free, and what the others cost.</summary>
public static class SetupSkipsTab
{
	private static readonly PenaltyExtra[] _penaltyExtras =
	[
		PenaltyExtra.None, PenaltyExtra.MedalTime, PenaltyExtra.TimeLeft, PenaltyExtra.TimePassed,
	];

	/// <summary>The shares of the clock a skip can cost, in percent.</summary>
	private static readonly int[] _penaltyPercents = [1, 5, 10, 15, 20, 25, 30, 40, 50, 75];

	/// <summary>What a skip costs, and once it costs anything, the skips that do not.</summary>
	public static void Draw(ImGui gui, RunSettings settings)
	{
		if (settings.Duel)
		{
			UiText.Paragraph(
				gui,
				"In a duel a skip never costs time, so both hunts end together. With Lives it costs a life.",
				Color.Style.Text.Muted
			);
			return;
		}

		if (!settings.Timed)
		{
			UiText.Paragraph(
				gui,
				"Without a time limit every skip is free. Turn on Time reached under Clock to give a skip a " + "cost.",
				Color.Style.Text.Muted
			);
		}

		SetupRows.DrawRows(
			gui,
			settings,
			settings.Timed,
			rules => DrawPenalty(gui, rules.Timed ? rules : SetupClockTab.ClockPreview(rules))
		);
		SetupRows.DrawRows(
			gui,
			settings,
			settings.SkipsCost,
			rules =>
			{
				SetupRows.Section(gui, "FREE SKIPS");
				SetupRows.Shared.DrawFreeSkips(gui, rules, SetupRows.Preset);
				DrawConsolation(gui, rules);
			}
		);
	}

	/// <summary>Not with the slowest medal as the target, as none is under it.</summary>
	private static void DrawConsolation(ImGui gui, RunSettings settings)
	{
		SetupRows.DrawRows(
			gui,
			settings,
			SharedRuleRows.HasConsolation(settings),
			rules => SetupRows.Shared.DrawConsolation(gui, rules, SetupRows.Preset)
		);
	}

	/// <summary>What a skip costs: a fixed time, and on top a medal's time on the level or a share of the clock.</summary>
	private static void DrawPenalty(ImGui gui, RunSettings settings)
	{
		string cost = UiCardText.Plain(string.Join(" ", GamemodeRules.Skips(settings)));

		SetupRows.Shared.DrawPenalty(gui, settings, SetupClockTab.TimedPreset);
		settings.PenaltyExtra = SetupRows.Choice(
			gui,
			"Extra Penalty",
			settings.PenaltyExtra,
			SetupRows.Preset.PenaltyExtra,
			_penaltyExtras,
			RuleNames.ExtraName,
			"What a skip costs on top of the Skip Penalty. Medal time: a medal's time on that level. % of time " +
			"left: a share of what the clock has left. % of time passed: a share of the time the hunt has run so far, " +
			$"so skips get dearer the longer you last. {cost}"
		);
		SetupRows.DrawRows(
			gui,
			settings,
			settings.PenaltyExtra == PenaltyExtra.MedalTime,
			rules => rules.PenaltyMedal = SetupRows.Choice(
				gui,
				"Penalty Medal",
				rules.PenaltyMedal,
				SetupRows.Preset.PenaltyMedal,
				RunSettings.PenaltyMedals,
				RuleNames.MedalChoiceName,
				RuleNames.MedalPicture,
				"The medal whose time a skip costs."
			)
		);
		SetupRows.DrawRows(
			gui,
			settings,
			settings.PenaltyExtra is PenaltyExtra.TimeLeft or PenaltyExtra.TimePassed,
			rules => rules.PenaltyPercent = SetupRows.Number(
				gui,
				"Penalty Share",
				RuleNumbers.PenaltyOfTimeLeft,
				rules.PenaltyPercent,
				SetupRows.Preset.PenaltyPercent,
				_penaltyPercents,
				percent => $"{percent}%",
				"How much of that time a skip costs."
			)
		);
	}
}
