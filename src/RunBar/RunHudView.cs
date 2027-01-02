using System;
using System.Collections.Generic;
using AuthorTimeHunting.Community;
using AuthorTimeHunting.Entities;
using AuthorTimeHunting.Gamemodes;
using AuthorTimeHunting.Menu;
using AuthorTimeHunting.Service;
using AuthorTimeHunting.States;
using AuthorTimeHunting.States.Ath;
using AuthorTimeHunting.States.Ath.StateMachine;
using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.Util;
using UnityEngine;

namespace AuthorTimeHunting.RunBar;

/// <summary>
///     What the run HUD shows, as data. Built from the run once per frame and shared by the bar
///     and its drawer, so they cannot drift apart mid-frame.
/// </summary>
public class RunHudView
{
	/// <summary>What the level fields say while the hunt has no level yet.</summary>
	private const string _placeholder = "-";

	/// <summary>The last seconds of a Community Hunt's clock, which warn like a singleplayer run's.</summary>
	private const double _finalSeconds = 10d;

	/// <summary>The last minute of a Community Hunt's clock, which turns it red.</summary>
	private const double _lowSeconds = 60d;

	private const int _secondMs = 1000;

	private const int _minuteMs = 60000;

	private static int _frame = -1;

	private static IHuntRun _run;
	private static RunHudView _view;

	private RunHudView()
	{
	}

	/// <summary>The code of the hunt's rules, or null while a guest does not know it.</summary>
	public string RuleCode { get; private set; }

	/// <summary>Whether the hunt has a level under the wheels. Before its first one the HUD shows the start values.</summary>
	public bool HasLevel { get; private set; }

	public bool Paused { get; private set; }

	/// <summary>Whether this player may act on the hunt: always in singleplayer, only the host in a Community Hunt.</summary>
	public bool Controls { get; private set; }

	/// <summary>Whether a skip is only a vote: a guest's always, the host's where the rules say so.</summary>
	public bool Votes { get; private set; }

	/// <summary>Whether the rules hold the player's skip off right now, as in a snipe window.</summary>
	public bool SkipClosed { get; private set; }

	/// <summary>Whether the hunt can start over. A duel only can while it is on.</summary>
	public bool CanRestart { get; private set; }

	/// <summary>Whether the hunt is a duel still open, so the opponent has a say in its controls.</summary>
	public bool InDuel { get; private set; }

	/// <summary>The word on the button that ends the hunt.</summary>
	public string StopLabel
	{
		get
		{
			if (InDuel)
			{
				return "End Duel";
			}

			return Over ? "End" : "Stop";
		}
	}

	public string SkipLabel => Votes ? "Vote Skip" : "Skip";

	/// <summary>Whether the rules let ATH Pause stop the clock at all.</summary>
	public bool PauseAllowed { get; private set; }

	/// <summary>Whether the level's last attempt is being driven, which no break may interrupt.</summary>
	public bool DrivingLastAttempt { get; private set; }

	/// <summary>The clock ran out mid-attempt: the attempt still counts, a respawn ends the run.</summary>
	public bool Overtime { get; private set; }

	/// <summary>Whether <see cref="TimeLeft" /> is what overtime has left. Without a target's time it has no clock.</summary>
	public bool CountsOvertime { get; private set; }

	/// <summary>The run is over and the hunt only waits for a restart or its end.</summary>
	public bool Over { get; private set; }

	/// <summary>Whether <see cref="TimeLeft" /> is how long the hunt that is over stays until it closes by itself.</summary>
	public bool Closes { get; private set; }

	/// <summary>Whether the recap of the hunt that is over waits for the attempt on the track, and the seconds once it counts down.</summary>
	public bool AwaitsRecap { get; private set; }

	public int? RecapIn { get; private set; }

	/// <summary>Whether the hour is actually being spent right now, which is what the live dot says.</summary>
	public bool Running { get; private set; }

