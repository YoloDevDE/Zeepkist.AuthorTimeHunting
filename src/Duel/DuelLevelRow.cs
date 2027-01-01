using System;
using System.Linq;
using AuthorTimeHunting.History;
using AuthorTimeHunting.Util;

namespace AuthorTimeHunting.Duel;

/// <summary>One level of a duel, as both players did on it.</summary>
public class DuelLevelRow
{
	/// <summary>The level with this uid. A player who never got to it has no row.</summary>
	public DuelLevelRow(string uid, RunReportView own, RunReportView rival, double ownTime, double rivalTime)
	{
		Uid = uid;
		Own = own.Levels.FirstOrDefault(level => level.Uid == uid);
		Rival = rival.Levels.FirstOrDefault(level => level.Uid == uid);
		OwnIsFaster = IsFaster(ownTime, rivalTime);
		RivalIsFaster = IsFaster(rivalTime, ownTime);
		Gap = GapOf(ownTime, rivalTime);
	}

	public string Uid { get; }

	public LevelRow Own { get; }

	public LevelRow Rival { get; }

	public bool OwnIsFaster { get; }

	public bool RivalIsFaster { get; }

	/// <summary>How far apart their times are, without a sign. Null unless both finished.</summary>
	public string Gap { get; }

	public string Name => (Own ?? Rival)?.Name;

	private static string GapOf(double time, double other)
	{
		if (time < 0d || other < 0d)
		{
			return null;
		}

		// Of the times as they are shown, or the gap would be off by a millisecond.
		double gap = Math.Round(Math.Abs(Math.Round(time, 3) - Math.Round(other, 3)), 3);

		return TimeFormatter.FormatDelta(gap).TrimStart('+', '-');
	}

	/// <summary>A negative time is no finish.</summary>
	private static bool IsFaster(double time, double other)
	{
		return time >= 0d && (other < 0d || time < other);
	}
}
