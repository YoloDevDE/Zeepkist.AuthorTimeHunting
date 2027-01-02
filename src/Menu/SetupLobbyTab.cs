using System;
using System.Collections.Generic;
using System.Linq;
using AuthorTimeHunting.Commands;
using AuthorTimeHunting.Gamemodes;
using AuthorTimeHunting.States.Master.States;
using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.Util;
using Imui.Controls;
using Imui.Core;
using UnityEngine;

namespace AuthorTimeHunting.Menu;

/// <summary>Create Gamemode's tab Lobby: who hunts, in which teams, when the lobby moves on and how it skips.</summary>
public static class SetupLobbyTab
{
	/// <summary>Whether the hunt is for the whole lobby: Singleplayer first, then Multiplayer.</summary>
	private static readonly bool[] _players = [false, true];

	private static readonly HostSkip[] _hostSkips = [HostSkip.OutsideSnipe, HostSkip.Always, HostSkip.ByVote];

	/// <summary>How many teams a multiplayer hunt can have. 0 is as many as the players fill.</summary>
	private static readonly int[] _teamCounts = [1, 2, 3, 4, 5, 6, 8, 0];

	/// <summary>How many players a team takes. 0 is any number, which only a set number of teams can have.</summary>
	private static readonly int[] _teamSizes = [0, 1, 2, 3, 4, 5, 6, 8];

	private static readonly PointTable[] _pointTables = [PointTable.Fixed, PointTable.ByCount];

	private static readonly LevelAdvance[] _advances =
	[
		LevelAdvance.SnipeWindow, LevelAdvance.SnipeOrQuota, LevelAdvance.Quota, LevelAdvance.FixedTimer, LevelAdvance.Manual,
	];

	/// <summary>The fewest players a quota by share needs. 0 is no minimum.</summary>
	private static readonly int[] _quotaLeast = [0, 2, 3, 4, 5, 6, 8, 10];

	/// <summary>How many minutes a level runs before the lobby can vote it away. 0 is at once.</summary>
	private static readonly int[] _voteMinutes = [0, 1, 2, 3, 5, 10, 15];

	/// <summary>
	///     Players: a hunt of your own, or one with others. For those the lobby type comes under it, and under that
	///     the rules of a lobby everyone shares.
	/// </summary>
	public static void Draw(ImGui gui, RunSettings setup)
	{
		bool others = SetupRows.Choice(
			gui,
			"Players",
			setup.HasOthers,
			SetupRows.Preset.HasOthers,
			_players,
			multiplayer => multiplayer ? "Multiplayer" : "Singleplayer",
			"Singleplayer: a hunt of your own, in a private lobby. Multiplayer: with others, in one lobby or in one for " +
			"each of you."
		);

		setup.Multiplayer = others && !setup.Duel;
		setup.Duel = others && setup.Duel;
		DrawCommunityStop(gui);
		SetupRows.DrawRows(gui, setup, others, rules => DrawLobbyType(gui, rules));
		SetupRows.DrawRows(gui, setup, setup.Multiplayer, rules => DrawMultiplayer(gui, rules));
	}

	/// <summary>What the chosen way of moving on needs. Manual needs nothing.</summary>
	private static void DrawAdvance(ImGui gui, RunSettings settings)
	{
		LevelAdvance advance = settings.Advance;

		SetupRows.DrawRows(gui, settings, settings.HasSnipe, rules => DrawSnipe(gui, rules));
		SetupRows.DrawRows(gui, settings, advance == LevelAdvance.FixedTimer, rules => DrawLevelTime(gui, rules));
		SetupRows.DrawRows(gui, settings, settings.HasQuota, rules => DrawQuota(gui, rules));
		SetupRows.DrawRows(gui, settings, advance == LevelAdvance.Quota, rules => DrawLevelCap(gui, rules));
	}

