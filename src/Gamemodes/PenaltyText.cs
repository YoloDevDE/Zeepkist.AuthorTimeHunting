using AuthorTimeHunting.Util;

namespace AuthorTimeHunting.Gamemodes;

/// <summary>What a skip costs by the rules, in words: the fixed time, the extra on top, or both.</summary>
public static class PenaltyText
{
	/// <summary>"05:00", "01:00 + AT", "10% of the time left".</summary>
	public static string Short(RunSettings settings)
	{
		string medal = RunSettings.LabelOf(settings.PenaltyMedal);

		return Joined(settings, TimeFormatter.FormatDuration(settings.PenaltyTimeMs), " + ", medal);
	}

	/// <summary>"5 minutes", "1 minute and the level's author time", "10% of the time left".</summary>
	public static string Long(RunSettings settings)
	{
		string medal = $"the level's {MedalTime(settings.PenaltyMedal)}";

		return Joined(settings, GamemodeRules.Span(settings.PenaltyTimeMs), " and ", medal);
	}

	private static string Joined(RunSettings settings, string time, string link, string medal)
	{
		string extra = settings.PenaltyExtra switch
		{
			PenaltyExtra.MedalTime => medal,
			PenaltyExtra.TimeLeft => $"{settings.PenaltyPercent}% of the time left",
			PenaltyExtra.TimePassed => $"{settings.PenaltyPercent}% of the time passed",
			_ => ""
		};

		if (extra.Length == 0)
		{
			return time;
		}

		return settings.PenaltyTimeMs > 0 ? time + link + extra : extra;
	}

	/// <summary>"author time", "gold time".</summary>
	private static string MedalTime(HuntMedal medal)
	{
		return medal == HuntMedal.Author ? "author time" : $"{RunSettings.NameOf(medal).ToLowerInvariant()} time";
	}
}
