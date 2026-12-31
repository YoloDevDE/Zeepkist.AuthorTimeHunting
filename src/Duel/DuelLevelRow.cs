using System.Linq;
using AuthorTimeHunting.History;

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
	}

	public string Uid { get; }

	public LevelRow Own { get; }

	public LevelRow Rival { get; }

	public bool OwnIsFaster { get; }

	public bool RivalIsFaster { get; }

	public string Name => (Own ?? Rival)?.Name;

	/// <summary>A negative time is no finish.</summary>
	private static bool IsFaster(double time, double other)
	{
		return time >= 0d && (other < 0d || time < other);
	}
}
