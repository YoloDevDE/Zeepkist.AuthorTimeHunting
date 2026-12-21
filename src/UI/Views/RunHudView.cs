using System;
using System.Collections.Generic;
using AuthorTimeHunting.Entities;
using AuthorTimeHunting.Gamemodes;
using AuthorTimeHunting.States.Ath;
using AuthorTimeHunting.States.Ath.StateMachine;
using AuthorTimeHunting.Util;
using UnityEngine;

namespace AuthorTimeHunting.UI.Views;

/// <summary>
///     What the run HUD shows, as data. Built from the run once per frame and shared by the bar
///     and its drawer, so they cannot drift apart mid-frame.
/// </summary>
public class RunHudView
{
	/// <summary>What the level fields say while the hunt has no level yet.</summary>
	private const string _placeholder = "-";

	private static int _frame = -1;

	private static AthController _run;
	private static RunHudView _view;

	private RunHudView()
	{
	}

	/// <summary>Whether the hunt has a level under the wheels. Before its first one the HUD shows the start values.</summary>
	public bool HasLevel { get; private set; }

	public bool Paused { get; private set; }

	/// <summary>The clock ran out mid-attempt: the attempt still counts, a respawn ends the run.</summary>
	public bool Overtime { get; private set; }

	/// <summary>The run is over and the hunt only waits for a restart or its end.</summary>
	public bool Over { get; private set; }

	/// <summary>Whether the hour is actually being spent right now, which is what the live dot says.</summary>
	public bool Running { get; private set; }

	/// <summary>What the next skip does, in a word or two: "Free", "-5:00", "Ends run".</summary>
	public string NextSkip { get; private set; }

	/// <summary>Why the next skip costs what it does, which the Skip button shows as a picture beside the price.</summary>
	public SkipKind NextSkipKind { get; private set; }

	public int Attempts { get; private set; }

	/// <summary>How long has been spent on this level so far.</summary>
	public string LevelDuration { get; private set; }

	/// <summary>Whether the run has a clock. Without one, <see cref="TimeLeft" /> is the time played.</summary>
	public bool Timed { get; private set; }

	public string TimeLeft { get; private set; }

	public Color32 TimeColour { get; private set; }

	public IReadOnlyList<TimelineSegment> Timeline { get; private set; } = [];

	/// <summary>How much of the run one minute is, which spaces the timeline's notches.</summary>
	public float Minute { get; private set; }

	public int AuthorMedals { get; private set; }
	public int GoldMedals { get; private set; }
	public int Penalties { get; private set; }

	public string LevelName { get; private set; }

	/// <summary>The name on its own. The bar writes the "by" itself, in a colour of its own.</summary>
	public string Author { get; private set; }

	/// <summary>The time the hunt is after, and its name: "Author Time", "World Record".</summary>
	public string TargetTime { get; private set; }

	public string TargetName { get; private set; }

	/// <summary>The medal one below the target, which earns the free skip: gold in an author hunt.</summary>
	public string SkipTime { get; private set; }

	public string SkipName { get; private set; }

	public HuntMedal Goal { get; private set; } = HuntMedal.Author;

	public HuntMedal SkipMedal { get; private set; } = HuntMedal.Gold;

	/// <summary>The day the level went up on the workshop, or null when the backend never said.</summary>
	public string Released { get; private set; }

	/// <summary>Whether the gold time is already in the bag, which is what stops it being a target.</summary>
	public bool SkipOwned { get; private set; }

	public bool TargetOwned { get; private set; }


	public Color32 SkipCostColour { get; private set; }

	public RunWarning Warning { get; private set; }

	public static RunHudView ForFrame(AthController run)
	{
		if (_frame == Time.frameCount && ReferenceEquals(_run, run))
		{
			return _view;
		}

		_view = From(run);
		_frame = Time.frameCount;
		_run = run;

		return _view;
	}

	public static void Clear()
	{
		_frame = -1;
		_run = null;
		_view = null;
	}

