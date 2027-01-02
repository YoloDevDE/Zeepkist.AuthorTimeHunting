using System;
using System.Collections.Generic;
using System.Linq;
using AuthorTimeHunting.Entities;
using AuthorTimeHunting.RunBar;
using AuthorTimeHunting.States.Ath;
using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.Util;
using Imui.Controls;
using Imui.Core;
using UnityEngine;

namespace AuthorTimeHunting.LevelCard;

/// <summary>
///     The attempts on the level: a bar with a stretch for each of them, as the Hunt Bar has one for each level, and the last
///     ones as a list with their times and how far they were off the target.
/// </summary>
public static class AttemptList
{
	/// <summary>The most attempts the list shows, the newest on top.</summary>
	private const int _most = 4;

	/// <summary>How many attempts as long as the author time fill the bar. From then on all of them share it.</summary>
	private const double _roomFor = 8d;

	/// <summary>The author time of a level that has none.</summary>
	private const double _fallbackSeconds = 30d;

	/// <summary>How wide the number in front is, in rows, and how big the gap is against the time.</summary>
	private const float _numberRows = 1.4f;

	private const float _gapSize = 0.9f;

	/// <summary>The list in <paramref name="visible" />, cut off at its edge while it slides in or out.</summary>
	public static void Draw(ImGui gui, ImRect visible, AthCtx ctx)
	{
		if (visible.H <= 0f)
		{
			return;
		}

		UiColumn rows = new(visible, gui.GetRowHeight());

		gui.Canvas.PushClipRect(visible);

		try
		{
			foreach (LevelAttempt attempt in Past(ctx))
			{
				DrawRow(gui, rows.Row(1f), ctx, attempt);
			}
		}
		finally
		{
			gui.Canvas.PopClipRect();
		}
	}

	/// <summary>
	///     The attempts one after the other: each in the color of its medal, one without a finish in gray, the one being driven in
	///     the color of the player's time. Under a limit every attempt has the same share, else its time is its width.
	/// </summary>
	public static void DrawBar(ImGui gui, ImRect rect, AthCtx ctx)
	{
		UiWidgets.Timeline(gui, rect, Segments(ctx), 0f);
	}

	/// <summary>How tall the list is, 0 without an attempt to show.</summary>
	public static float Height(ImGui gui, AthCtx ctx)
	{
		return Past(ctx).Count * gui.GetRowHeight();
	}

	private static Color32 BarColor(AthCtx ctx, LevelAttempt attempt)
	{
		Level level = ctx.CurrentLevel;

		if (!attempt.IsOver && attempt == level.Attempts.Last())
		{
			return Color.Style.Text.Yours;
		}

		if (attempt.Time < 0f)
		{
			return Color.Style.Action.Off;
		}

		return level.MedalFor(attempt.Time) switch
		{
			LevelStatus.Target => MedalColours.Filled(ctx.LevelRules.Goal),
			LevelStatus.Second => MedalColours.Filled(ctx.LevelRules.SkipMedal),
			_ => Color.Style.Text.Default,
		};
	}

	/// <summary>"3   00:41.020   +0.912", or "2   Crashed   CP 1". The one that just ended stands out.</summary>
	private static void DrawRow(ImGui gui, ImRect row, AthCtx ctx, LevelAttempt attempt)
	{
		Level level = ctx.CurrentLevel;
		float size = gui.Style.Layout.TextSize;
		bool last = attempt == level.Attempts.Last();
		ImRect number = new(row.X, row.Y, gui.GetRowHeight() * _numberRows, row.H);
		ImRect words = new(number.Right, row.Y, row.Right - number.Right, row.H);

		if (last)
		{
			gui.Canvas.Rect(row, Color.Style.Surface.Track, row.H * 0.2f);
		}

		UiText.Centre(
			gui,
			UiNumbers.Text(attempt.Number),
			last ? Color.Style.Attempt.Number : Color.Style.Text.Muted,
			number,
			size
		);

		if (attempt.Time < 0f)
		{
			UiText.Left(gui, attempt.Crashed ? "Crashed" : "Respawned", Color.Style.Text.Muted, words);
			UiText.Right(
				gui,
				attempt.Checkpoints == 0 ? "" : $"CP {attempt.Checkpoints}",
				Color.Style.Text.Muted,
				words,
				size * _gapSize
			);
			return;
		}

		LevelStatus medal = level.MedalFor(attempt.Time);
		double gap = attempt.Time - level.TargetTime;

		UiText.Digits(gui, TimeFormatter.FormatTime(attempt.Time), TimeColor(ctx, medal), words, size, false);
		UiText.Digits(
			gui,
			TimeFormatter.FormatDelta(gap),
			medal == LevelStatus.Target ? Color.Style.Split.Good : Color.Style.Split.Bad,
			words,
			size * _gapSize,
			true
		);
	}

	/// <summary>The newest attempts that are over, the last one first. The one being driven is on the Stopwatch.</summary>
	private static List<LevelAttempt> Past(AthCtx ctx)
	{
		IReadOnlyList<LevelAttempt> attempts = ctx.CurrentLevel?.Attempts ?? [];

		return attempts.Where(attempt => attempt.IsOver || attempt != attempts.Last()).Reverse().Take(_most).ToList();
	}

	private static List<TimelineSegment> Segments(AthCtx ctx)
	{
		Level level = ctx.CurrentLevel;

		if (level == null)
		{
			return [];
		}

		double author = level.AuthorTime > 0d ? level.AuthorTime : _fallbackSeconds;
		double whole = Math.Max(author * _roomFor, level.Attempts.Sum(attempt => attempt.Seconds));
		int limit = ctx.LevelRules.AttemptLimit;

		return level.Attempts.Select(attempt => new TimelineSegment(
					limit > 0 ? 1f / limit : (float)(attempt.Seconds / whole),
					BarColor(ctx, attempt)
				)
			)
			.ToList();
	}

	/// <summary>The medal the time takes, else the color of the player's times.</summary>
	private static Color32 TimeColor(AthCtx ctx, LevelStatus medal)
	{
		return medal switch
		{
			LevelStatus.Target => MedalColours.Of(ctx.LevelRules.Goal),
			LevelStatus.Second => MedalColours.Of(ctx.LevelRules.SkipMedal),
			_ => Color.Style.Text.Yours,
		};
	}
}
