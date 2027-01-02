using System;
using System.Collections.Generic;
using System.Linq;
using AuthorTimeHunting.Cards;
using AuthorTimeHunting.Entities;
using AuthorTimeHunting.Gamemodes;
using AuthorTimeHunting.States.Ath;
using AuthorTimeHunting.Trophies;
using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.Util;
using UnityEngine;

namespace AuthorTimeHunting.History;

/// <summary>
///     The end-of-run report, as data. A snapshot, because the run's state machine is torn down
///     right after it is built.
/// </summary>
public class RunReportView
{
	private RunReportView()
	{
	}

	public string Kicker { get; private set; }

	public string Headline { get; private set; }

	public string PlayerName { get; private set; }

	public IReadOnlyList<HistoryRow> History { get; private set; }

	public int AuthorMedals { get; private set; }
	public int GoldMedals { get; private set; }
	public int Penalties { get; private set; }

	/// <summary>The cards of the Overview: the time, the effort and, for a run just ended, its records.</summary>
	public IReadOnlyList<ReportSection> Sections { get; private set; }

	public IReadOnlyList<LevelRow> Levels { get; private set; }

	/// <summary>The run's highlights. A run saved before they were kept has none.</summary>
	public IReadOnlyList<RunAward> Awards { get; private set; } = [];

	/// <summary>The cards picked in the hunt, in order. Empty for a hunt without cards.</summary>
	public IReadOnlyList<PickedCard> Cards { get; private set; } = [];

	/// <summary>What the levels' target column holds: the hunt's goal, "Author Time" for a run saved before it was kept.</summary>
	public string TargetName { get; private set; } = "Author Time";

	/// <summary>The medals the counts stand for. A run saved before they were kept shows author and gold.</summary>
	public HuntMedal Goal { get; private set; } = HuntMedal.Author;

	public HuntMedal SkipMedal { get; private set; } = HuntMedal.Gold;

	/// <summary>Whether a medal under the target skips for free. Without one, only the target is shown.</summary>
	public bool HasSkipMedal => SkipMedal != Goal;

	/// <summary>The run's rules as their code. Null for the match history and runs saved before codes.</summary>
	public string RuleCode { get; private set; }

	/// <summary>What the hunt was: a preset's name, or "Custom (from X)". Null for the match history.</summary>
	public string Mode { get; private set; }

	/// <summary>Whether <see cref="Mode" /> is a preset's, shown in color, or a custom setup, shown gray.</summary>
	public bool IsPreset { get; private set; }

	/// <summary>The run's rules, row by row. Empty for the match history and runs saved before codes.</summary>
	public IReadOnlyList<ReportRow> Rules { get; private set; } = [];

	/// <summary>The trophies the run earned, without its stats, in the order <see cref="Sorted" /> gives.</summary>
	public IReadOnlyList<RunAward> Trophies => Sorted(Awards.Where(award => award.Kind.Tier != TrophyTier.Stats));

	/// <summary>The run's stats, the bests nearly every run has, in the order <see cref="Sorted" /> gives.</summary>
	public IReadOnlyList<RunAward> Stats => Sorted(Awards.Where(award => award.Kind.Tier == TrophyTier.Stats));

	public static LevelRow[] BuildLevels(IReadOnlyList<Level> levels, HuntMedal skipMedal)
	{
		LevelRow[] rows = new LevelRow[levels.Count];

		for (int i = 0; i < levels.Count; i++)
		{
			rows[i] = ToRow(levels[i], i + 1, skipMedal);
		}

		return rows;
	}

	public static RunReportView From(AthCtx ctx)
	{
		return From(ctx, null);
	}

	public static RunReportView From(AthCtx ctx, string playerName)
	{
		if (ctx == null)
		{
			return null;
		}

		RunStatistics stats = new(ctx.Levels);
		TimeSpan spent = ctx.GetTotalLevelPlayDuration();

		return new RunReportView
		{
			Kicker = ctx.Invalid ? "INVALID HUNT" : "HUNT OVER",
			TargetName = ctx.Settings.GoalName,
			Goal = ctx.Settings.Goal,
			SkipMedal = ctx.Settings.SkipMedal,
			Headline = Headlines(ctx),
			PlayerName = Name(playerName),
			History = [],
			AuthorMedals = ctx.AuthorMedals,
			GoldMedals = ctx.GoldMedals,
			Penalties = ctx.Penalties,
			Sections =
			[
				new ReportSection("TIME", TimeRows(ctx, spent)),
				new ReportSection(
					"EFFORT",
					[
						new ReportRow("Levels Played", ctx.Levels.Count.ToString()),
						new ReportRow("Attempts", stats.TotalAttempts.ToString()),
					]
				),
			],
			Levels = BuildLevels(ctx.Levels, ctx.Settings.SkipMedal),
			Awards = RunAwards.Build(ctx),
			Cards = HuntCards.Known(ctx.Cards.Picked),
		};
	}

