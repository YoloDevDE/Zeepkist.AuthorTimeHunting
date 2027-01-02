using System;
using AuthorTimeHunting.Gamemodes;
using AuthorTimeHunting.UI.Toolkit;
using Imui.Core;

namespace AuthorTimeHunting.Menu;

/// <summary>Create Gamemode's rows for the levels: which random ones come up, and how a playlist is played.</summary>
public static class SetupLevelsTab
{
	/// <summary>The fewest and the most records a random level can be asked for, 0 for any number.</summary>
	private static readonly int[] _leastRecords = [0, 5, 10, 20, 50, 100, 200];

	private static readonly int[] _mostRecords = [0, 5, 10, 20, 50];

	/// <summary>What a playlist does once it is through, in the order of their cards.</summary>
	private static readonly PlaylistEnd[] _playlistEnds =
	[
		PlaylistEnd.EndHunt, PlaylistEnd.StartOver, PlaylistEnd.Missed, PlaylistEnd.RandomLevels, PlaylistEnd.AdventureLevels,
	];

	/// <summary>The order of a playlist, whether a level comes twice, and what comes after its last one.</summary>
	public static void DrawPlaylistRules(ImGui gui, RunSettings settings)
	{
		DrawOrder(gui, settings);
		DrawRepeats(gui, settings);
		settings.PlaylistEnd = FitsRepeats(settings, settings.PlaylistEnd) ? settings.PlaylistEnd : PlaylistEnd.EndHunt;
		settings.PlaylistEnd = SetupRows.Resettable(
			gui,
			settings.PlaylistEnd,
			SetupRows.Preset.PlaylistEnd,
			RuleNames.PlaylistEndName(SetupRows.Preset.PlaylistEnd),
			() => UiFields.Dropdown(
				gui,
				"Playlist End",
				settings.PlaylistEnd,
				_playlistEnds,
				RuleNames.PlaylistEndName,
				end => FitsRepeats(settings, end),
				$"{GamemodeRules.PlaylistThrough(settings)} The gray ones need Repeats."
			)
		);
	}

	public static void DrawRandomLevels(ImGui gui, RunSettings settings)
	{
		SetupRows.Shared.DrawPool(gui, settings, SetupRows.Preset);
		SetupRows.DrawRows(
			gui,
			settings,
			settings.Pool == LevelPool.Unbeaten,
			rules => rules.UnbeatenMedal = SetupRows.Choice(
				gui,
				"Unbeaten Medal",
				rules.UnbeatenMedal,
				SetupRows.Preset.UnbeatenMedal,
				RunSettings.UnbeatenMedals,
				RuleNames.MedalChoiceName,
				RuleNames.MedalPicture,
				"The medal nobody has yet. The slower the medal, the rarer such a level."
			)
		);
		SetupRows.DrawRows(
			gui,
			settings,
			settings.Pool == LevelPool.Beaten,
			rules => rules.BeatenMedal = SetupRows.Choice(
				gui,
				"Beaten Medal",
				rules.BeatenMedal,
				SetupRows.Preset.BeatenMedal,
				RunSettings.BeatenMedals,
				RuleNames.MedalChoiceName,
				RuleNames.MedalPicture,
				"The medal somebody already has, so you know it can be done."
			)
		);
		SetupRows.DrawRows(gui, settings, settings.HasRecordRange, rules => DrawRecordRange(gui, rules));
		SetupRows.DrawRows(
			gui,
			settings,
			settings.HasRecordRange && !settings.Multiplayer,
			rules => rules.NewLevelsOnly = SetupRows.Choice(
				gui,
				"Levels You Know",
				rules.NewLevelsOnly,
				SetupRows.Preset.NewLevelsOnly,
				SetupRows.YesNo,
				left => left ? "Left out" : "Included",
				"Left out: only levels you have no record on yet come up."
			)
		);
		SetupRows.DrawRows(
			gui,
			settings,
			settings.HasRecordRange && settings.MostRecords == 0,
			rules => rules.AdventureLevels = SetupRows.Choice(
				gui,
				"Adventure Levels",
				rules.AdventureLevels,
				SetupRows.Preset.AdventureLevels,
				SetupRows.YesNo,
				included => included ? "Included" : "Left out",
				"Included: the game's own adventure levels come up between the workshop levels. Altered ones do not count."
			)
		);
		DrawRepeats(gui, settings);
		SetupRows.DrawRows(gui, settings, !settings.Multiplayer, rules => DrawRerolls(gui, rules));
	}

	/// <summary>The playlist in its own order, or shuffled anew for every run.</summary>
	private static void DrawOrder(ImGui gui, RunSettings setup)
	{
		setup.ShufflePlaylist = SetupRows.Choice(
			gui,
			"Order",
			setup.ShufflePlaylist,
			SetupRows.Preset.ShufflePlaylist,
			SetupRows.YesNo,
			shuffled => shuffled ? "Random" : "Playlist order",
			"Playlist order: the levels come as the playlist lists them. Random: shuffled anew for every hunt."
		);
	}

	/// <summary>The fewest and the most records of a level. The most is never under the fewest.</summary>
	private static void DrawRecordRange(ImGui gui, RunSettings settings)
	{
		settings.LeastRecords = SetupRows.Number(
			gui,
			"Least Records",
			RuleNumbers.LeastRecords,
			settings.LeastRecords,
			SetupRows.Preset.LeastRecords,
			_leastRecords,
			RuleNames.RecordsName,
			"How many records a level needs on GTR to come up. Many records mean a popular level. One player can have several."
		);

		int most = SetupRows.Number(
			gui,
			"Most Records",
			RuleNumbers.MostRecords,
			settings.MostRecords,
			SetupRows.Preset.MostRecords,
			_mostRecords,
			RuleNames.RecordsName,
			"How many records a level may have on GTR. Few records mean hardly anybody drove it."
		);

		settings.MostRecords = most == 0 ? 0 : Math.Max(most, settings.LeastRecords);
	}

	private static void DrawRepeats(ImGui gui, RunSettings settings)
	{
		settings.RejectDuplicateLevels = !SetupRows.Choice(
			gui,
			"Repeats",
			!settings.RejectDuplicateLevels,
			!SetupRows.Preset.RejectDuplicateLevels,
			SetupRows.YesNo,
			allowed => allowed ? "Allowed" : "Never",
			"Allowed: a level may come up again in the same hunt. Never: every level of a hunt is " + "a new one."
		);
	}

	/// <summary>How often the ATH Intro Screen may draw another first level.</summary>
	private static void DrawRerolls(ImGui gui, RunSettings settings)
	{
		settings.Rerolls = SetupRows.Number(
			gui,
			"Rerolls",
			RuleNumbers.Rerolls,
			settings.Rerolls,
			SetupRows.Preset.Rerolls,
			RuleCode.RerollCounts,
			count => count == 0 ? "None" : count.ToString(),
			"How often the ATH Intro Screen lets you draw another first level. None: " +
			"the first level drawn is the one you play."
		);
	}

	/// <summary>A playlist that plays its levels again only fits a hunt with repeats.</summary>
	private static bool FitsRepeats(RunSettings settings, PlaylistEnd end)
	{
		return !settings.RejectDuplicateLevels || end is not (PlaylistEnd.StartOver or PlaylistEnd.Missed);
	}
}
