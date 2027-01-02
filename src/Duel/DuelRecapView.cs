using System;
using System.Collections.Generic;
using System.Linq;
using AuthorTimeHunting.History;
using AuthorTimeHunting.RunBar;
using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.Util;
using UnityEngine;

namespace AuthorTimeHunting.Duel;

/// <summary>The recap of both players of a duel, as the <see cref="DuelRecapOverlay" /> shows it.</summary>
public class DuelRecapView
{
	private const double _minuteMs = 60000d;

	private readonly DuelResult _result;

	/// <summary>
	///     <paramref name="standing" /> is "You 5 - Akane 3", <paramref name="wayBack" /> what the button out of the duel says.
	/// </summary>
	public DuelRecapView(DuelResult result, string standing, string wayBack, RunRecord own, RunRecord rival)
	{
		_result = result;
		Standing = standing;
		WayBack = wayBack;
		Own = HistoryPage.Report(own);
		Rival = HistoryPage.Report(rival);
		Levels = LevelsOf(own)
			.Concat(LevelsOf(rival))
			.Select(level => level.Uid)
			.Distinct()
			.Select(uid => new DuelLevelRow(uid, Own, Rival, TimeOf(own, uid), TimeOf(rival, uid)))
			.ToList();
		OwnMs = SpentOf(own);
		RivalMs = SpentOf(rival);

		double longest = Math.Max(1d, Math.Max(OwnMs, RivalMs));

		OwnTimeline = TimelineOf(own, Own, longest);
		RivalTimeline = TimelineOf(rival, Rival, longest);
		Minute = (float)(_minuteMs / longest);
	}

	public string Standing { get; }

	/// <summary>What the button out of the duel says, with where it leads.</summary>
	public string WayBack { get; }

	public RunReportView Own { get; }

	public RunReportView Rival { get; }

	/// <summary>The players' chat colors, as on the Duel Progress.</summary>
	public Color32 OwnColor
	{
		get => UiTheme.Readable(field);
		set;
	}

	public Color32 RivalColor
	{
		get => UiTheme.Readable(field);
		set;
	}

	/// <summary>Every level one of them got to, in the order both had them.</summary>
	public IReadOnlyList<DuelLevelRow> Levels { get; }

	/// <summary>How long each of them played, broken levels left out.</summary>
	public double OwnMs { get; }

	public double RivalMs { get; }

	/// <summary>Their levels one after the other in the color of how each went. Both on the same scale: who played longer fills it.</summary>
	public IReadOnlyList<TimelineSegment> OwnTimeline { get; }

	public IReadOnlyList<TimelineSegment> RivalTimeline { get; }

	/// <summary>How much of the timelines one minute is.</summary>
	public float Minute { get; }

	public bool OwnWon => _result == DuelResult.Won;

	public bool RivalWon => _result == DuelResult.Lost;

	public string Title =>
		_result switch
		{
			DuelResult.Won => "YOU WON THE DUEL",
			DuelResult.Lost => "YOU LOST THE DUEL",
			_ => "THE DUEL IS A DRAW",
		};

	public Color32 TitleColor =>
		_result switch
		{
			DuelResult.Won => Color.Zeepkist.Medal.Gold,
			DuelResult.Lost => Color.Style.Status.Bad,
			_ => Color.Style.Text.Strong,
		};

	private static List<RunLevelRecord> LevelsOf(RunRecord record)
	{
		return record.Levels ?? [];
	}

	/// <summary>A broken level gave its time back.</summary>
	private static double PlayedMs(RunLevelRecord level)
	{
		return level.Status is "Broken" or "Autobroken" ? 0d : level.DurationMs;
	}

	private static double SpentOf(RunRecord record)
	{
		return LevelsOf(record).Sum(PlayedMs);
	}

	private static double TimeOf(RunRecord record, string uid)
	{
		return LevelsOf(record).FirstOrDefault(level => level.Uid == uid)?.PersonalBest ?? -1d;
	}

	private static List<TimelineSegment> TimelineOf(RunRecord record, RunReportView report, double longest)
	{
		return LevelsOf(record)
			.Select(level => new TimelineSegment(
					(float)(PlayedMs(level) / longest),
					report.Levels.First(row => row.Uid == level.Uid).StatusColour
				)
			)
			.ToList();
	}
}