	/// <summary>What the next skip does, in a word or two: "Free", "+3:00", "-5:00", "Ends run".</summary>
	public string NextSkip { get; private set; }

	/// <summary>Whether leaving the level puts its time gain on the clock, which the clock holds back until then.</summary>
	public bool GainsTime { get; private set; }

	/// <summary>Whether <see cref="NextSkip" /> is a time rather than a word.</summary>
	public bool SkipMovesClock => GainsTime || NextSkipKind == SkipKind.Penalty;

	/// <summary>Why the next skip costs what it does, which the Skip button shows as a picture beside the price.</summary>
	public SkipKind NextSkipKind { get; private set; }

	/// <summary>The attempts on this level so far, and how many there are if they are limited: "2 of 3".</summary>
	public string Attempts { get; private set; }

	/// <summary>How long has been spent on this level so far.</summary>
	public string LevelDuration { get; private set; }

	/// <summary>Whether the run has a clock. Without one, <see cref="TimeLeft" /> is the time played.</summary>
	public bool Timed { get; private set; }

	public string TimeLeft { get; private set; }

	/// <summary>The snipe window's time left in a Community Hunt, or null while none is open.</summary>
	public string SnipeLeft { get; private set; }

	/// <summary>What stands in the drawer under the clock while no message does, or null for nothing.</summary>
	public string DrawerLine
	{
		get
		{
			if (SnipeLeft != null)
			{
				return $"SNIPE {SnipeLeft}";
			}

			if (Closes)
			{
				return "HUNT CLOSING";
			}

			if (RecapIn != null)
			{
				return $"RECAP IN {RecapIn}";
			}

			if (AwaitsRecap)
			{
				return "HUNT OVER";
			}

			return CountsOvertime && !Over ? "OVERTIME" : null;
		}
	}

	public Color32 DrawerColour
	{
		get
		{
			if (Closes || AwaitsRecap)
			{
				return Color.Style.Text.Strong;
			}

			return SnipeLeft == null ? Color.Style.Clock.Overtime : Color.Style.Status.Alert;
		}
	}

	public Color32 TimeColour { get; private set; }

	public IReadOnlyList<TimelineSegment> Timeline { get; private set; } = [];

	/// <summary>How much of the run one minute is, which spaces the timeline's notches.</summary>
	public float Minute { get; private set; }

	public int AuthorMedals { get; private set; }
	public int GoldMedals { get; private set; }
	public int Penalties { get; private set; }

	/// <summary>How many more levels can be lost, or null in a hunt without lives.</summary>
	public int? LivesLeft { get; private set; }

	/// <summary>The free skips left, or null in a hunt that never had any.</summary>
	public int? FreeSkips { get; private set; }

	/// <summary>How many the hunt started with.</summary>
	public int AllFreeSkips { get; private set; }

	/// <summary>"1/3": the free skips left of all the hunt started with.</summary>
	public string FreeSkipsText => $"{FreeSkips}/{AllFreeSkips}";

	/// <summary>What stands behind the medals: the lives left where the hunt has any, else the penalties so far.</summary>
	public int LossCount => LivesLeft ?? Penalties;

	public UiIcon LossIcon => LivesLeft == null ? UiIcon.Skull : UiIcon.Heart;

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

	/// <summary>Whether a medal under the target skips for free. Without one, only the target is shown.</summary>
	public bool HasSkipMedal => SkipMedal != Goal;

	/// <summary>The day the level went up on the workshop, or null when the backend never said.</summary>
	public string Released { get; private set; }

	/// <summary>How long ago the level went up: "3 years ago". Null with <see cref="Released" />.</summary>
	public string ReleasedAgo { get; private set; }

	/// <summary>Whether the gold time is already in the bag, which is what stops it being a target.</summary>
	public bool SkipOwned { get; private set; }

	public bool TargetOwned { get; private set; }

	public Color32 SkipCostColour { get; private set; }

	public RunWarning Warning { get; private set; }

