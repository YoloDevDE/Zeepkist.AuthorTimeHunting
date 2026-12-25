using System;
using System.Collections.Generic;
using AuthorTimeHunting.Entities;
using AuthorTimeHunting.Gamemodes;
using AuthorTimeHunting.States.Ath;
using AuthorTimeHunting.States.Community;
using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.Util;
using UnityEngine;

namespace AuthorTimeHunting.UI.Views;

/// <summary>
///     What the level that just ended came to, plus the run so far, as data.
///     A snapshot: the moment the next level is drawn, AthCtx.CurrentLevel becomes a different
///     level, and this is read across exactly that boundary.
/// </summary>
public class LevelSummaryView
{
	private const int _recentLevels = 8;

	private LevelSummaryView()
	{
	}

	public string Name { get; private set; }

	/// <summary>What <see cref="LevelThumbnails" /> needs to find the picture.</summary>
	public string Uid { get; private set; }

	public string ByAuthor { get; private set; }

	public LevelStatus Status { get; private set; }

	/// <summary>How the level ended, in capitals: "SUCCESS", "SILVER SKIP", "BROKEN"; null while it is unknown.</summary>
	public string Verdict { get; private set; }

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

	public string Attempts { get; private set; }
	public string Crashes { get; private set; }
	public string TimeHere { get; private set; }

	/// <summary>The last levels of the run, newest first, like a stack each level is laid on top of.</summary>
	public IReadOnlyList<LevelRow> Recent { get; private set; }

	public int AuthorMedals { get; private set; }
	public int GoldMedals { get; private set; }
	public int Penalties { get; private set; }

	/// <summary>The counts before this level was added to them, so the screen can roll each one over.</summary>
	public int AuthorMedalsBefore { get; private set; }

	public int GoldMedalsBefore { get; private set; }

	public int PenaltiesBefore { get; private set; }

	/// <summary>
	///     The run's time left in milliseconds, this level's change to it already counted. Without a clock, the
	///     time played.
	/// </summary>
	public double TimeLeftMs { get; private set; }

	/// <summary>What this level did to the time left: a refund, a time bonus, minus a penalty skip, else 0.</summary>
	public double TimeChangeMs { get; private set; }

	/// <summary>
	///     A player's level in a Community Medal Hunt: their own level, under the team's medals, golds and penalties
	///     and the hunt's clock as its server message has them. Without a message, the player's own run.
	/// </summary>
	public static LevelSummaryView FromCommunity(AthCtx ctx, CommunityMessage message, TimeSpan clock)
	{
		LevelSummaryView view = From(ctx);

		if (view == null || message == null)
		{
			return view;
		}

		view.AuthorMedals = message.TeamScore;
		view.AuthorMedalsBefore = message.TeamScore - (ctx.CurrentLevel.TakenByTeam ? 1 : 0);
		view.GoldMedals = message.Golds;
		view.GoldMedalsBefore = message.Golds;
		view.Penalties = message.Penalties;
		view.PenaltiesBefore = message.Penalties;
		view.TimeLeftMs = clock.TotalMilliseconds;
		view.TimeChangeMs = 0d;

		return view;
	}

	public static LevelSummaryView From(AthCtx ctx)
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
			Uid = level.LevelUid,
			ByAuthor = $"by {level.Author}",
			Status = status,
			Verdict = VerdictOf(status, ctx.Settings),
			StatusColour = RunReportView.StatusColour(level),
			TargetTime = TimeFormatter.FormatTime(level.TargetTime),
			TargetName = ctx.Settings.GoalName,
			Goal = ctx.Settings.Goal,
			SkipMedal = ctx.Settings.SkipMedal,
			Attempts = UiNumbers.Text(level.Attempt),
			Crashes = UiNumbers.Text(level.Crashes),
			TimeHere = level.GetPlayDuration().ToFormattedString(),
			Recent = Tail(ctx.Levels),
			AuthorMedals = ctx.AuthorMedals,
			GoldMedals = ctx.GoldMedals,
			Penalties = ctx.Penalties,
			AuthorMedalsBefore = ctx.AuthorMedals - (status == LevelStatus.Target ? 1 : 0),
			GoldMedalsBefore = ctx.GoldMedals - (status == LevelStatus.Second ? 1 : 0),
			PenaltiesBefore = ctx.Penalties - (status == LevelStatus.Failed ? 1 : 0),
			TimeLeftMs = ctx.GetClockTime().TotalMilliseconds,
			TimeChangeMs = ctx.GetTimeChange(level)
		};

		if (level.PersonalBestTime < 0)
		{
			return view;
		}

		double delta = level.PersonalBestTime - level.TargetTime;
		bool beaten = delta <= 0d;

		view.Best = TimeFormatter.FormatTime(level.PersonalBestTime);
		view.TargetDeltaLabel = ctx.Settings.GoalName + (beaten ? " beaten by" : " missed by");
		view.TargetDelta = TimeFormatter.FormatDelta(delta);
		view.TargetDeltaColour = beaten ? Color.Style.Status.Positive : Color.Style.Status.Missed;

		return view;
	}

	/// <summary>A skip is named after the medal that earned it, since that is not always gold.</summary>
	private static string VerdictOf(LevelStatus status, RunSettings settings)
	{
		return status switch
		{
			LevelStatus.Target => "SUCCESS",
			LevelStatus.Second => settings.SkipName.ToUpperInvariant() + " SKIP",
			LevelStatus.Free => "FREE SKIP",
			LevelStatus.Failed => "FAILED",
			LevelStatus.Broken => "BROKEN",
			_ => null
		};
	}

	private static LevelRow[] Tail(IReadOnlyList<Level> levels)
	{
		if (levels == null || levels.Count == 0)
		{
			return [];
		}

		int first = Math.Max(0, levels.Count - _recentLevels);
		List<Level> recent = new(levels.Count - first);

		for (int i = levels.Count - 1; i >= first; i--)
		{
			recent.Add(levels[i]);
		}

		LevelRow[] rows = RunReportView.BuildLevels(recent);

		for (int i = 0; i < rows.Length; i++)
		{
			rows[i] = rows[i].Renumbered(levels.Count - i);
		}

		return rows;
	}
}
