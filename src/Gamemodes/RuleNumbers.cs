using System;

namespace AuthorTimeHunting.Gamemodes;

/// <summary>Every number a rule code can end with. A letter must keep its meaning, since shared codes hold it.</summary>
public static class RuleNumbers
{
	private const int _day = 1440;

	private const int _msPerMinute = 60000;

	private const int _msPerSecond = 1000;

	/// <summary>The biggest share of the clock a skip can cost: all of it would end the hunt.</summary>
	private const int _mostPercent = 99;

	private const string _minutes = " minutes";

	private const string _seconds = " seconds";

	private const string _percent = " percent";

	public static readonly RuleNumber TimeLimit = new('T', RuleCode.ClockMinutes, _day, _minutes,
		settings => settings.Timed, settings => settings.DurationMs / _msPerMinute,
		(settings, value) => settings.DurationMs = value * _msPerMinute);

	public static readonly RuleNumber Penalty = new('P', RuleCode.PenaltySeconds, 3600, _seconds,
		settings => settings.Timed, settings => settings.PenaltyTimeMs / _msPerSecond,
		(settings, value) => settings.PenaltyTimeMs = value * _msPerSecond);

	public static readonly RuleNumber TimeGain = new('G', RuleCode.BonusSeconds, 86400, _seconds,
		settings => settings.Timed, settings => settings.TargetBonusMs / _msPerSecond,
		(settings, value) => settings.TargetBonusMs = value * _msPerSecond);

	public static readonly RuleNumber TimeCap = new('C', RuleCode.ClockMinutes, _day, _minutes,
		settings => settings.Timed && settings.TargetBonusMs > 0, settings => settings.ClockCapMs / _msPerMinute,
		(settings, value) => settings.ClockCapMs = value * _msPerMinute);

	public static readonly RuleNumber FreeSkips = new('F', RuleCode.FreeSkipCounts, 999, "",
		settings => settings.Timed, settings => settings.FreeSkips, (settings, value) => settings.FreeSkips = value);

	public static readonly RuleNumber EndTargets = new('M', RuleCode.EndCounts, 999, "", _ => true,
		settings => settings.EndTargets, (settings, value) => settings.EndTargets = value);

	public static readonly RuleNumber EndLevels = new('L', RuleCode.EndCounts, 999, "", _ => true,
		settings => settings.EndLevels, (settings, value) => settings.EndLevels = value);

	public static readonly RuleNumber Rerolls = new('R', RuleCode.RerollCounts, 99, "",
		settings => settings.RandomPlaylist && !settings.Multiplayer,
		settings => settings.Rerolls, (settings, value) => settings.Rerolls = value);

	public static readonly RuleNumber Attempts = new('A', RuleCode.AttemptCounts, 999, "",
		settings => !settings.Multiplayer, settings => settings.AttemptsPerLevel,
		(settings, value) => settings.AttemptsPerLevel = value);

	public static readonly RuleNumber SnipeWindow = new('S', RuleCode.SnipeSeconds, 3600, _seconds,
		settings => Advances(settings, LevelAdvance.SnipeWindow), settings => settings.SnipeSeconds,
		(settings, value) => settings.SnipeSeconds = value);

	public static readonly RuleNumber LevelTime = new('D', RuleCode.LevelMinutes, 120, _minutes,
		settings => Advances(settings, LevelAdvance.FixedTimer), settings => settings.LevelMinutes,
		(settings, value) => settings.LevelMinutes = value);

	public static readonly RuleNumber LevelTimeCap = new('K', RuleCode.QuotaMinutes, 120, _minutes,
		settings => Advances(settings, LevelAdvance.Quota), settings => settings.LevelMinutes,
		(settings, value) => settings.LevelMinutes = value);

	public static readonly RuleNumber QuotaShare = new('Q', RuleCode.QuotaPercents, 100, _percent,
		settings => Advances(settings, LevelAdvance.Quota) && settings.QuotaPlayers == 0,
		settings => settings.QuotaPercent, (settings, value) => settings.QuotaPercent = value);

	public static readonly RuleNumber QuotaPlayers = new('U', RuleCode.QuotaPlayers, 64, "",
		settings => Advances(settings, LevelAdvance.Quota), settings => settings.QuotaPlayers,
		(settings, value) => settings.QuotaPlayers = value);