	public static RunReportView FromRecord(RunRecord record)
	{
		if (record == null)
		{
			return null;
		}

		IReadOnlyList<RunLevelRecord> levels = record.Levels ?? [];

		return new RunReportView
		{
			Kicker = record.EndedAt.ToString("yyyy-MM-dd HH:mm"),
			TargetName = string.IsNullOrWhiteSpace(record.TargetName) ? "Author Time" : record.TargetName,
			Goal = Medal(record.Goal, HuntMedal.Author),
			SkipMedal = Medal(record.SkipMedal, HuntMedal.Gold),
			Headline = GoalHeadline(record.AuthorMedals, Medal(record.Goal, HuntMedal.Author)),
			PlayerName = Name(record.PlayerName),
			History = [],
			AuthorMedals = record.AuthorMedals,
			GoldMedals = record.GoldMedals,
			Penalties = record.Penalties,
			Sections =
			[
				new ReportSection(
					"TIME",
					[
						new ReportRow("Budget", Budget(record.DurationMs)),
						new ReportRow("Driven", TimeSpan.FromMilliseconds(record.DrivenMs).ToFormattedString()),
						new ReportRow(
							"Ended",
							record.RanOutOfTime ? "clock ran out" : "stopped early",
							record.RanOutOfTime ? Color.Style.Skip.Penalty : Color.Style.Text.Muted
						),
					]
				),
				new ReportSection(
					"EFFORT",
					[
						new ReportRow("Levels Played", record.LevelsPlayed.ToString()),
						new ReportRow("Attempts", record.TotalAttempts.ToString()),
						new ReportRow("Gamemode", ModeText(record)),
					]
				),
			],
			Levels = BuildLevels(levels, Medal(record.Goal, HuntMedal.Author), Medal(record.SkipMedal, HuntMedal.Gold)),
			Awards = (record.Awards ?? []).Select(ToAward).ToList(),
			Cards = HuntCards.Known(record.Cards),
		};
	}

	public static RunReportView HistoryOnly(string playerName, IReadOnlyList<RunRecord> history)
	{
		IReadOnlyList<RunRecord> records = history ?? [];

		return new RunReportView
		{
			Kicker = "MATCH HISTORY",
			Headline = HistoryHeadline(records.Count),
			PlayerName = Name(playerName),
			History = BuildHistory(records),
			AuthorMedals = records.Sum(record => record.AuthorMedals),
			GoldMedals = records.Sum(record => record.GoldMedals),
			Penalties = records.Sum(record => record.Penalties),
			Sections = [],
			Levels = [],
		};
	}

	public static Color32 StatusColour(Level level, HuntMedal skipMedal)
	{
		return level.Status switch
		{
			LevelStatus.Target => MedalColours.Of(level.Goal),
			LevelStatus.Second => MedalColours.Of(skipMedal),
			LevelStatus.Free => Color.Style.Skip.Free,
			LevelStatus.Broken => Color.Style.Skip.Broken,
			LevelStatus.Failed => Color.Style.Skip.Penalty,
			_ => Color.Style.Text.Muted,
		};
	}

	/// <summary>Puts other trophies on the report, such as made-up ones to test the recap with.</summary>
	public RunReportView WithAwards(IReadOnlyList<RunAward> awards)
	{
		Awards = awards;

		return this;
	}

	/// <summary>Puts other cards on the report, such as made-up ones to test the recap with.</summary>
	public RunReportView WithCards(IReadOnlyList<PickedCard> cards)
	{
		Cards = cards;

		return this;
	}

