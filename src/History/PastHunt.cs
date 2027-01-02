using AuthorTimeHunting.Gamemodes;

namespace AuthorTimeHunting.History;

/// <summary>A hunt from the records, made ready to be looked at again.</summary>
public static class PastHunt
{
	/// <summary>Its report. Its code gives its rules back, so they need not be stored with it.</summary>
	public static RunReportView Report(RunRecord record)
	{
		GamemodeRegistry registry = Plugin.Instance.Services.Gamemodes;
		RunSettings settings = registry.ParseCode(record.RuleCode);
		bool preset = settings != null && registry.Recognize(settings) != null;

		return RunReportView.FromRecord(record)
			.WithEnding(record.RanOutOfTime)
			.WithRules(record.Gamemode, record.RuleCode, preset, settings);
	}
}
