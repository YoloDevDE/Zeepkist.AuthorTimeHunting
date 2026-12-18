using System.Collections.Generic;
using AuthorTimeHunting.UI.Toolkit;

namespace AuthorTimeHunting.Gamemodes;

/// <summary>
///     A hunt for apex medals, the fastest of the medals GTR calculates from everyone's records.
/// </summary>
public class ApexGamemode : IGamemode
{
	private const int _durationSeconds = 3600;

	private const int _penaltySeconds = 300;

	public string Id => "apex";

	public string DisplayName => "Apex";

	public string Description => "Beat the apex medal on random levels - the top medal, past the author time.";

	public string Tagline => "Beat the apex medal.";

	public UiIcon Icon => UiIcon.None;

	public IReadOnlyList<string> Rules =>
	[
		$"You get {_durationSeconds / 60} minutes.",
		"When the clock hits zero mid-run, you are in overtime: finish under the target to still take it.",
		"Random workshop levels that GTR has apex medals for.",
		"Beat the apex time and the next level is drawn.",
		"Beat only the expert medal and you may skip on for free. So may the first skip of the run.",
		$"Any skip after that costs {_penaltySeconds / 60} minutes off the clock.",
		"No level is played twice in the same run."
	];

	public RunSettings CreateSettings()
	{
		return new RunSettings
		{
			DurationMs = _durationSeconds * 1000,
			PenaltyTimeMs = _penaltySeconds * 1000,
			Goal = HuntMedal.Apex,
			Pool = LevelPool.WithMedals
		};
	}
}
