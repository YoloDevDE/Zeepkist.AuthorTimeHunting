using System;
using System.Collections.Generic;
using System.Linq;
using AuthorTimeHunting.Community;
using AuthorTimeHunting.Entities;
using AuthorTimeHunting.Gamemodes;
using AuthorTimeHunting.History;
using AuthorTimeHunting.States.Ath;
using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.Util;
using UnityEngine;

namespace AuthorTimeHunting.Recap;

/// <summary>
///     What the level that just ended came to, plus the run so far, as data.
///     A snapshot: the moment the next level is drawn, AthCtx.CurrentLevel becomes a different
///     level, and this is read across exactly that boundary.
/// </summary>
public class LevelSummaryView
{
	private LevelSummaryView()
	{
	}

	public string Name { get; private set; }

	/// <summary>The code of the hunt's rules, or null while it is not known.</summary>
	public string RuleCode { get; private set; }

	/// <summary>The name the player saved these rules under, or null when they did not.</summary>
	public string SavedName { get; private set; }

	/// <summary>What <see cref="LevelThumbnails" /> needs to find the picture.</summary>
	public string Uid { get; private set; }

	public string ByAuthor { get; private set; }

	public LevelStatus Status { get; private set; }

	/// <summary>How the level ended, in capitals: "SUCCESS", "SILVER SKIP", "BROKEN"; null while it is unknown.</summary>
	public string Verdict { get; private set; }

	/// <summary>Why the level counts as broken, or null.</summary>
	public string BrokenReason { get; private set; }

	public string Best { get; private set; }

	/// <summary>"Author Time beaten by" or "World Record missed by", whichever the best run did.</summary>
	public string TargetDeltaLabel { get; private set; }

	public string TargetDelta { get; private set; }

	public Color32 TargetDeltaColour { get; private set; }

	public Color32 StatusColour { get; private set; }

	/// <summary>The time the hunt is after, and its name: "Author Time", "World Record".</summary>
	public string TargetTime { get; private set; }

	public string TargetName { get; private set; }

	public HuntMedal Goal { get; private set; }

	public HuntMedal SkipMedal { get; private set; }

	/// <summary>Whether a medal under the target skips for free. Without one, only the target is shown.</summary>
	public bool HasSkipMedal => SkipMedal != Goal;

	public string Attempts { get; private set; }
	public string Crashes { get; private set; }
	public string TimeHere { get; private set; }

	/// <summary>Every level of the run, newest first, like a stack each level is laid on top of.</summary>
	public IReadOnlyList<LevelRow> Levels { get; private set; }

	/// <summary>How the whole lobby did on the level, or null in singleplayer and for a player alone in the lobby.</summary>
	public LobbyLevelView Lobby { get; private set; }

	public int AuthorMedals { get; private set; }
	public int GoldMedals { get; private set; }
	public int Penalties { get; private set; }

	/// <summary>The counts before this level was added to them, so the screen can roll each one over.</summary>
	public int AuthorMedalsBefore { get; private set; }

	public int GoldMedalsBefore { get; private set; }

	public int PenaltiesBefore { get; private set; }

	/// <summary>The free skips left, this level's counted, or null in a hunt that never had any.</summary>
	public int? FreeSkips { get; private set; }

	public int FreeSkipsBefore { get; private set; }

	/// <summary>How many the hunt started with.</summary>
	public int AllFreeSkips { get; private set; }

	/// <summary>
	///     The run's time left in milliseconds, this level's change to it already counted. Without a clock, the
	///     time played.
	/// </summary>
	public double TimeLeftMs { get; private set; }

	/// <summary>What this level did to the time left: a refund, a time bonus, minus a penalty skip, else 0.</summary>
	public double TimeChangeMs { get; private set; }

	/// <summary>What penalty skips cost the hunt so far, this level's counted, or null when skips cost nothing.</summary>
	public double? TimeLostMs { get; private set; }

	/// <summary>What time gains put back on the clock so far, this level's counted, or null without a time gain.</summary>
	public double? TimeGainedMs { get; private set; }

	/// <summary>What this level added to the two. A broken level's refund is neither.</summary>
	public double LostHereMs => Math.Max(0d, -TimeChangeMs);

	public double GainedHereMs => Status == LevelStatus.Broken ? 0d : Math.Max(0d, TimeChangeMs);