	/// <summary>The unbeaten medal's place in <see cref="RunSettings.UnbeatenMedals" />, left out for the author time.</summary>
	public static readonly RuleNumber UnbeatenMedal = new('B', [1], RunSettings.UnbeatenMedals.Length, "",
		settings => settings.RandomPlaylist && settings.Pool == LevelPool.Unbeaten,
		settings => Array.IndexOf(RunSettings.UnbeatenMedals, settings.UnbeatenMedal) + 1,
		(settings, value) => settings.UnbeatenMedal = RunSettings.UnbeatenMedals[value - 1]);

	/// <summary>The beaten medal's place in <see cref="RunSettings.BeatenMedals" />, left out for the apex medal.</summary>
	public static readonly RuleNumber BeatenMedal = new('W', [1], RunSettings.BeatenMedals.Length, "",
		settings => settings.RandomPlaylist && settings.Pool == LevelPool.Beaten,
		settings => Array.IndexOf(RunSettings.BeatenMedals, settings.BeatenMedal) + 1,
		(settings, value) => settings.BeatenMedal = RunSettings.BeatenMedals[value - 1]);

	/// <summary>A number of teams without a size after it lets a team have any number of players.</summary>
	public static readonly RuleNumber Teams = new('V', [], 64, "", settings => settings.ScoresPoints,
		settings => settings.Teams, (settings, value) =>
		{
			settings.Teams = value;
			settings.TeamSize = 0;
		});

	/// <summary>The players a team takes, left out for every player for themselves.</summary>
	public static readonly RuleNumber TeamSize = new('Z', [], 64, "",
		settings => settings.ScoresPoints && (settings.Teams > 0 || settings.TeamSize != 1), settings => settings.TeamSize,
		(settings, value) => settings.TeamSize = value);

	/// <summary>What a level without the record the goal needs is played for, left out for its author time.</summary>
	public static readonly RuleNumber WithoutRecord = new('Y', [], (int)Gamemodes.WithoutRecord.AnyTime, "",
		settings => settings.LeavesOutUnrecorded || settings.AnyTimeSetsRecord, settings => (int)settings.WithoutRecord,
		(settings, value) => settings.WithoutRecord = (WithoutRecord)value);

	/// <summary>1 when levels reported as broken count for the hunt's end.</summary>
	public static readonly RuleNumber EndCountsBroken = new('E', [], 1, "", settings => settings.EndLevels > 0,
		settings => settings.EndCountsBroken ? 1 : 0, (settings, _) => settings.EndCountsBroken = true);

	/// <summary>The place in <see cref="RunSettings.PenaltyMedals" /> of the medal whose time a skip costs.</summary>
	public static readonly RuleNumber PenaltyMedal = new('X', [], RunSettings.PenaltyMedals.Length, "",
		settings => CostsExtra(settings, PenaltyExtra.MedalTime),
		settings => Array.IndexOf(RunSettings.PenaltyMedals, settings.PenaltyMedal) + 1, (settings, value) =>
		{
			settings.PenaltyExtra = PenaltyExtra.MedalTime;
			settings.PenaltyMedal = RunSettings.PenaltyMedals[value - 1];
		});

	public static readonly RuleNumber PenaltyOfTimeLeft = new('N', [], _mostPercent, _percent,
		settings => CostsExtra(settings, PenaltyExtra.TimeLeft), settings => settings.PenaltyPercent,
		(settings, value) =>
		{
			settings.PenaltyExtra = PenaltyExtra.TimeLeft;
			settings.PenaltyPercent = value;
		});

	public static readonly RuleNumber PenaltyOfTimePassed = new('H', [], _mostPercent, _percent,
		settings => CostsExtra(settings, PenaltyExtra.TimePassed), settings => settings.PenaltyPercent,
		(settings, value) =>
		{
			settings.PenaltyExtra = PenaltyExtra.TimePassed;
			settings.PenaltyPercent = value;
		});

	/// <summary>All of them, in the order a rule code lists them.</summary>
	public static readonly RuleNumber[] All =
	[
		TimeLimit, Penalty, TimeGain, TimeCap, FreeSkips, EndTargets, EndLevels, Rerolls, Attempts, SnipeWindow,
		LevelTime, LevelTimeCap, QuotaShare, QuotaPlayers, UnbeatenMedal, EndCountsBroken, PenaltyMedal,
		PenaltyOfTimeLeft, PenaltyOfTimePassed, BeatenMedal, WithoutRecord, Teams, TeamSize
	];

	private static bool CostsExtra(RunSettings settings, PenaltyExtra extra)
	{
		return settings.Timed && settings.PenaltyExtra == extra;
	}

	private static bool Advances(RunSettings settings, LevelAdvance advance)
	{
		return settings.Multiplayer && settings.Advance == advance;
	}
}
