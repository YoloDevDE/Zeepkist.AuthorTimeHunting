using System.Collections.Generic;
using AuthorTimeHunting.UI.Toolkit;

namespace AuthorTimeHunting.Gamemodes;

/// <summary>
///     A hunt for the author times nobody has beaten: levels whose world record is still slower than the author.
/// </summary>
public class UnbeatenGamemode : IGamemode
{
	private const int _durationSeconds = 3600;

	private const int _penaltySeconds = 300;

	public string Id => "unbeaten";

	public string DisplayName => "Unbeaten AT";

	public string Description => "Be the first to beat author times nobody has beaten yet - as many as you can.";

	public string Tagline => "Author times nobody has beaten.";

	public UiIcon Icon => UiIcon.None;

	public IReadOnlyList<string> Rules =>
	[
		$"You get {_durationSeconds / 60} minutes.",
		"When the clock hits zero mid-run, you are in overtime: finish under the target to still take it.",
		"Random workshop levels whose world record on GTR is still slower than the author time.",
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
			Pool = LevelPool.UnbeatenAuthor
		};
	}
}
