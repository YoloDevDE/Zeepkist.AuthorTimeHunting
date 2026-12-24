using System.Collections.Generic;
using AuthorTimeHunting.UI.Toolkit;

namespace AuthorTimeHunting.Gamemodes;

/// <summary>
///     ATH as it has always been: an hour, random levels, five minutes off for every skip that did not earn a
///     medal, and the hunt ends the moment the clock does.
/// </summary>
public class ClassicGamemode : IGamemode
{
	private const int _durationSeconds = 3600;

	private const int _penaltySeconds = 300;

	public string Id => "classic";

	public string DisplayName => "Classic";

	public string Description =>
		"The original hunt: beat as many author times as you can - zero on the clock ends it on the spot.";

	public string Tagline => "An hour. Zero is zero.";

	public UiIcon Icon => UiIcon.Hourglass;

	public IReadOnlyList<string> Rules =>
	[
		$"You get {_durationSeconds / 60} minutes.",
		"When the clock hits zero, the hunt is over - even in the middle of a run.",
		"Random workshop levels, drops included, none of them longer than a three minute author time.",
		"Beat the author time and the next level is drawn. That is the whole loop.",
		"Beat only gold and you may skip on for free. So may the first skip of the run.",
		$"Any skip after that costs {_penaltySeconds / 60} minutes off the clock.",
		"No level is played twice in the same run."
	];

	public RunSettings CreateSettings()
	{
		return new RunSettings { DurationMs = _durationSeconds * 1000, PenaltyTimeMs = _penaltySeconds * 1000, Overtime = false };
	}
}
