using System.Linq;
using AuthorTimeHunting.RunBar;
using AuthorTimeHunting.Sound;

namespace AuthorTimeHunting.Duel;

/// <summary>What is worth saying out loud between two scores of another player.</summary>
public static class DuelNews
{
	/// <summary>"Akane is ready", "Akane took Skyline (3)" or "Akane skipped Skyline", or null when there is no news.</summary>
	public static string Of(string name, DuelScore before, DuelScore now)
	{
		if (before.Readiness == DuelReadiness.NotReady && now.Readiness == DuelReadiness.Ready)
		{
			return $"{name} is ready";
		}

		if (now.Targets > before.Targets)
		{
			return $"{name} took {now.LevelName} ({now.Targets})";
		}

		if (now.Lives < before.Lives)
		{
			return $"{name} lost a life ({now.Lives} left)";
		}

		// A lost life was news already, when the level was left.
		bool costLife = now.Past.LastOrDefault() == SkipKind.Life;

		if (before.Level > 0 && now.Level > before.Level && !before.HasTarget && !costLife)
		{
			return $"{name} skipped {before.LevelName}";
		}

		return null;
	}

	/// <summary>The sound for it, or null. <paramref name="endTargets" /> is how many targets win the duel, 0 for no number.</summary>
	public static AthSound? SoundOf(DuelScore before, DuelScore now, int endTargets)
	{
		if (now.Targets > before.Targets)
		{
			return now.Targets == endTargets - 1 ? AthSound.RivalMatchPoint : AthSound.RivalMedal;
		}

		return before.Lives > 0 && now.Lives == 0 ? AthSound.RivalOut : null;
	}
}
