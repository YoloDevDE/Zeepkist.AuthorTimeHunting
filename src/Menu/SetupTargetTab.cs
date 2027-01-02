using System.Collections.Generic;
using AuthorTimeHunting.Gamemodes;
using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.Util;
using Imui.Core;
using UnityEngine;

namespace AuthorTimeHunting.Menu;

/// <summary>Create Gamemode's tab Target: the medal that takes a level, and how long and how often it can be tried.</summary>
public static class SetupTargetTab
{
	/// <summary>The minutes a level can give in singleplayer, and the lives a hunt can have, 0 for no limit.</summary>
	private static readonly int[] _levelLimits = [0, 1, 2, 3, 5, 10, 15];

	/// <summary>The medal that takes a level, and how many attempts it gives.</summary>
	public static void Draw(ImGui gui, RunSettings setup)
	{
		SetupRows.DrawRows(gui, setup, !setup.Multiplayer, rules => DrawRandomTargets(gui, rules));
		SetupRows.DrawRows(
			gui,
			setup,
			!setup.HuntsRandomTargets,
			rules => SetupRows.Shared.DrawTarget(gui, rules, SetupRows.Preset, SetTarget)
		);

		SetupRows.DrawRows(
			gui,
			setup,
			setup.MayLackRecord && WithoutRecordChoices(setup).Count > 1,
			rules => DrawWithoutRecord(gui, rules)
		);
		DrawUnchartedNote(gui, setup);
		SetupRows.DrawRows(
			gui,
			setup,
			setup.Goal != HuntMedal.AnyTime,
			rules => rules.TiesCount = SetupRows.Choice(
				gui,
				"Ties",
				rules.TiesCount,
				SetupRows.Preset.TiesCount,
				SetupRows.YesNo,
				count => count ? "Count" : "Don't count",
				"Count: a time equal to the target takes it too. Don't count: only a faster time does."
			)
		);
		SetupRows.DrawRows(gui, setup, !setup.Multiplayer, rules => DrawAttempts(gui, rules));
		SetupRows.DrawRows(
			gui,
			setup,
			!setup.Multiplayer,
			rules => rules.MinutesPerLevel = SetupRows.Number(
				gui,
				"Time per Level",
				RuleNumbers.MinutesPerLevel,
				rules.MinutesPerLevel,
				SetupRows.Preset.MinutesPerLevel,
				_levelLimits,
				minutes => minutes == 0 ? "Unlimited" : RuleNames.MinutesName(minutes),
				"How long you can drive a level before it is lost. When the time is up, you may still finish your attempt while the " +
				"target is in reach."
			)
		);
	}

	/// <summary>How many attempts a level gives before it is lost.</summary>
	private static void DrawAttempts(ImGui gui, RunSettings settings)
	{
		settings.AttemptsPerLevel = SetupRows.Number(
			gui,
			"Attempts per Level",
			RuleNumbers.Attempts,
			settings.AttemptsPerLevel,
			SetupRows.Preset.AttemptsPerLevel,
			RuleCode.AttemptCounts,
			count => count == 0 ? "Unlimited" : count.ToString(),
			"Unlimited: drive a level until you take its medal or skip it. With a limit, the respawn after " +
			"the last attempt loses the level: ATH skips it, at the price any skip has. The last attempt cannot be paused."
		);
	}

	/// <summary>Another target on every level. The hunt's own goes back to the author time, as it no longer counts.</summary>
	private static void DrawRandomTargets(ImGui gui, RunSettings setup)
	{
		bool random = SetupRows.Switch(
			gui,
			"Random Targets",
			setup.RandomTargets,
			SetupRows.Preset.RandomTargets,
			"Every level gets a random medal as its target, from bronze up to the world record."
		);

		if (random == setup.RandomTargets)
		{
			return;
		}

		setup.RandomTargets = random;
		setup.SetGoal(HuntMedal.Author);
	}

	/// <summary>Says so when no level of the hunt can have the target, as the pool only has levels without records.</summary>
	private static void DrawUnchartedNote(ImGui gui, RunSettings setup)
	{
		if (!setup.HuntsRecord || setup.AnyTimeSetsRecord || !setup.RandomPlaylist || setup.Pool != LevelPool.NoRecords)
		{
			return;
		}

		UiText.Paragraph(
			gui,
			$"No level of the pool {RuleNames.PoolName(setup.Pool)} has a {setup.GoalName} yet: you hunt the author times.",
			Color.Style.Status.Warning
		);
	}

	/// <summary>What a level without the record the goal needs is played for.</summary>
	private static void DrawWithoutRecord(ImGui gui, RunSettings settings)
	{
		string medal = settings.HuntsRecord ? RuleNames.MedalChoiceName(settings.Goal) : "Record";
		List<WithoutRecord> choices = WithoutRecordChoices(settings);
		WithoutRecord shown = choices.Contains(settings.WithoutRecord) ? settings.WithoutRecord : WithoutRecord.NextMedal;
		WithoutRecord picked = SetupRows.Choice(
			gui,
			$"If No {medal}",
			shown,
			SetupRows.Preset.WithoutRecord,
			choices,
			RuleNames.WithoutRecordName,
			"What happens on a level where GTR has no WR, Apex or Expert, because nobody or too few have a record on it. " +
			"Skip Level: only levels that have the medal come up. Next Medal: the next slower medal the level has counts, down to AT, " +
			"which GTR does not check for cheats. Set Any Time, for WR only: any finish takes the level, as it is the first record."
		);

		if (picked == shown)
		{
			return;
		}

		settings.WithoutRecord = picked;
	}

	/// <summary>A hunt for a medal not every level has starts with only those that have it.</summary>
	private static void SetTarget(RunSettings setup, HuntMedal goal)
	{
		bool starts = RunSettings.IsRecordMedal(goal) && !setup.HuntsRecord;

		setup.SetGoal(goal);

		if (!starts)
		{
			return;
		}

		setup.WithoutRecord = WithoutRecord.SkipLevel;
	}

	/// <summary>Any time only stands in for a world record. A pool of levels without records has none to skip to.</summary>
	private static List<WithoutRecord> WithoutRecordChoices(RunSettings settings)
	{
		List<WithoutRecord> choices = [WithoutRecord.NextMedal];

		if (settings.Goal == HuntMedal.WorldRecord)
		{
			choices.Add(WithoutRecord.AnyTime);
		}

		if (!settings.RandomPlaylist || settings.Pool != LevelPool.NoRecords)
		{
			choices.Add(WithoutRecord.SkipLevel);
		}

		return choices;
	}
}