	public static void Clear()
	{
		_frame = -1;
		_run = null;
		_view = null;
	}

	public static RunHudView ForFrame(IHuntRun run)
	{
		if (_frame == Time.frameCount && ReferenceEquals(_run, run))
		{
			return _view;
		}

		_view = run?.Hud();
		_frame = Time.frameCount;
		_run = run;

		return _view;
	}

	public static RunHudView From(AthController run)
	{
		AthCtx ctx = run.Ctx;
		Level level = ctx.CurrentLevel;

		if (level == null)
		{
			return Waiting(
				ctx,
				run.RuleCode,
				ctx.GetHudTime(),
				ctx.GetBudget(),
				ctx.Settings.Timed || ctx.CountsLevelDown,
				true,
				ctx.FreeSkipsLeft
			);
		}

		bool paused = ctx.IsPaused;
		double clock = ctx.GetHudTime().TotalMilliseconds - Unsettled(ctx, level);
		double budget = ctx.GetBudget() - level.TimeBonusMs;
		TimeSpan? overtime = ctx.OvertimeLeft;
		double left = overtime == null ? clock : overtime.Value.TotalMilliseconds;

		bool running = !paused && level.IsTiming;

		Color32 timeColour = TimeLeftColour(ctx, running);
		SkipKind skip = NextSkipKindOf(ctx);

		RunHudView view = new()
		{
			RuleCode = run.RuleCode,
			DrivingLastAttempt = run.IsDrivingLastAttempt,
			HasLevel = true,
			Controls = true,
			CanRestart = !ctx.Settings.Duel || Plugin.Instance.Services.Duel.IsRacing,
			InDuel = Plugin.Instance.Services.Duel.IsRacing,
			PauseAllowed = ctx.LevelRules.PauseAllowed,
			Paused = paused,
			Overtime = ctx.OnFinalLevel,
			CountsOvertime = overtime != null,
			Over = ctx.IsOver,
			Running = running,
			Timed = ctx.Settings.Timed || ctx.CountsLevelDown || overtime != null,
			TimeLeft = TimeFormatter.FormatDuration((int)Math.Max(0d, left)),
			TimeColour = timeColour,
			Timeline = BuildTimeline(ctx, budget, timeColour),
			Minute = MinuteOf(budget),
			AuthorMedals = ctx.AuthorMedals - UnsettledCount(ctx, level, LevelStatus.Target),
			GoldMedals = ctx.GoldMedals - UnsettledCount(ctx, level, LevelStatus.Second),
			Penalties = ctx.Penalties - UnsettledCount(ctx, level, LevelStatus.Failed),
			LivesLeft = LivesOf(ctx, UnsettledCount(ctx, level, LevelStatus.Failed)),
			FreeSkips = ctx.FreeSkipsLeft,
			AllFreeSkips = ctx.Settings.FreeSkips,
			NextSkip = NextSkipLabel(skip, PenaltyMsOf(level, ctx.PenaltyTimeInMilliseconds), ctx.IsOver),
			NextSkipKind = skip,
			SkipCostColour = SkipTypeColour(skip, ctx.LevelRules.Goal, ctx.LevelRules.SkipMedal),
			Warning = WarningOf(ctx),
			Attempts = ctx.LevelRules.AttemptsText(level.Attempt),
			LevelDuration = LevelTimeOf(ctx, level),
			LevelName = level.Name,
			Author = level.Author,
			TargetTime = TimeFormatter.FormatTime(level.TargetTime),
			TargetName = ctx.LevelRules.GoalName,
			SkipTime = TimeFormatter.FormatTime(level.SkipTime),
			SkipName = ctx.LevelRules.SkipName,
			Goal = ctx.LevelRules.Goal,
			SkipMedal = ctx.LevelRules.SkipMedal,
			Released = ReleasedOf(run, level),
			ReleasedAgo = ReleasedAgoOf(run, level),
			SkipOwned = level.SecondAcquired,
			TargetOwned = level.TargetAcquired,
		};

		view.GainOnSkip(ctx, level);
		view.CountClosing(ctx);

		return view;
	}