	private static void DrawCommunityStop(ImGui gui)
	{
		if (!StateMasterCommunityHunt.IsActive)
		{
			return;
		}

		ImRect stop = UiMetrics.ButtonRow(gui);

		if (!UiHold.Button(
			    gui,
			    stop,
			    "Hold Stop Community Hunt to end it for the whole lobby",
			    () => UiWidgets.IconButton(gui, stop, UiIcon.Stop, "Stop Community Hunt", Color.Style.Action.Stop)
		    ))
		{
			return;
		}

		AthRequests.Stop();
	}

	/// <summary>When the host can skip without a vote, as far as the other rules leave a choice.</summary>
	private static void DrawHostSkip(ImGui gui, RunSettings settings)
	{
		List<HostSkip> options = _hostSkips.Where(skip => HasHostSkip(settings, skip)).ToList();

		settings.HostSkip = options.Contains(settings.HostSkip) ? settings.HostSkip : HostSkip.OutsideSnipe;

		if (options.Count == 1)
		{
			return;
		}

		SetupRows.Section(gui, "HOST SKIP");
		settings.HostSkip = SetupRows.Choice(
			gui,
			"Host Skips Alone",
			settings.HostSkip,
			options.Contains(SetupRows.Preset.HostSkip) ? SetupRows.Preset.HostSkip : HostSkip.OutsideSnipe,
			options,
			skip => RuleNames.HostSkipName(settings, skip),
			"Whether the host can skip a level without a vote. Never: the host has one vote like everyone else. Broken always " +
			"stays the host's decision."
		);
	}

	private static void DrawLevelCap(ImGui gui, RunSettings settings)
	{
		settings.LevelMinutes = SetupRows.Number(
			gui,
			"Level Time Cap",
			RuleNumbers.LevelTimeCap,
			settings.LevelMinutes,
			SetupRows.Preset.LevelMinutes,
			RuleCode.QuotaMinutes,
			minutes => minutes == 0 ? "No cap" : RuleNames.MinutesName(minutes),
			"The longest a level runs while the quota is not met. Leaving a level nobody took costs what a skip costs. No cap " +
			"waits for the quota."
		);
	}

	private static void DrawLevelTime(ImGui gui, RunSettings settings)
	{
		int minutes = settings.LevelMinutes > 0 ? settings.LevelMinutes : SetupRows.Preset.LevelMinutes;

		settings.LevelMinutes = SetupRows.Number(
			gui,
			"Level Time",
			RuleNumbers.LevelTime,
			minutes,
			SetupRows.Preset.LevelMinutes,
			RuleCode.LevelMinutes,
			RuleNames.MinutesName,
			"How long every level runs, medal or not."
		);
	}

	/// <summary>One lobby for everyone, or one for each player, which is a duel.</summary>
	private static void DrawLobbyType(ImGui gui, RunSettings settings)
	{
		SetupRows.Section(gui, "LOBBY");
		settings.Duel = SetupRows.Choice(
			gui,
			"Lobby",
			settings.Duel,
			SetupRows.Preset.Duel,
			_players,
			duel => duel ? "Multi Lobby" : "Single Lobby",
			"Single Lobby: everyone races in the lobby you host, and only you need the mod. Multi Lobby: a duel, each of " +
			"you in a lobby of your own on the same levels, and both need this version of ATH."
		);
		settings.Multiplayer = !settings.Duel;
	}

	/// <summary>Who gets into the lobby, its teams and when it moves on, with what each way of moving on needs.</summary>
	private static void DrawMultiplayer(ImGui gui, RunSettings settings)
	{
		SetupRows.Shared.DrawAccess(gui, settings, SetupRows.Preset);
		gui.AddSpacing(UiMetrics.Gap(gui));
		UiFields.Resettable(
			gui,
			[Plugin.Instance.MyConfig.LobbyName],
			() => UiFields.Text(gui, "Lobby Name", Plugin.Instance.MyConfig.LobbyName)
		);
		SetupRows.Section(gui, "TEAMS");
		DrawTeams(gui, settings);
		SetupRows.Section(gui, "NEXT LEVEL");
		settings.Advance = SetupRows.Choice(
			gui,
			"Moves On By",
			settings.Advance,
			SetupRows.Preset.Advance,
			_advances,
			RuleNames.AdvanceName,
			RuleNames.AdvanceNote(settings.Advance)
		);
		DrawAdvance(gui, settings);
		SetupRows.Section(gui, "VOTE SKIP");
		DrawVoteSkip(gui, settings);
		DrawHostSkip(gui, settings);
	}