	private static RunHudView From(AthController run)
	{
		AthCtx ctx = run?.Ctx;

		if (ctx == null)
		{
			return null;
		}

		Level level = ctx.CurrentLevel;

		if (level == null)
		{
			return Waiting(ctx);
		}

		bool paused = ctx.IsPaused;
		double clock = ctx.GetClockTime().TotalMilliseconds - Unsettled(ctx, level);
		double budget = ctx.GetBudget() - level.TimeBonusMs;

		bool running = !paused && level.IsTiming;

		Color32 timeColour = TimeLeftColour(ctx, running);
		SkipKind skip = NextSkipKindOf(ctx);

		return new RunHudView
		{
			HasLevel = true,
			Paused = paused,
			Overtime = ctx.Overtime,
			Over = ctx.IsOver,
			Running = running,
			Timed = ctx.Settings.Timed,
			TimeLeft = TimeFormatter.FormatDuration((int)Math.Max(0d, clock)),
			TimeColour = timeColour,
			Timeline = BuildTimeline(ctx, budget, timeColour),
			Minute = MinuteOf(budget),
			AuthorMedals = ctx.AuthorMedals - UnsettledCount(ctx, level, LevelStatus.Target),
			GoldMedals = ctx.GoldMedals - UnsettledCount(ctx, level, LevelStatus.Second),
			Penalties = ctx.Penalties - UnsettledCount(ctx, level, LevelStatus.Failed),
			NextSkip = NextSkipLabel(ctx, skip),
			NextSkipKind = skip,
			SkipCostColour = SkipTypeColour(skip),
			Warning = WarningOf(ctx),
			Attempts = level.Attempt,
			LevelDuration = TimeFormatter.FormatDuration((int)level.GetPlayDuration().TotalMilliseconds),
			LevelName = level.Name,
			Author = level.Author,
			TargetTime = TimeFormatter.FormatTime(level.TargetTime),
			TargetName = ctx.Settings.GoalName,
			SkipTime = TimeFormatter.FormatTime(level.SkipTime),
			SkipName = ctx.Settings.SkipName,
			Goal = ctx.Settings.Goal,
			SkipMedal = ctx.Settings.SkipMedal,
			Released = ReleasedOf(run, level),
			SkipOwned = level.SecondAcquired,
			TargetOwned = level.TargetAcquired
		};
	}

	private static string ReleasedOf(AthController run, Level level)
	{
		DateTime? created = run.RandomLevels.Drawn(level.LevelUid)?.CreatedAt;

		return created?.ToString("yyyy-MM-dd");
	}

	/// <summary>The run before its first level: the whole hour left, nothing won, nothing to skip.</summary>
	private static RunHudView Waiting(AthCtx ctx)
	{
		return new RunHudView
		{
			Timed = ctx.Settings.Timed,
			TimeLeft = TimeFormatter.FormatDuration((int)Math.Max(0d, ctx.GetClockTime().TotalMilliseconds)),
			TimeColour = Color.Style.Text.Muted,
			Minute = MinuteOf(ctx.GetBudget()),
			NextSkip = _placeholder,
			SkipCostColour = Color.Style.Text.Muted,
			LevelDuration = _placeholder,
			LevelName = _placeholder,
			Author = _placeholder,
			TargetTime = _placeholder,
			TargetName = ctx.Settings.GoalName,
			SkipTime = _placeholder,
			SkipName = ctx.Settings.SkipName,
			Goal = ctx.Settings.Goal,
			SkipMedal = ctx.Settings.SkipMedal
		};
	}

	/// <summary>
	///     What the level being driven did to the clock, which the HUD holds back until the Level Summary has counted
	///     it in. Once the run is over, nothing is held back.
	/// </summary>
	private static double Unsettled(AthCtx ctx, Level level)
	{
		return ctx.IsOver ? 0d : ctx.GetTimeChange(level);
	}

	/// <summary>
	///     1 when the level being driven counts as <paramref name="status" />, which the HUD holds back until the Level
	///     Summary has counted it in.
	/// </summary>
	private static int UnsettledCount(AthCtx ctx, Level level, LevelStatus status)
	{
		return !ctx.IsOver && level.Status == status ? 1 : 0;
	}

	/// <summary>
	///     The clock so far, one segment per level in play order, each penalty right behind the level that cost it.
	///     Broken levels get nothing, because their time is refunded. The whole bar is the budget, time bonuses included.
	/// </summary>
	private static IReadOnlyList<TimelineSegment> BuildTimeline(AthCtx ctx, double budget, Color32 liveColour)
	{
		if (ctx.Duration <= 0)
		{
			return [];
		}

		List<TimelineSegment> segments = [];

		foreach (Level level in ctx.Levels)
		{
			AddLevel(segments, ctx, budget, level, liveColour);
		}

		return segments;
	}

