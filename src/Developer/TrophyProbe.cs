using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using AuthorTimeHunting.Entities;
using AuthorTimeHunting.Service;
using AuthorTimeHunting.States.Ath;
using AuthorTimeHunting.Trophies;

namespace AuthorTimeHunting.Developer;

/// <summary>A hunt as the Trophy Debug window measures it this moment, and the ways it writes a number against its limit.</summary>
public class TrophyProbe
{
	public TrophyProbe(AthCtx ctx)
	{
		Ctx = ctx;
		Stats = new RunStatistics(ctx.Levels);
		Driving = GameStateObserver.CurrentDriving;
		LobbyLevels = ctx.Levels.Where(level => level.LobbySize >= LobbyAwards.Friends).ToList();
	}

	public AthCtx Ctx { get; }

	public RunStatistics Stats { get; }

	public Level Level => Ctx.CurrentLevel;

	public LevelBoard Board => Level.Board;

	/// <summary>What the zeepkist does right now, or null while there is none.</summary>
	public DrivingSample Driving { get; }

	/// <summary>The levels raced by enough players for the lobby's trophies.</summary>
	public List<Level> LobbyLevels { get; }

	public int MostPlayers => Ctx.Levels.Select(level => level.LobbySize).DefaultIfEmpty(0).Max();

	public static TrophyCheck AtLeast(string label, double value, double needed, string unit)
	{
		return new TrophyCheck(label, Number(value) + unit, $">= {Number(needed)}{unit}", value >= needed);
	}

	public static TrophyCheck AtMost(string label, double value, double needed, string unit)
	{
		return new TrophyCheck(label, Number(value) + unit, $"<= {Number(needed)}{unit}", value <= needed);
	}

	/// <summary>One level or more has it.</summary>
	public static TrophyCheck Any(string label, IReadOnlyCollection<Level> levels)
	{
		return AtLeast(label, levels.Count, 1, "");
	}

	public static TrophyCheck Is(string label, bool met)
	{
		return new TrophyCheck(label, met ? "yes" : "no", "yes", met);
	}

	/// <summary>The size of the biggest group the levels make by <paramref name="key" />, like their author.</summary>
	public static int Biggest(IEnumerable<Level> levels, Func<Level, string> key)
	{
		return levels.GroupBy(key).Select(group => group.Count()).DefaultIfEmpty(0).Max();
	}

	private static string Number(double value)
	{
		return value.ToString("0.##", CultureInfo.InvariantCulture);
	}
}