	/// <summary>The quota as a number of players or as a share of the lobby, one of the two.</summary>
	private static void DrawQuota(ImGui gui, RunSettings settings)
	{
		bool players = SetupRows.Choice(
			gui,
			"Quota Counts",
			settings.QuotaPlayers > 0,
			SetupRows.Preset.QuotaPlayers > 0,
			SetupRows.YesNo,
			counted => counted ? "Players" : "Share",
			"Players: a number of players needs the medal. Share: a share of the lobby does."
		);

		SetupRows.DrawRows(
			gui,
			settings,
			!players,
			rules => rules.QuotaPercent = SetupRows.Number(
				gui,
				"Quota Share",
				RuleNumbers.QuotaShare,
				rules.QuotaPercent,
				SetupRows.Preset.QuotaPercent,
				RuleCode.QuotaPercents,
				percent => $"{percent}%",
				"The share of the lobby that needs the medal before the lobby moves on."
			)
		);
		SetupRows.DrawRows(
			gui,
			settings,
			!players,
			rules => rules.QuotaLeast = SetupRows.Number(
				gui,
				"Quota at Least",
				RuleNumbers.QuotaLeast,
				rules.QuotaLeast,
				SetupRows.Preset.QuotaLeast,
				_quotaLeast,
				count => count == 0 ? "No minimum" : $"{count} players",
				"The fewest players the share needs, so the level does not end too soon in a small lobby. In an even smaller one, " +
				"everyone does."
			)
		);
		SetupRows.DrawRows(
			gui,
			settings,
			players,
			rules => rules.QuotaPlayers = SetupRows.Number(
				gui,
				"Quota Players",
				RuleNumbers.QuotaPlayers,
				Math.Max(rules.QuotaPlayers, 1),
				Math.Max(SetupRows.Preset.QuotaPlayers, 1),
				RuleCode.QuotaPlayers,
				count => count.ToString(),
				"How many players need the medal before the lobby moves on. In a smaller lobby, everyone does."
			)
		);

		settings.QuotaPlayers = players ? Math.Max(settings.QuotaPlayers, 1) : 0;
	}

	private static void DrawSnipe(ImGui gui, RunSettings settings)
	{
		settings.SnipeSeconds = SetupRows.Number(
			gui,
			"Snipe Window",
			RuleNumbers.SnipeWindow,
			settings.SnipeSeconds,
			SetupRows.Preset.SnipeSeconds,
			RuleCode.SnipeSeconds,
			seconds => seconds == 0 ? "First medal" : RuleNames.SecondsName(seconds),
			"How long the rest of the lobby has after the first medal on a level. At First " +
			"medal, the first medal ends the level."
		);
	}

	/// <summary>How many players each team takes, and what a place on a level scores.</summary>
	private static void DrawTeamRules(ImGui gui, RunSettings settings)
	{
		List<int> sizes = _teamSizes.Where(size => size > 0 || settings.Teams > 0).ToList();

		settings.TeamSize = sizes.Contains(settings.TeamSize) ? settings.TeamSize : 1;
		settings.TeamSize = SetupRows.Choice(
			gui,
			"Team Size",
			settings.TeamSize,
			sizes.Contains(SetupRows.Preset.TeamSize) ? SetupRows.Preset.TeamSize : 1,
			sizes,
			RuleNames.TeamSizeName,
			"Solo: every player for themselves. Any size: the players spread evenly over the teams. Whoever finds no place " +
			"can drive along, but their times do not count. In the ATH Lobby Setup you can move players to other teams."
		);
		settings.Points = SetupRows.Choice(
			gui,
			"Points",
			settings.Points,
			SetupRows.Preset.Points,
			_pointTables,
			RuleNames.PointTableName,
			RuleNames.PointTableNote(settings.Points)
		);
	}

