using System.Collections.Generic;
using AuthorTimeHunting.UI.Toolkit;

namespace AuthorTimeHunting.Gamemodes;

/// <summary>
///     A short clock that every author time fills back up and every skip drains: the hunt lasts as long as the
///     player keeps it alive.
/// </summary>
public class SurvivalGamemode : IGamemode
{
	private const int _durationSeconds = 900;

	private const int _bonusSeconds = 180;

	private const int _penaltySeconds = 120;

	public string Id => "survival";

	public string DisplayName => "Survival";

	public string Description => "Every author time buys you more time. Keep the clock alive as long as you can.";

	public string Tagline => "15 minutes. Every AT buys more.";

	public UiIcon Icon => UiIcon.None;

	public IReadOnlyList<string> Rules =>
	[
		$"You start with {_durationSeconds / 60} minutes.",
		$"Beat the author time and {_bonusSeconds / 60} minutes go back on the clock - " +
		$"but it never holds more than {_durationSeconds / 60}.",
		"When the clock hits zero, the hunt is over - even in the middle of a run.",
		"Random workshop levels, drops included, none of them longer than a three minute author time.",
		"Beat only gold and you may skip on for free.",
		$"Any other skip costs {_penaltySeconds / 60} minutes off the clock.",
		"No level is played twice in the same run."
	];

	public RunSettings CreateSettings()
	{
		return new RunSettings
		{
			DurationMs = _durationSeconds * 1000,
			PenaltyTimeMs = _penaltySeconds * 1000,
			TargetBonusMs = _bonusSeconds * 1000,
			FreeSkips = 0,
			Overtime = false
		};
	}
}