	/// <summary>Says on the level the hunt ended on, when nothing else came of it, how the hunt ended.</summary>
	public RunReportView WithEnding(bool ranOutOfTime)
	{
		LevelRow last = Levels.LastOrDefault();

		if (last == null || last.Status != Level.UnknownStatus)
		{
			return this;
		}

		last.ChangeStatus(ranOutOfTime ? "Timeout" : "Ended Early", Color.Style.Status.Missed);

		return this;
	}

	/// <summary>
	///     Puts the hunt's mode, its code and its rules on the report, the rules as a RULES card too. Without settings,
	///     as for a run saved before codes, only the mode.
	/// </summary>
	public RunReportView WithRules(string mode, string ruleCode, bool preset, RunSettings settings)
	{
		Mode = mode;
		RuleCode = ruleCode;
		IsPreset = preset;

		if (settings == null)
		{
			return this;
		}

		Rules = RuleRows.Of(settings).Where(row => row.Value != "-").ToList();
		Sections = [.. Sections, new ReportSection("RULES", Rules)];

		return this;
	}

	private static string Budget(double durationMs)
	{
		return durationMs > 0d ? TimeSpan.FromMilliseconds(durationMs).ToFormattedString() : "No clock";
	}

	private static HistoryRow[] BuildHistory(IReadOnlyList<RunRecord> history)
	{
		if (history == null || history.Count == 0)
		{
			return [];
		}

		HistoryRow[] rows = new HistoryRow[history.Count];

		for (int i = 0; i < history.Count; i++)
		{
			RunRecord record = history[i];

			rows[i] = new HistoryRow(
				record,
				record.EndedAt.ToString("yyyy-MM-dd HH:mm"),
				ModeText(record),
				Medal(record.Goal, HuntMedal.Author),
				record.AuthorMedals,
				record.GoldMedals,
				record.Penalties,
				record.LevelsPlayed.ToString(),
				TimeSpan.FromMilliseconds(record.DrivenMs).ToFormattedString(),
				i == 0,
				TrophiesOf(record)
			);
		}

		return rows;
	}

	private static LevelRow[] BuildLevels(IReadOnlyList<RunLevelRecord> levels, HuntMedal goal, HuntMedal skipMedal)
	{
		LevelRow[] rows = new LevelRow[levels.Count];

		for (int i = 0; i < levels.Count; i++)
		{
			RunLevelRecord level = levels[i];
			bool finished = level.PersonalBest >= 0;
			double target = level.TargetTime > 0 ? level.TargetTime : level.AuthorTime;
			double skip = level.SkipTime > 0 ? level.SkipTime : level.GoldTime;

			rows[i] = new LevelRow(
				i + 1,
				level.Uid,
				level.Name,
				level.Author,
				level.Status,
				StatusColour(level.Status, goal, skipMedal),
				level.Attempts.ToString(),
				TimeSpan.FromMilliseconds(level.DurationMs).ToFormattedString(),
				TimeFormatter.FormatTime(target),
				TimeFormatter.FormatTime(skip),
				finished ? TimeFormatter.FormatTime(level.PersonalBest) : null,
				finished ? TimeFormatter.FormatDelta(level.PersonalBest - target) : null,
				level.Crashes.ToString(),
				level.WheelsLost.ToString(),
				MedalOf(level.Medal)
			) { BrokenReason = level.BrokenReason };
		}

		return rows;
	}

	/// <summary>How many of its goal medal a stored run took: author times as before, any other medal by its name.</summary>
	private static string GoalHeadline(int count, HuntMedal goal)
	{
		if (goal == HuntMedal.Author)
		{
			return count == 1 ? "1 author time" : $"{count} author times";
		}

		return $"{count} {RunSettings.NameOf(goal)}";
	}

	private static string Headlines(AthCtx ctx)
	{
		if (ctx.AuthorMedals == 0)
		{
			return "No author times this hunt";
		}

		return ctx.AuthorMedals == 1 ? "1 author time" : $"{ctx.AuthorMedals} author times";
	}

	private static string HistoryHeadline(int count)
	{
		if (count == 0)
		{
			return "No hunts recorded yet";
		}

		return count == 1 ? "1 hunt on record" : $"{count} hunts on record";
	}

	/// <summary>A trophy saved before a trophy could have several levels kept its one level on its own.</summary>
	private static List<string> LevelUidsOf(RunAwardRecord award)
	{
		if (award.LevelUids != null)
		{
			return award.LevelUids;
		}

		return string.IsNullOrEmpty(award.LevelUid) ? [] : [award.LevelUid];
	}

