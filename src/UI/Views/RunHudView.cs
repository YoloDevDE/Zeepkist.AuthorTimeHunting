using System;
using System.Collections.Generic;
using AuthorTimeHunting.Entities;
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
	private static int _frame = -1;

	private static AthController _run;
	private static RunHudView _view;

	private RunHudView()
	{
	}

	public bool Paused { get; private set; }

	/// <summary>Whether the hour is actually being spent right now, which is what the live dot says.</summary>
	public bool Running { get; private set; }

	/// <summary>What the next skip does, in a word or two: "Free", "Free (gold)", "-5:00", "Ends run".</summary>
	public string NextSkip { get; private set; }

	public int Attempts { get; private set; }

	/// <summary>How long has been spent on this level so far.</summary>
	public string LevelDuration { get; private set; }

	public string TimeLeft { get; private set; }

	public Color32 TimeColour { get; private set; }

	public IReadOnlyList<TimelineSegment> Timeline { get; private set; } = [];

	public int AuthorMedals { get; private set; }
	public int GoldMedals { get; private set; }
	public int Penalties { get; private set; }

	public string LevelName { get; private set; }

	/// <summary>The name on its own. The bar writes the "by" itself, in a colour of its own.</summary>
	public string Author { get; private set; }

	public string AuthorTime { get; private set; }
	public string GoldTime { get; private set; }

	/// <summary>Whether the gold time is already in the bag, which is what stops it being a target.</summary>
	public bool GoldOwned { get; private set; }


	public Color32 SkipCostColour { get; private set; }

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
		Level level = ctx?.CurrentLevel;

		if (level == null)
		{
			return null;
		}

		bool paused = ctx.IsPaused;
		double remaining = ctx.GetRemainingTime().TotalMilliseconds;

		bool running = !paused && level.IsTiming;

		Color32 timeColour = TimeLeftColour(ctx, running);

		return new RunHudView
		{
			Paused = paused,
			Running = running,
			TimeLeft = TimeFormatter.FormatDuration((int)Math.Max(0d, remaining)),
			TimeColour = timeColour,
			Timeline = BuildTimeline(ctx, timeColour),
			AuthorMedals = ctx.AuthorMedals,
			GoldMedals = ctx.GoldMedals,
			Penalties = ctx.Penalties,
			NextSkip = NextSkipLabel(ctx),
			SkipCostColour = SkipTypeColour(ctx),
			Attempts = level.Attempt,
			LevelDuration = TimeFormatter.FormatDuration((int)level.GetPlayDuration().TotalMilliseconds),
			LevelName = level.Name,
			Author = level.Author,
			AuthorTime = TimeFormatter.FormatTime(level.AuthorTime),
			GoldTime = TimeFormatter.FormatTime(level.GoldTime),
			GoldOwned = level.GoldMedalAcquired
		};
	}

	/// <summary>
	///     The hour so far, one segment per level in play order, with the penalties on the end.
	///     Broken levels get nothing, because their time is refunded.
	/// </summary>
	private static IReadOnlyList<TimelineSegment> BuildTimeline(AthCtx ctx, Color32 liveColour)
	{
		if (ctx.Duration <= 0)
		{
			return [];
		}

		List<TimelineSegment> segments = [];

		foreach (Level level in ctx.Levels)
		{
			Add(segments, ctx.Duration, level.LevelBroken ? 0d : level.GetPlayDuration().TotalMilliseconds,
				SegmentColour(level, ctx.CurrentLevel, liveColour));
		}

		Add(segments, ctx.Duration, ctx.GetAccumulatedPenaltyTime(), Color.Style.Status.Danger);

		return segments;
	}

	private static void Add(List<TimelineSegment> segments, int duration, double milliseconds, Color32 colour)
	{
		if (milliseconds <= 0d)
		{
			return;
		}

		segments.Add(new TimelineSegment(Mathf.Clamp01((float)(milliseconds / duration)), colour));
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
			LevelStatus.Author => Color.Zeepkist.Medal.Author,
			LevelStatus.Gold => Color.Zeepkist.Medal.Gold,
			LevelStatus.Free => Color.Style.Status.FreeSkip,
			LevelStatus.Failed => Color.Style.Status.Penalty,
			_ => Color.Style.Text.Muted
		};
	}

	private static Color32 TimeLeftColour(AthCtx ctx, bool running)
	{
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

	/// <summary>What skipping this level right now would do. The free skips left are shown beside it as slots.</summary>
	private static string NextSkipLabel(AthCtx ctx)
	{
		if (ctx.CurrentLevel.AuthorTimeAcquired)
		{
			return "Free (AT)";
		}

		if (ctx.CurrentLevel.GoldMedalAcquired)
		{
			return "Free (gold)";
		}

		if (ctx.AvaiableFreeSkips > 0)
		{
			return "Free";
		}

		if (ctx.IsTimeRunningLow)
		{
			return "Ends run";
		}

		return "-" + TimeFormatter.FormatDuration(ctx.PenaltyTimeInMilliseconds);
	}

	private static Color32 SkipTypeColour(AthCtx ctx)
	{
		if (ctx.CurrentLevel.AuthorTimeAcquired)
		{
			return Color.Zeepkist.Medal.AuthorText;
		}

		if (ctx.CurrentLevel.GoldMedalAcquired)
		{
			return Color.Zeepkist.Medal.Gold;
		}

		if (ctx.AvaiableFreeSkips > 0)
		{
			return Color.Style.Status.FreeSkip;
		}

		return ctx.IsTimeRunningLow ? Color.Style.Status.Alert : Color.Style.Status.Bad;
	}
}