	public static LevelSummaryView From(AthCtx ctx, string ruleCode)
	{
		Level level = ctx?.CurrentLevel;

		if (level == null)
		{
			return null;
		}

		LevelStatus status = level.Status;

		LevelSummaryView view = new()
		{
			Name = level.Name,
			RuleCode = ruleCode,
			SavedName = Plugin.Instance.Services.SavedGamemodes.NameOf(ruleCode),
			Uid = level.LevelUid,
			ByAuthor = $"by {level.Author}",
			Status = status,
			Verdict = VerdictOf(level.StatusString),
			BrokenReason = level.BrokenReason,
			StatusColour = RunReportView.StatusColour(level, ctx.Settings.SkipMedal),
			TargetTime = TimeFormatter.FormatTime(level.TargetTime),
			TargetName = ctx.LevelRules.GoalName,
			Goal = ctx.LevelRules.Goal,
			SkipMedal = ctx.LevelRules.SkipMedal,
			Attempts = ctx.LevelRules.AttemptsText(level.Attempt),
			Crashes = UiNumbers.Text(level.Crashes),
			TimeHere = level.GetPlayDuration().ToFormattedString(),
			Levels = NewestFirst(ctx.Levels, ctx.Settings.SkipMedal),
			AuthorMedals = ctx.AuthorMedals,
			GoldMedals = ctx.GoldMedals,
			Penalties = ctx.Penalties,
			AuthorMedalsBefore = ctx.AuthorMedals - (status == LevelStatus.Target ? 1 : 0),
			GoldMedalsBefore = ctx.GoldMedals - (status == LevelStatus.Second ? 1 : 0),
			PenaltiesBefore = ctx.Penalties - (status == LevelStatus.Failed ? 1 : 0),
			FreeSkips = ctx.FreeSkipsLeft,
			FreeSkipsBefore = ctx.AvaiableFreeSkips + (status == LevelStatus.Free ? 1 : 0),
			AllFreeSkips = ctx.Settings.FreeSkips,
			TimeLeftMs = ctx.GetClockTime().TotalMilliseconds,
			TimeChangeMs = ctx.GetTimeChange(level),
			TimeLostMs = ctx.Settings.SkipsCost ? ctx.GetAccumulatedPenaltyTime() : null,
			TimeGainedMs = ctx.Settings.Timed && ctx.Settings.TargetBonusMs > 0 ? ctx.GetAccumulatedTimeBonus() : null,
		};

		if (level.PersonalBestTime < 0)
		{
			return view;
		}

		double delta = level.PersonalBestTime - level.TargetTime;
		bool beaten = delta <= 0d;

		view.Best = TimeFormatter.FormatTime(level.PersonalBestTime);

		if (level.TargetTime >= TimeFormatter.NoLimit)
		{
			return view;
		}

		view.TargetDeltaLabel = ctx.LevelRules.GoalName + (beaten ? " beaten by" : " missed by");
		view.TargetDelta = TimeFormatter.FormatDelta(delta);
		view.TargetDeltaColour = beaten ? Color.Style.Split.Good : Color.Style.Split.Bad;

		return view;
	}

	/// <summary>
	///     A player's level in a Community Medal Hunt: their own level, under the team's medals, golds and penalties
	///     and the hunt's clock as its server message has them, and the counts from before the level:
	///     <paramref name="gainedBefore" /> is null where the host does not say what time gains gave. Without a message, the player's
	///     own run.
	/// </summary>
	public static LevelSummaryView FromCommunity(
		AthCtx ctx,
		CommunityMessage message,
		TimeSpan clock,
		int penaltiesBefore,
		int freeSkipsBefore,
		double? gainedBefore
	)
	{
		LevelSummaryView view = From(ctx, message?.RuleCode);

		if (view == null || message == null)
		{
			return view;
		}

		bool penalized = ctx.CurrentLevel.LobbySkip == LevelStatus.Failed;

		view.AuthorMedals = message.TeamScore;
		view.AuthorMedalsBefore = message.TeamScore - (ctx.CurrentLevel.TakenByTeam ? 1 : 0);
		view.GoldMedals = message.Golds;
		view.GoldMedalsBefore = message.Golds;
		view.Penalties = penaltiesBefore + (penalized ? 1 : 0);
		view.PenaltiesBefore = penaltiesBefore;
		view.FreeSkips = ctx.Settings.FreeSkips > 0 ? message.FreeSkips : null;
		view.FreeSkipsBefore = freeSkipsBefore;
		view.AllFreeSkips = ctx.Settings.FreeSkips;
		view.TimeLeftMs = clock.TotalMilliseconds;
		view.TimeChangeMs = penalized ? -ctx.PenaltyOf(ctx.CurrentLevel) : 0d;
		view.CountTeamTime(message, penalized && message.Penalties == penaltiesBefore);
		view.TimeChangeMs += view.Status == LevelStatus.Broken ? 0d : view.TimeGainedMs - gainedBefore ?? 0d;

		return view;
	}