	private static HuntMedal Medal(string name, HuntMedal fallback)
	{
		return Enum.TryParse(name, out HuntMedal medal) ? medal : fallback;
	}

	/// <summary>A saved medal by its name, or null for none or for a run saved before medals were kept.</summary>
	private static HuntMedal? MedalOf(string name)
	{
		if (!Enum.TryParse(name, out HuntMedal medal))
		{
			return null;
		}

		return medal;
	}

	/// <summary>The run's gamemode, marked when the run is invalid, or was left behind and stopped instead of resumed.</summary>
	private static string ModeText(RunRecord record)
	{
		string gamemode = string.IsNullOrWhiteSpace(record.Gamemode) ? "-" : record.Gamemode;

		if (record.Invalid)
		{
			return $"{gamemode} (invalid)";
		}

		return record.Aborted ? $"{gamemode} (aborted)" : gamemode;
	}

	private static string Name(string playerName)
	{
		return string.IsNullOrWhiteSpace(playerName) ? "Unknown driver" : playerName;
	}

	/// <summary>The rarest tier first, then the ones earned on the most levels, then by name.</summary>
	private static List<RunAward> Sorted(IEnumerable<RunAward> awards)
	{
		return awards.OrderByDescending(award => award.Kind.Tier)
			.ThenByDescending(award => award.LevelUids.Count)
			.ThenBy(award => award.Title)
			.ToList();
	}

	private static Color32 StatusColour(string status, HuntMedal goal, HuntMedal skipMedal)
	{
		return status switch
		{
			"Completed" => MedalColours.Of(goal),
			"Gold-Skipped" or "Incomplete" => MedalColours.Of(skipMedal),
			"Free-Skipped" => Color.Style.Skip.Free,
			"Broken" or "Autobroken" => Color.Style.Skip.Broken,
			"Failed" => Color.Style.Skip.Penalty,
			_ => Color.Style.Text.Muted,
		};
	}

	/// <summary>A run without a clock has no budget and nothing left of it, only the time driven.</summary>
	private static ReportRow[] TimeRows(AthCtx ctx, TimeSpan spent)
	{
		if (!ctx.Settings.Timed)
		{
			return [new ReportRow("Budget", Budget(ctx.Duration)), new ReportRow("Driven", spent.ToFormattedString())];
		}

		return
		[
			new ReportRow("Budget", Budget(ctx.Duration)), new ReportRow("Driven", spent.ToFormattedString()),
			new ReportRow("Left", TimeFormatter.FormatDuration((int)ctx.GetRemainingTime().TotalMilliseconds)),
		];
	}

	private static RunAward ToAward(RunAwardRecord award)
	{
		return new RunAward(
			TrophyCatalog.Named(award.Title, award.Fun),
			award.Value,
			award.Caption,
			award.Detail,
			LevelUidsOf(award),
			RecordColours.FromHex(award.Colour, Color.Style.Text.Default)
		);
	}

	private static LevelRow ToRow(Level level, int index, HuntMedal skipMedal)
	{
		bool finished = level.PersonalBestTime >= 0;
		double delta = level.PersonalBestTime - level.TargetTime;

		return new LevelRow(
			index,
			level.LevelUid,
			level.Name,
			level.Author,
			level.StatusString,
			StatusColour(level, skipMedal),
			UiNumbers.Text(level.Attempt),
			level.GetPlayDuration().ToFormattedString(),
			TimeFormatter.FormatTime(level.TargetTime),
			TimeFormatter.FormatTime(level.SkipTime),
			finished ? TimeFormatter.FormatTime(level.PersonalBestTime) : null,
			finished ? TimeFormatter.FormatDelta(delta) : null,
			UiNumbers.Text(level.Crashes),
			UiNumbers.Text(level.WheelsLost),
			level.BestMedal()
		) { BrokenReason = level.BrokenReason };
	}

	private static List<TrophyKind> TrophiesOf(RunRecord record)
	{
		return (record.Awards ?? []).Select(award => TrophyCatalog.Named(award.Title, award.Fun))
			.Where(kind => kind.Tier != TrophyTier.Stats)
			.OrderByDescending(kind => kind.Tier)
			.ThenBy(kind => kind.Title)
			.ToList();
	}
}
