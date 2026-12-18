using System.Collections.Generic;
using AuthorTimeHunting.UI.Toolkit;

namespace AuthorTimeHunting.Gamemodes;

/// <summary>
///     A hunt for expert medals, the step between the author time and the apex medal.
/// </summary>
public class ExpertGamemode : IGamemode
{
	private const int _durationSeconds = 3600;

	private const int _penaltySeconds = 300;

	public string Id => "expert";

	public string DisplayName => "Expert";

	public string Description => "Beat the expert medal on random levels - a step past the author time.";

	public string Tagline => "Beat the expert medal.";

	public UiIcon Icon => UiIcon.None;

	public IReadOnlyList<string> Rules =>
	[
		$"You get {_durationSeconds / 60} minutes.",
		"When the clock hits zero mid-run, you are in overtime: finish under the target to still take it.",
		"Random workshop levels that GTR has expert medals for.",
		"Beat the expert time and the next level is drawn.",
		"Beat only the author time and you may skip on for free. So may the first skip of the run.",
		$"Any skip after that costs {_penaltySeconds / 60} minutes off the clock.",
		"No level is played twice in the same run."
	];

	public RunSettings CreateSettings()
	{
		return new RunSettings
		{
			DurationMs = _durationSeconds * 1000,
			PenaltyTimeMs = _penaltySeconds * 1000,
			Goal = HuntMedal.Expert,
			Pool = LevelPool.WithMedals
		};
	}
}