	/// <summary>
	///     A level of a run looked back on, as the summary's card shows it: what it was and how it went, without the
	///     run's counts around it.
	/// </summary>
	public static LevelSummaryView FromRow(LevelRow row, RunReportView report)
	{
		LevelStatus status = StatusOf(row.Status);
		LevelSummaryView view = new()
		{
			Name = row.Name,
			Uid = row.Uid,
			ByAuthor = row.ByAuthor,
			Status = status,
			Verdict = VerdictOf(row.Status),
			BrokenReason = row.BrokenReason,
			StatusColour = row.StatusColour,
			TargetTime = row.TargetTime,
			TargetName = report.TargetName,
			Goal = report.Goal,
			SkipMedal = report.SkipMedal,
			Attempts = row.Attempts,
			Crashes = row.Crashes,
			TimeHere = row.Duration,
		};

		if (row.PersonalBest == null)
		{
			return view;
		}

		bool beaten = row.TargetDelta.StartsWith("-");

		view.Best = row.PersonalBest;
		view.TargetDeltaLabel = report.TargetName + (beaten ? " beaten by" : " missed by");
		view.TargetDelta = row.TargetDelta;
		view.TargetDeltaColour = beaten ? Color.Style.Split.Good : Color.Style.Split.Bad;

		return view;
	}

	/// <summary>What time gains gave the hunt by now, or null when its host does not say.</summary>
	public static double? GainedBy(CommunityMessage message)
	{
		return message.Progress?.ClockChangeMs + message.LostMs;
	}

	/// <summary>The same summary with the lobby in front, unless the player is alone in it.</summary>
	public LevelSummaryView WithLobby(LobbyLevelView lobby)
	{
		Lobby = lobby.Rows.Count > 1 ? lobby : null;

		return this;
	}

	private static LevelRow[] NewestFirst(IReadOnlyList<Level> levels, HuntMedal skipMedal)
	{
		if (levels == null || levels.Count == 0)
		{
			return [];
		}

		List<Level> newest = levels.Reverse().ToList();
		LevelRow[] rows = RunReportView.BuildLevels(newest, skipMedal);

		for (int i = 0; i < rows.Length; i++)
		{
			rows[i] = rows[i].Renumbered(levels.Count - i);
		}

		return rows;
	}

	/// <summary>How a stored level ended, from the word the history keeps for it.</summary>
	private static LevelStatus StatusOf(string status)
	{
		return status switch
		{
			"Completed" => LevelStatus.Target,
			"Gold-Skipped" or "Incomplete" => LevelStatus.Second,
			"Free-Skipped" => LevelStatus.Free,
			"Broken" or "Autobroken" => LevelStatus.Broken,
			"Failed" => LevelStatus.Failed,
			_ => LevelStatus.Unknown,
		};
	}

	private static string VerdictOf(string status)
	{
		return StatusOf(status) switch
		{
			LevelStatus.Target => "SUCCESS",
			LevelStatus.Second => "CONSOLATION SKIP",
			LevelStatus.Free => "FREE SKIP",
			LevelStatus.Failed => "FAILED",
			LevelStatus.Broken => status.ToUpperInvariant(),
			_ => null,
		};
	}

	/// <summary>
	///     The team's time lost and gained in place of the player's own. While the message is <paramref name="behind" />,
	///     this level's penalty is not in it yet. A host whose ATH does not send them leaves both out.
	/// </summary>
	private void CountTeamTime(CommunityMessage message, bool behind)
	{
		double? lost = message.LostMs;

		TimeGainedMs = TimeGainedMs == null ? null : GainedBy(message);
		TimeLostMs = TimeLostMs == null ? null : lost + (behind ? LostHereMs : 0d);
	}
}
