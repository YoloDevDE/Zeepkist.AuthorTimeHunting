using System.Collections.Generic;
using System.Linq;
using AuthorTimeHunting.Gamemodes;
using AuthorTimeHunting.History;
using AuthorTimeHunting.Start;
using AuthorTimeHunting.Util;
using UnityEngine;

namespace AuthorTimeHunting.Menu;

/// <summary>What the player changed in the setup since they picked its preset.</summary>
public static class SetupChanges
{
	private const string _accessLabel = "Access";

	private const string _pointsLabel = "Points";

	private const string _voteSkipLabel = "Vote Skip";

	private const string _hostSkipLabel = "Host Skips Alone";

	private const string _consolationLabel = "Consolation Skip";

	private const string _rerollsLabel = "Rerolls";

	/// <summary>The color of everything that is no longer as the preset has it.</summary>
	public static Color32 Accent => Color.Style.Status.Close;

	/// <summary>The rules that differ, in the order of the tabs. A rule only one of the two has is left out.</summary>
	public static List<SetupChange> Of(RunSettings setup, RunSettings preset)
	{
		Dictionary<string, string> before = Rules(preset).ToDictionary(rule => rule.Label, rule => rule.Value);

		return Rules(setup)
			.Where(rule => rule.Value != null && before[rule.Label] != null)
			.Where(rule => rule.Value != before[rule.Label])
			.Select(rule => new SetupChange(rule.Label, Shown(rule.Value), Shown(before[rule.Label])))
			.ToList();
	}

	/// <summary>"Singleplayer", "Duel", or a multiplayer hunt's teams and how it moves on: "2 Teams of 3, Snipe 30 s".</summary>
	public static string Players(RunSettings setup)
	{
		if (setup.Duel)
		{
			return "Duel";
		}

		return setup.Multiplayer ? $"{GamemodeRules.Teams(setup)}, {Advance(setup)}" : "Singleplayer";
	}

	/// <summary>The tab a rule is set on.</summary>
	public static SetupTab TabOf(string label)
	{
		return label switch
		{
			RuleRows.LevelsLabel or _rerollsLabel => SetupTab.Levels,
			RuleRows.TargetLabel or RuleRows.AttemptsLabel or RuleRows.LevelTimeLabel => SetupTab.Target,
			RuleRows.PerSkipLabel or RuleRows.FreeSkipsLabel or _consolationLabel => SetupTab.Skips,
			RuleRows.PlayersLabel or _accessLabel or _pointsLabel or _voteSkipLabel or _hostSkipLabel => SetupTab.Lobby,
			_ => SetupTab.Clock,
		};
	}

	private static string Advance(RunSettings setup)
	{
		string name = RuleNames.AdvanceName(setup.Advance);

		return setup.Advance switch
		{
			LevelAdvance.SnipeWindow when setup.SnipeSeconds > 0 => $"{name} {RuleNames.SecondsName(setup.SnipeSeconds)}",
			LevelAdvance.FixedTimer => $"{name} {RuleNames.MinutesName(setup.LevelMinutes)}",
			LevelAdvance.Quota => $"{name} {Quota(setup)}{LevelCap(setup)}",
			LevelAdvance.SnipeOrQuota => $"Snipe {RuleNames.SecondsName(setup.SnipeSeconds)} or {Quota(setup)}",
			_ => name,
		};
	}

	private static string Consolation(RunSettings setup)
	{
		return setup.HasSkipMedal ? setup.SkipName : "none";
	}

	private static string Count(int count)
	{
		return count == 0 ? "none" : count.ToString();
	}

	private static string LevelCap(RunSettings setup)
	{
		return setup.LevelMinutes > 0 ? $", max {RuleNames.MinutesName(setup.LevelMinutes)}" : "";
	}

	private static string Quota(RunSettings setup)
	{
		if (setup.QuotaPlayers > 0)
		{
			return $"{setup.QuotaPlayers} players";
		}

		return setup.QuotaLeast > 0 ? $"{setup.QuotaPercent}%, min {setup.QuotaLeast}" : $"{setup.QuotaPercent}%";
	}

	/// <summary>Every rule there is, null where the hunt has no use for it.</summary>
	private static List<ReportRow> Rules(RunSettings setup)
	{
		bool alone = !setup.Multiplayer;

		return
		[
			new ReportRow(RuleRows.PlayersLabel, Players(setup)),
			new ReportRow(_accessLabel, alone ? null : setup.Lobby.ToString()),
			new ReportRow(_pointsLabel, setup.ScoresPoints ? RuleNames.PointTableName(setup.Points) : null),
			new ReportRow(_voteSkipLabel, alone ? null : VoteSkip(setup)),
			new ReportRow(_hostSkipLabel, alone ? null : RuleNames.HostSkipName(setup, setup.HostSkip)),
			.. RuleRows.Of(setup), new ReportRow(_consolationLabel, setup.SkipsCost ? Consolation(setup) : null),
			new ReportRow(_rerollsLabel, alone && setup.RandomPlaylist ? Count(setup.Rerolls) : null),
			new ReportRow("Pause at Finish", setup.HasOthers ? null : RuleNames.FinishPauseName(setup.FinishPause)),
			new ReportRow("ATH Pause", setup.PauseAllowed ? "Allowed" : "Never"),
		];
	}

	private static string Shown(string value)
	{
		return value == "-" ? "none" : value;
	}

	/// <summary>"none", "any time", or when the lobby cannot vote: "not in a snipe, after 2 min".</summary>
	private static string VoteSkip(RunSettings setup)
	{
		if (!setup.VoteSkip)
		{
			return "none";
		}

		List<string> limits = [];

		if (setup.HasSnipe && !setup.VoteSkipInSnipe)
		{
			limits.Add("not in a snipe");
		}

		if (setup.SkipsCost && !setup.VoteSkipForPenalty)
		{
			limits.Add("free skips only");
		}

		if (setup.VoteSkipMinutes > 0)
		{
			limits.Add($"after {RuleNames.MinutesName(setup.VoteSkipMinutes)}");
		}

		return limits.Count == 0 ? "any time" : string.Join(", ", limits);
	}
}
