using System.Collections.Generic;
using AuthorTimeHunting.UI.Toolkit;

namespace AuthorTimeHunting.Gamemodes;

/// <summary>
///     A hunt on levels nobody has a record on yet.
/// </summary>
public class UnchartedGamemode : IGamemode
{
	private const int _durationSeconds = 3600;

	private const int _penaltySeconds = 300;

	public string Id => "uncharted";

	public string DisplayName => "Uncharted";

	public string Description => "Levels nobody has driven yet. No replays, no ghosts, just you and the author time.";

	public string Tagline => "Levels nobody has a record on.";

	public UiIcon Icon => UiIcon.None;

	public IReadOnlyList<string> Rules =>
	[
		$"You get {_durationSeconds / 60} minutes.",
		"When the clock hits zero mid-run, you are in overtime: finish under the target to still take it.",
		"Random workshop levels without a single record on GTR.",
		"Beat the author time and the next level is drawn.",
		"Beat only gold and you may skip on for free. So may the first skip of the run.",
		$"Any skip after that costs {_penaltySeconds / 60} minutes off the clock.",
		"No level is played twice in the same run."
	];

	public RunSettings CreateSettings()
	{
		return new RunSettings
		{
			DurationMs = _durationSeconds * 1000,
			PenaltyTimeMs = _penaltySeconds * 1000,
			Goal = HuntMedal.Author,
			Pool = LevelPool.NoRecords
		};
	}
}