	/// <summary>
	///     A player's part in a Community Medal Hunt: the team's clock, score and skip from the server message, the
	///     level, its attempts and times from the player's own run. Only the host, who has a <paramref name="hunt" />,
	///     gets the controls. The clock stands still while a snipe window is open.
	/// </summary>
	public static RunHudView FromCommunity(AthCtx ctx, CommunityWatch watch, CommunityController hunt)
	{
		CommunityMessage message = watch.Message;

		if (message == null)
		{
			return null;
		}

		Level level = ctx.CurrentLevel;
		TimeSpan clock = watch.Clock;
		bool controls = hunt != null;

		if (level == null)
		{
			return Waiting(ctx, message.RuleCode, clock, 0d, !message.CountsUp, controls, FreeSkipsOf(ctx, message));
		}

		TimeSpan? snipe = watch.Snipe;
		bool running = GameStateObserver.IsRacing && !message.Paused && !message.IsOver && snipe == null;
		SkipKind skip = CommunitySkip(message, clock, level);

		RunHudView view = new()
		{
			RuleCode = message.RuleCode,
			HasLevel = true,
			Controls = controls,
			CanRestart = controls,
			Votes = hunt == null || hunt.SkipsByVote,
			SkipClosed = hunt == null || hunt.SkipsByVote ? message.VotesClosed : !hunt.MaySkip,
			FreeSkips = FreeSkipsOf(ctx, message),
			AllFreeSkips = ctx.Settings.FreeSkips,
			PauseAllowed = ctx.LevelRules.PauseAllowed,
			Paused = message.Paused,
			Overtime = message.Overtime,
			CountsOvertime = message.Overtime,
			Over = message.IsOver,
			Running = running,
			Timed = !message.CountsUp,
			TimeLeft = TimeFormatter.FormatDuration((int)Math.Max(0d, clock.TotalMilliseconds)),
			TimeColour = CommunityTimeColour(message, clock, running),
			SnipeLeft = snipe == null ? null : CommunityMessage.Short(snipe.Value),
			AuthorMedals = message.TeamScore,
			GoldMedals = message.Golds,
			Penalties = message.Penalties,
			NextSkip = NextSkipLabel(skip, PenaltyMsOf(level, message.PenaltyMs), message.IsOver),
			NextSkipKind = skip,
			SkipCostColour = SkipTypeColour(skip, ctx.Settings.Goal, ctx.Settings.SkipMedal),
			Warning = CommunityWarning(message, clock, snipe),
			Attempts = ctx.LevelRules.AttemptsText(level.Attempt),
			LevelDuration = TimeFormatter.FormatDuration((int)level.GetPlayDuration().TotalMilliseconds),
			LevelName = level.Name,
			Author = level.Author,
			TargetTime = TimeFormatter.FormatTime(level.TargetTime),
			TargetName = ctx.Settings.GoalName,
			SkipTime = TimeFormatter.FormatTime(level.SkipTime),
			SkipName = ctx.Settings.SkipName,
			Goal = ctx.Settings.Goal,
			SkipMedal = ctx.Settings.SkipMedal,
			SkipOwned = level.SecondAcquired,
			TargetOwned = level.TargetAcquired || level.TakenByTeam,
		};

		view.CountClosing(ctx);

		return view;
	}

