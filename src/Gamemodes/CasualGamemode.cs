using System.Collections.Generic;
using AuthorTimeHunting.UI.Toolkit;

namespace AuthorTimeHunting.Gamemodes;

/// <summary>
///     ATH on the lobby's own playlist, at your own pace: no clock and free skips unless the player turns the clock on.
/// </summary>
public class CasualGamemode : IGamemode
{
	public bool Clock { get; set; }

	public int DurationMinutes { get; set; } = 60;

	public int PenaltySeconds { get; set; } = 300;

	public int FreeSkips { get; set; } = 1;

	public string Id => "casual";

	public string DisplayName => "Casual";

	public string Description => "Grind the author times of a playlist you picked. No clock unless you want one.";

	public string Tagline => "Your playlist, no clock.";

	public UiIcon Icon => UiIcon.Playlist;

	public IReadOnlyList<string> Rules => Clock ? TimedRules() : UntimedRules();

	public RunSettings CreateSettings()
	{
		if (!Clock)
		{
			return new RunSettings { RandomPlaylist = false, RejectDuplicateLevels = false };
		}

		return new RunSettings
		{
			DurationMs = DurationMinutes * 60000,
			PenaltyTimeMs = PenaltySeconds * 1000,
			FreeSkips = FreeSkips,
			RandomPlaylist = false,
			RejectDuplicateLevels = false
		};
	}

	private static IReadOnlyList<string> UntimedRules()
	{
		return
		[
			"The levels come from the lobby's playlist, in its order. Set it before you start.",
			"There is no clock. The hunt ends with the last level of the playlist, or when you end it.",
			"Beat the author time and the next level loads.",
			"Every skip is free."
		];
	}

	private IReadOnlyList<string> TimedRules()
	{
		return
		[
			"The levels come from the lobby's playlist, in its order. Set it before you start.",
			$"You get {DurationMinutes} minutes. The hunt also ends with the last level of the playlist.",
			"Beat the author time and the next level loads.",
			$"Beat only gold and you may skip on for free. So may {FreeSkips} skips of your choice.",
			$"Any skip after that costs {PenaltySeconds} seconds off the clock."
		];
	}
}