	/// <summary>
	///     A penalty sits where it was taken, so the levels after it never slide over it. The level being driven keeps
	///     its time and shows no penalty until the Level Summary has counted it in.
	/// </summary>
	private static void AddLevel(List<TimelineSegment> segments, AthCtx ctx, double budget, Level level,
		Color32 liveColour)
	{
		bool current = ReferenceEquals(level, ctx.CurrentLevel) && !ctx.IsOver;
		double played = level.LevelBroken && !current ? 0d : level.GetPlayDuration().TotalMilliseconds;

		Add(segments, budget, played, SegmentColour(level, ctx.CurrentLevel, liveColour));

		if (level.Status != LevelStatus.Failed || current)
		{
			return;
		}

		Add(segments, budget, ctx.PenaltyTimeInMilliseconds, Color.Style.Status.Danger);
	}

	private static float MinuteOf(double budget)
	{
		return budget <= 0d ? 0f : (float)(60000d / budget);
	}

	private static void Add(List<TimelineSegment> segments, double budget, double milliseconds, Color32 colour)
	{
		if (milliseconds <= 0d)
		{
			return;
		}

		segments.Add(new TimelineSegment(Mathf.Clamp01((float)(milliseconds / budget)), colour));
	}

	/// <summary>
	///     What a level was worth, except for the one being driven - that one is still worth
	///     whatever the clock says, so it carries the clock's own colour and reddens with it.
	/// </summary>
	private static Color32 SegmentColour(Level level, Level current, Color32 liveColour)
	{
		if (ReferenceEquals(level, current))
		{
			return liveColour;
		}

		return level.Status switch
		{
			LevelStatus.Target => Color.Zeepkist.Medal.Author,
			LevelStatus.Second => Color.Zeepkist.Medal.Gold,
			LevelStatus.Free => Color.Style.Status.FreeSkip,
			LevelStatus.Failed => Color.Style.Status.Penalty,
			_ => Color.Style.Text.Muted
		};
	}

	private static Color32 TimeLeftColour(AthCtx ctx, bool running)
	{
		if (ctx.IsOver || ctx.Overtime)
		{
			return Color.Style.Status.Danger;
		}

		if (!running)
		{
			return Color.Style.Text.Muted;
		}

		if (ctx.IsTimeRunningLow)
		{
			return Color.Style.Status.Danger;
		}

		return ctx.IsTimeAfterSkipRunningLow ? Color.Style.Status.Warning : Color.Style.Status.Good;
	}

	/// <summary>How close the run is to its end, the first reason that holds. A run that is over warns of nothing.</summary>
	private static RunWarning WarningOf(AthCtx ctx)
	{
		if (ctx.IsOver)
		{
			return RunWarning.None;
		}

		if (ctx.Overtime)
		{
			return RunWarning.Overtime;
		}

		if (ctx.IsInFinalSeconds)
		{
			return RunWarning.FinalSeconds;
		}

		if (ctx.IsTimeRunningLow)
		{
			return RunWarning.EndsRun;
		}

		return ctx.IsTimeAfterSkipRunningLow ? RunWarning.ShortTime : RunWarning.None;
	}

	/// <summary>Why skipping this level right now would cost what it does, the first reason that holds.</summary>
	private static SkipKind NextSkipKindOf(AthCtx ctx)
	{
		if (ctx.Overtime || ctx.IsOver)
		{
			return SkipKind.EndsRun;
		}

		if (ctx.CurrentLevel.TargetAcquired)
		{
			return SkipKind.Author;
		}

		if (ctx.CurrentLevel.SecondAcquired)
		{
			return SkipKind.Gold;
		}

		if (!ctx.Settings.Timed || ctx.AvaiableFreeSkips > 0)
		{
			return SkipKind.FreeSkip;
		}

		return ctx.IsTimeRunningLow ? SkipKind.EndsRun : SkipKind.Penalty;
	}

	/// <summary>What skipping this level right now would do. Why it is free, the button shows as a picture.</summary>
	private static string NextSkipLabel(AthCtx ctx, SkipKind skip)
	{
		return skip switch
		{
			SkipKind.Penalty => "-" + TimeFormatter.FormatDuration(ctx.PenaltyTimeInMilliseconds),
			SkipKind.EndsRun => ctx.IsOver ? "Run over" : "Ends run",
			_ => "Free"
		};
	}

	private static Color32 SkipTypeColour(SkipKind skip)
	{
		return skip switch
		{
			SkipKind.Author => Color.Zeepkist.Medal.AuthorText,
			SkipKind.Gold => Color.Zeepkist.Medal.Gold,
			SkipKind.FreeSkip => Color.Style.Status.FreeSkip,
			SkipKind.EndsRun => Color.Style.Status.Alert,
			_ => Color.Style.Status.Bad
		};
	}
}