	/// <summary>How many teams there are, and what counts once there are several.</summary>
	private static void DrawTeams(ImGui gui, RunSettings settings)
	{
		settings.Teams = SetupRows.Choice(
			gui,
			"Teams",
			settings.Teams,
			SetupRows.Preset.Teams,
			_teamCounts,
			RuleNames.TeamsName,
			"1 Team: the whole lobby hunts together, and one medal takes the level for everyone. More: they hunt against " +
			"each other for points. Any number: as many teams as the players fill."
		);
		SetupRows.DrawRows(gui, settings, settings.ScoresPoints, rules => DrawTeamRules(gui, rules));
	}

	private static void DrawVoteLimits(ImGui gui, RunSettings settings)
	{
		SetupRows.DrawRows(
			gui,
			settings,
			settings.HasSnipe,
			rules => rules.VoteSkipInSnipe = SetupRows.Choice(
				gui,
				"During a Snipe",
				rules.VoteSkipInSnipe,
				SetupRows.Preset.VoteSkipInSnipe,
				SetupRows.YesNo,
				allowed => allowed ? "Allowed" : "Forbidden",
				"Forbidden: once the first medal has started the countdown, nobody can vote the level away from who still " +
				"tries to snipe it."
			)
		);
		SetupRows.DrawRows(
			gui,
			settings,
			settings.SkipsCost,
			rules => rules.VoteSkipForPenalty = SetupRows.Choice(
				gui,
				"Penalty Skips",
				rules.VoteSkipForPenalty,
				SetupRows.Preset.VoteSkipForPenalty,
				SetupRows.YesNo,
				allowed => allowed ? "Allowed" : "Forbidden",
				"Forbidden: the lobby can only vote while the skip is free. Then a vote never takes time off the clock."
			)
		);
		settings.VoteSkipMinutes = SetupRows.Number(
			gui,
			"Votes Open After",
			RuleNumbers.VoteSkipMinutes,
			settings.VoteSkipMinutes,
			SetupRows.Preset.VoteSkipMinutes,
			_voteMinutes,
			minutes => minutes == 0 ? "At once" : RuleNames.MinutesName(minutes),
			"How long every level runs before the lobby can vote it away."
		);
		SettingsRows.DrawVotesNeeded(gui, Plugin.Instance.MyConfig);
	}

	/// <summary>Whether the lobby can vote a level away, when it cannot, and how many votes it takes.</summary>
	private static void DrawVoteSkip(ImGui gui, RunSettings settings)
	{
		if (!Plugin.Instance.MyConfig.EnableVoteSkip.Value)
		{
			UiText.Paragraph(
				gui,
				"Enable Vote Skip is off in the settings: ATH leaves the lobby's vote skip as it is.",
				Color.Style.Text.Muted
			);
			return;
		}

		settings.VoteSkip = SetupRows.Switch(
			gui,
			"Vote Skip",
			settings.VoteSkip,
			SetupRows.Preset.VoteSkip,
			"Whether the lobby can vote a level away. Disabled: only the host skips."
		);
		SetupRows.DrawRows(gui, settings, settings.VoteSkip, rules => DrawVoteLimits(gui, rules));
	}

	private static bool HasHostSkip(RunSettings settings, HostSkip skip)
	{
		return skip switch
		{
			HostSkip.Always => settings.HasSnipe,
			HostSkip.ByVote => settings.VoteSkip,
			_ => true,
		};
	}
}
