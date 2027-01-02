using System.Collections.Generic;
using AuthorTimeHunting.Entities;
using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.Util;

namespace AuthorTimeHunting.LevelCard;

/// <summary>
///     The split list as text: one row per checkpoint plus the finish, always full length. Every row carries the
///     time to beat there; driving it adds the attempt's own time and how far it is off.
/// </summary>
public static class SplitsTable
{
	/// <summary>What a time not driven yet reads as.</summary>
	private const string _noTime = "-";

	private const string _finishLabel = "F";

	public static IReadOnlyList<SplitRow> Build(
		int checkpoints,
		SplitSet driven,
		SplitSet reference,
		double running,
		double finishTime,
		double bestTime
	)
	{
		List<SplitRow> rows = [];

		for (int i = 0; i < checkpoints; i++)
		{
			rows.Add(Checkpoint(i, driven, reference, running));
		}

		rows.Add(Finish(finishTime, bestTime));

		return rows;
	}

	/// <summary>
	///     A driven checkpoint freezes its row; the one being driven at counts up against its
	///     own reference.
	/// </summary>
	private static SplitRow Checkpoint(int index, SplitSet run, SplitSet best, double running)
	{
		double time = run.TimeAt(index);

		if (time >= 0d)
		{
			return Row(index, time, run.SpeedAt(index), best, false);
		}

		if (index != run.Count || running < 0d)
		{
			return Waiting(UiNumbers.Text(index + 1), best.TimeAt(index), Speed(best.SpeedAt(index)));
		}

		return Row(index, running, -1d, best, true);
	}

	private static string Delta(double time, double reference)
	{
		return reference <= 0d ? "" : TimeFormatter.FormatDelta(time - reference);
	}

	/// <summary>
	///     The run as a whole, measured against the best time rather than against a split - the
	///     finish line is not a checkpoint and the game keeps no split for it.
	/// </summary>
	private static SplitRow Finish(double finishTime, double bestTime)
	{
		if (finishTime < 0d)
		{
			return Waiting(_finishLabel, bestTime, "");
		}

		return new SplitRow(
			_finishLabel,
			TimeFormatter.FormatTime(finishTime),
			Reference(bestTime),
			Delta(finishTime, bestTime),
			Pace(finishTime, bestTime),
			"",
			"",
			"",
			SplitPace.Unknown,
			false
		);
	}

	/// <summary>A time: less of it is better.</summary>
	private static SplitPace Pace(double time, double reference)
	{
		if (reference <= 0d)
		{
			return SplitPace.Unknown;
		}

		return time <= reference ? SplitPace.Ahead : SplitPace.Behind;
	}

	private static string Reference(double reference)
	{
		return reference <= 0d ? "" : TimeFormatter.FormatTime(reference);
	}

	private static SplitRow Row(int index, double time, double speed, SplitSet best, bool live)
	{
		double reference = best.TimeAt(index);
		double referenceSpeed = best.SpeedAt(index);

		return new SplitRow(
			UiNumbers.Text(index + 1),
			TimeFormatter.FormatTime(time),
			Reference(reference),
			Delta(time, reference),
			Pace(time, reference),
			Speed(speed),
			Speed(referenceSpeed),
			SpeedDelta(speed, referenceSpeed),
			SpeedPace(speed, referenceSpeed),
			live
		);
	}

	private static string Speed(double kilometresPerHour)
	{
		return kilometresPerHour < 0d ? "" : UiNumbers.Text((int)kilometresPerHour);
	}

	/// <summary>"+12", "-5": whole km/h, signed.</summary>
	private static string SpeedDelta(double speed, double reference)
	{
		if (reference <= 0d || speed < 0d)
		{
			return "";
		}

		int difference = (int)speed - (int)reference;

		return difference >= 0 ? $"+{difference}" : $"{difference}";
	}

	/// <summary>A speed: more of it is better. The same shape as <see cref="Pace" /> and the opposite rule.</summary>
	private static SplitPace SpeedPace(double speed, double reference)
	{
		if (reference <= 0d || speed < 0d)
		{
			return SplitPace.Unknown;
		}

		return speed >= reference ? SplitPace.Ahead : SplitPace.Behind;
	}

	/// <summary>A row this attempt has not reached: nothing of its own yet, only the time to beat there.</summary>
	private static SplitRow Waiting(string label, double reference, string referenceSpeed)
	{
		return new SplitRow(
			label,
			_noTime,
			Reference(reference),
			"",
			SplitPace.Unknown,
			"",
			referenceSpeed,
			"",
			SplitPace.Unknown,
			false
		);
	}
}
