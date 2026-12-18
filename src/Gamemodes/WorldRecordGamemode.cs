using System.Collections.Generic;
using AuthorTimeHunting.UI.Toolkit;

namespace AuthorTimeHunting.Gamemodes;

/// <summary>
///     A hunt for world records: random levels with a record on GTR, and the record is the time to beat.
/// </summary>
public class WorldRecordGamemode : IGamemode
{
	private const int _durationSeconds = 3600;

	private const int _penaltySeconds = 300;

	public string Id => "world-record";

	public string DisplayName => "World Record";

	public string Description => "Beat the world record on random levels. The hardest hunt there is.";

	public string Tagline => "Beat the world record.";

	public UiIcon Icon => UiIcon.None;

	public IReadOnlyList<string> Rules =>
	[
		$"You get {_durationSeconds / 60} minutes.",
		"When the clock hits zero mid-run, you are in overtime: finish under the target to still take it.",
		"Random workshop levels that GTR has a world record and medals for.",
		"Beat the world record and the next level is drawn.",
		"Beat only the apex medal and you may skip on for free. So may the first skip of the run.",
		$"Any skip after that costs {_penaltySeconds / 60} minutes off the clock.",
		"No level is played twice in the same run."
	];

	public RunSettings CreateSettings()
	{
		return new RunSettings
		{
			DurationMs = _durationSeconds * 1000,
			PenaltyTimeMs = _penaltySeconds * 1000,
			Goal = HuntMedal.WorldRecord,
			Pool = LevelPool.WithMedals
		};
	}
}
