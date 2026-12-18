using System.Collections.Generic;
using AuthorTimeHunting.UI.Toolkit;

namespace AuthorTimeHunting.Gamemodes;

/// <summary>
///     The main hunt: an hour, random levels, five minutes off for every skip that did not earn a medal, and
///     overtime for the attempt the clock runs out on.
/// </summary>
public class NormalGamemode : IGamemode
{
	private const int _durationSeconds = 3600;

	private const int _penaltySeconds = 300;

	public string Id => "normal";

	public string DisplayName => "Normal";

	public string Description => "Collect as many author medals as you can before the clock runs out.";

	public string Tagline => "An hour. Overtime when the clock runs out.";

	public UiIcon Icon => UiIcon.Stopwatch;

	public IReadOnlyList<string> Rules =>
	[
		$"You get {_durationSeconds / 60} minutes.",
		"When the clock hits zero mid-run, you are in overtime: finish under the author time to still take it. " +
		"Once the author time is out of reach, or on a respawn, the hunt ends.",
		"Random workshop levels, drops included, none of them longer than a three minute author time.",
		"Beat the author time and the next level is drawn. That is the whole loop.",
		"Beat only gold and you may skip on for free. So may the first skip of the run.",
		$"Any skip after that costs {_penaltySeconds / 60} minutes off the clock.",
		"No level is played twice in the same run."
	];

	public RunSettings CreateSettings()
	{
		return new RunSettings { DurationMs = _durationSeconds * 1000, PenaltyTimeMs = _penaltySeconds * 1000 };
	}
}
