using System.Collections.Generic;
using AuthorTimeHunting.UI.Toolkit;

namespace AuthorTimeHunting.Gamemodes;

/// <summary>
///     Classic ATH with the clock, the penalty and the free skips set by the player in the Play menu.
/// </summary>
public class CustomGamemode : IGamemode
{
	public int DurationMinutes { get; set; } = 60;

	public int PenaltySeconds { get; set; } = 300;

	public int FreeSkips { get; set; } = 1;
	public string Id => "custom";

	public string DisplayName => "Custom";

	public string Description => "Beat as many author times as you can, with the clock, the penalty and the free skips you set.";

	public string Tagline => "Your clock, your penalty, your skips.";

	public UiIcon Icon => UiIcon.Sliders;

	public IReadOnlyList<string> Rules =>
	[
		$"You get {DurationMinutes} minutes.",
		"When the clock hits zero mid-run, you are in overtime: finish under the author time to still take it. " +
		"Once the author time is out of reach, or on a respawn, the hunt ends.",
		"Random workshop levels, drops included, none of them longer than a three minute author time.",
		"Beat the author time and the next level is drawn. That is the whole loop.",
		$"Beat only gold and you may skip on for free. So may {FreeSkips} skips of your choice.",
		$"Any skip after that costs {PenaltySeconds} seconds off the clock.",
		"No level is played twice in the same run."
	];

	public RunSettings CreateSettings()
	{
		return new RunSettings
		{
			DurationMs = DurationMinutes * 60000, PenaltyTimeMs = PenaltySeconds * 1000, FreeSkips = FreeSkips
		};
	}
}