	/// <summary>
	///     A made-up hunt halfway through an hour, for the Hunt Bar to show while its place is being picked in the
	///     settings. Its buttons do nothing.
	/// </summary>
	public static RunHudView Preview()
	{
		return new RunHudView
		{
			RuleCode = "AuthorTimeHuntDefault",
			HasLevel = true,
			Running = true,
			Timed = true,
			TimeLeft = TimeFormatter.FormatDuration(42 * 60000 + 17000),
			TimeColour = Color.Style.Status.Positive,
			Minute = MinuteOf(3600000d),
			AuthorMedals = 7,
			GoldMedals = 2,
			Penalties = 1,
			FreeSkips = 1,
			AllFreeSkips = 1,
			NextSkip = NextSkipLabel(SkipKind.FreeSkip, 0, false),
			NextSkipKind = SkipKind.FreeSkip,
			SkipCostColour = Color.Style.Skip.Free,
			Attempts = "1",
			LevelDuration = _placeholder,
			LevelName = _placeholder,
			Author = _placeholder,
			TargetTime = _placeholder,
			TargetName = "Author Time",
			SkipTime = _placeholder,
			SkipName = "Gold",
			Goal = HuntMedal.Author,
			SkipMedal = HuntMedal.Gold,
		};
	}

	/// <summary>
	///     Adjust UI's made-up hunt: <see cref="Preview" />'s numbers on the level being driven, its attempt live
	///     while it is driven, its clock at <paramref name="clockMs" /> and whatever is <paramref name="simulated" />.
	/// </summary>
	public static RunHudView Sample(AthCtx ctx, HudSimulation simulated, int clockMs)
	{
		RunHudView view = Preview();
		Level level = ctx.CurrentLevel;

		view.Attempts = ctx.LevelRules.AttemptsText(Math.Max(1, level?.Attempt ?? 1));

		if (level != null)
		{
			view.Running = level.IsTiming;
			view.LevelName = level.Name;
			view.Author = level.Author;
			view.TargetTime = TimeFormatter.FormatTime(level.TargetTime);
			view.SkipTime = TimeFormatter.FormatTime(level.SkipTime);
			view.LevelDuration = TimeFormatter.FormatDuration((int)level.GetPlayDuration().TotalMilliseconds);
		}

		view.Simulate(simulated);
		view.SimulateClock(simulated, clockMs, ctx.PenaltyTimeInMilliseconds);

		return view;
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
	///     A penalty sits where it was taken, so the levels after it never slide over it. The level being driven keeps
	///     its time and shows no penalty until the Level Summary has counted it in.
	/// </summary>
	private static void AddLevel(List<TimelineSegment> segments, AthCtx ctx, double budget, Level level, Color32 liveColour)
	{
		bool current = ReferenceEquals(level, ctx.CurrentLevel) && !ctx.IsOver;
		double played = level.LevelBroken && !current ? 0d : level.GetPlayDuration().TotalMilliseconds;

		Add(segments, budget, played, SegmentColour(level, ctx.CurrentLevel, liveColour, ctx.Settings.SkipMedal));

		if (level.Status != LevelStatus.Failed || current)
		{
			return;
		}

		Add(segments, budget, ctx.PenaltyOf(level), Color.Style.Skip.Penalty);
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

	/// <summary>The host's price for a skip, which ends the hunt once the penalty would empty the clock.</summary>
	private static SkipKind CommunitySkip(CommunityMessage message, TimeSpan clock, Level level)
	{
		if (message.Overtime || message.IsOver)
		{
			return SkipKind.EndsRun;
		}

		if (level.LeftBy != null)
		{
			return level.LeftBy.Value;
		}

		bool emptiesClock = !message.CountsUp && clock.TotalMilliseconds <= message.PenaltyMs;

		return message.NextSkip == SkipKind.Penalty && emptiesClock ? SkipKind.EndsRun : message.NextSkip;
	}

	/// <summary>Red once the hunt is over or in its last minute, orange in overtime; dim while nobody races.</summary>
	private static Color32 CommunityTimeColour(CommunityMessage message, TimeSpan clock, bool running)
	{
		if (message.IsOver)
		{
			return Color.Style.Clock.Critical;
		}

		if (message.Overtime)
		{
			return Color.Style.Clock.Overtime;
		}

		if (!running)
		{
			return Color.Style.Text.Muted;
		}

		bool low = !message.CountsUp && clock.TotalSeconds < _lowSeconds;

		return low ? Color.Style.Clock.Critical : Color.Style.Clock.Running;
	}

	private static RunWarning CommunityWarning(CommunityMessage message, TimeSpan clock, TimeSpan? snipe)
	{
		if (message.IsOver)
		{
			return RunWarning.None;
		}

		if (message.Overtime)
		{
			return RunWarning.Overtime;
		}

		if (snipe != null)
		{
			return snipe.Value.TotalSeconds <= _finalSeconds ? RunWarning.FinalSeconds : RunWarning.Snipe;
		}

		bool final = !message.CountsUp && clock.TotalSeconds <= _finalSeconds;

		return final ? RunWarning.FinalSeconds : RunWarning.None;
	}

	/// <summary>The free skips the lobby has left, or null in a hunt that never had any.</summary>
	private static int? FreeSkipsOf(AthCtx ctx, CommunityMessage message)
	{
		return ctx.Settings.FreeSkips > 0 ? message.FreeSkips : null;
	}

	/// <summary>The time spent on the level, and how much there is if it is limited: "02:10 of 05:00".</summary>
	private static string LevelTimeOf(AthCtx ctx, Level level)
	{
		string spent = TimeFormatter.FormatDuration((int)level.GetPlayDuration().TotalMilliseconds);
		int minutes = ctx.LevelRules.LevelLimitMinutes;

		return minutes == 0 ? spent : $"{spent} of {TimeFormatter.FormatDuration(minutes * _minuteMs)}";
	}

	/// <summary>The lives left, with <paramref name="unsettled" /> lost ones held back, or null in a hunt without lives.</summary>
	private static int? LivesOf(AthCtx ctx, int unsettled)
	{
		return ctx.Settings.LifeCount == 0 ? null : ctx.LivesLeft + unsettled;
	}

	private static float MinuteOf(double budget)
	{
		return budget <= 0d ? 0f : (float)(60000d / budget);
	}

	/// <summary>Why skipping this level right now would cost what it does, the first reason that holds.</summary>
	private static SkipKind NextSkipKindOf(AthCtx ctx)
	{
		if (ctx.OnFinalLevel || ctx.IsOver)
		{
			return SkipKind.EndsRun;
		}

		if (ctx.CurrentLevel.LeftBy != null)
		{
			return ctx.CurrentLevel.LeftBy.Value;
		}

		if (ctx.CurrentLevel.TargetAcquired)
		{
			return SkipKind.Author;
		}

		if (ctx.CurrentLevel.SecondAcquired)
		{
			return SkipKind.Gold;
		}

		if (ctx.NextSkipIsFree)
		{
			return SkipKind.FreeSkip;
		}

		if (ctx.IsTimeRunningLow || ctx.OnLastLife)
		{
			return SkipKind.EndsRun;
		}

		return ctx.Settings.SkipsCost ? SkipKind.Penalty : SkipKind.Life;
	}

	/// <summary>What skipping this level right now would do. Why it is free, the button shows as a picture.</summary>
	private static string NextSkipLabel(SkipKind skip, int penaltyMs, bool over)
	{
		return skip switch
		{
			SkipKind.Penalty => "-" + TimeFormatter.FormatDuration(penaltyMs),
			SkipKind.EndsRun => over ? "Hunt over" : "Ends hunt",
			SkipKind.Life => "-1 Life",
			SkipKind.Broken => "Broken",
			_ => "Free",
		};
	}

	/// <summary>What the penalty took once the level was left by one, else what it would take now.</summary>
	private static int PenaltyMsOf(Level level, int nextMs)
	{
		return level.LeftBy == SkipKind.Penalty && level.PenaltyMs >= 0 ? level.PenaltyMs : nextMs;
	}

	private static string ReleasedAgoOf(AthController run, Level level)
	{
		DateTime? created = run.Drawn(level.LevelUid)?.CreatedAt;

		return created == null ? null : TimeFormatter.Ago(created.Value);
	}

	private static string ReleasedOf(AthController run, Level level)
	{
		DateTime? created = run.Drawn(level.LevelUid)?.CreatedAt;

		return created?.ToString("yyyy-MM-dd");
	}

	/// <summary>
	///     What a level was worth, except for the one being driven - that one is still worth
	///     whatever the clock says, so it carries the clock's own colour and reddens with it.
	/// </summary>
	private static Color32 SegmentColour(Level level, Level current, Color32 liveColour, HuntMedal skipMedal)
	{
		if (ReferenceEquals(level, current))
		{
			return liveColour;
		}

		return level.Status switch
		{
			LevelStatus.Target => MedalColours.Filled(level.Goal),
			LevelStatus.Second => MedalColours.Filled(skipMedal),
			LevelStatus.Free => Color.Style.Skip.Free,
			LevelStatus.Failed => Color.Style.Skip.Penalty,
			_ => Color.Style.Text.Muted,
		};
	}

	private static Color32 SkipTypeColour(SkipKind skip, HuntMedal goal, HuntMedal skipMedal)
	{
		return skip switch
		{
			SkipKind.Author => MedalColours.Of(goal),
			SkipKind.Gold => MedalColours.Of(skipMedal),
			SkipKind.FreeSkip => Color.Style.Skip.Free,
			SkipKind.EndsRun => Color.Style.Skip.EndsHunt,
			SkipKind.Broken => Color.Style.Skip.Broken,
			_ => Color.Style.Skip.Penalty,
		};
	}

	private static Color32 TimeLeftColour(AthCtx ctx, bool running)
	{
		if (ctx.IsOver)
		{
			return Color.Style.Clock.Critical;
		}

		if (ctx.OnFinalLevel)
		{
			return Color.Style.Clock.Overtime;
		}

		if (!running)
		{
			return Color.Style.Text.Muted;
		}

		if (ctx.IsTimeRunningLow || (ctx.CountsLevelDown && ctx.LevelClock.RunsLow))
		{
			return Color.Style.Clock.Critical;
		}

		return ctx.IsTimeAfterSkipRunningLow ? Color.Style.Clock.Low : Color.Style.Clock.Running;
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

	/// <summary>The hunt before its first level: the whole clock left, nothing won, nothing to skip.</summary>
	private static RunHudView Waiting(
		AthCtx ctx,
		string ruleCode,
		TimeSpan clock,
		double budget,
		bool timed,
		bool controls,
		int? freeSkips
	)
	{
		return new RunHudView
		{
			RuleCode = ruleCode,
			Controls = controls,
			PauseAllowed = ctx.LevelRules.PauseAllowed,
			Timed = timed,
			TimeLeft = TimeFormatter.FormatDuration((int)Math.Max(0d, clock.TotalMilliseconds)),
			TimeColour = Color.Style.Text.Muted,
			LivesLeft = LivesOf(ctx, 0),
			FreeSkips = freeSkips,
			AllFreeSkips = ctx.Settings.FreeSkips,
			Minute = MinuteOf(budget),
			NextSkip = _placeholder,
			SkipCostColour = Color.Style.Text.Muted,
			Attempts = ctx.LevelRules.AttemptsText(0),
			LevelDuration = _placeholder,
			LevelName = _placeholder,
			Author = _placeholder,
			TargetTime = _placeholder,
			TargetName = ctx.Settings.GoalName,
			SkipTime = _placeholder,
			SkipName = ctx.Settings.SkipName,
			Goal = ctx.Settings.Goal,
			SkipMedal = ctx.Settings.SkipMedal,
		};
	}

	/// <summary>How close the run is to its end, the first reason that holds. A run that is over warns of nothing.</summary>
	private static RunWarning WarningOf(AthCtx ctx)
	{
		if (ctx.IsOver)
		{
			return RunWarning.None;
		}

		if (ctx.OnFinalLevel)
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

	/// <summary>A hunt that is over shows when its recap comes, and then when it closes by itself in place of its clock.</summary>
	private void CountClosing(AthCtx ctx)
	{
		AwaitsRecap = ctx.AwaitsRecap;
		RecapIn = ctx.RecapIn;

		if (ctx.ClosesIn == null)
		{
			return;
		}

		int left = Math.Max(0, (int)Math.Ceiling(ctx.ClosesIn.Value.TotalSeconds));

		Closes = true;
		Timed = true;
		TimeLeft = $"{left / 60:00}:{left % 60:00}";
	}

	private void EndRunOnSkip()
	{
		NextSkipKind = SkipKind.EndsRun;
		NextSkip = NextSkipLabel(SkipKind.EndsRun, 0, false);
		SkipCostColour = Color.Style.Skip.EndsHunt;
	}

	/// <summary>The level's time gain in place of "Free", once it is earned and the clock's cap left at least a second of it.</summary>
	private void GainOnSkip(AthCtx ctx, Level level)
	{
		bool costs = NextSkipKind is SkipKind.Penalty or SkipKind.EndsRun or SkipKind.Life;

		if (costs || !ctx.Settings.Timed || level.TimeBonusMs < _secondMs)
		{
			return;
		}

		TimeSpan gain = TimeSpan.FromMilliseconds(level.TimeBonusMs);

		GainsTime = true;
		NextSkip = $"+{(int)gain.TotalMinutes:D2}:{gain.Seconds:D2}";
		SkipCostColour = Color.Style.Status.Positive;
	}

	/// <summary>A break stops the clock and a medal taken is owned.</summary>
	private void Simulate(HudSimulation simulated)
	{
		Paused = simulated.HasFlag(HudSimulation.Break);
		Running = Running && !Paused;
		TargetOwned = simulated.HasFlag(HudSimulation.AuthorTaken);
		SkipOwned = TargetOwned || simulated.HasFlag(HudSimulation.GoldTaken);
	}

	/// <summary>
	///     The clock warns the way a hunt's does at the time it shows: yellow once a skip would leave too little,
	///     red once the next skip ends the run, then the last ten seconds. Overtime counts down its own time. A
	///     break dims it. An open snipe window has a clock of its own beside the hunt's.
	/// </summary>
	private void SimulateClock(HudSimulation simulated, int clockMs, int penaltyMs)
	{
		if (simulated.HasFlag(HudSimulation.Snipe))
		{
			Warning = clockMs <= _finalSeconds * 1000d ? RunWarning.FinalSeconds : RunWarning.Snipe;
			SnipeLeft = CommunityMessage.Short(TimeSpan.FromMilliseconds(clockMs));
			return;
		}

		if (simulated.HasFlag(HudSimulation.Overtime))
		{
			Overtime = true;
			CountsOvertime = true;
			Warn(RunWarning.Overtime, clockMs, Color.Style.Clock.Overtime);
			EndRunOnSkip();
			return;
		}

		Color32 dimmed = Paused ? Color.Style.Text.Muted : Color.Style.Clock.Running;

		Warn(RunWarning.None, clockMs, dimmed);

		if (clockMs <= penaltyMs)
		{
			RunWarning warning = clockMs <= _finalSeconds * 1000d ? RunWarning.FinalSeconds : RunWarning.EndsRun;

			Warn(warning, clockMs, Paused ? dimmed : Color.Style.Clock.Critical);
			EndRunOnSkip();
			return;
		}

		if (clockMs > 2 * penaltyMs)
		{
			return;
		}

		Warn(RunWarning.ShortTime, clockMs, Paused ? dimmed : Color.Style.Clock.Low);
	}

	private void Warn(RunWarning warning, int timeLeftMs, Color32 colour)
	{
		Warning = warning;
		TimeLeft = TimeFormatter.FormatDuration(timeLeftMs);
		TimeColour = colour;
	}
}
