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

		if (before.Level > 0 && now.Level > before.Level && !before.HasTarget)
		{
			return $"{name} skipped {before.LevelName}";
		}

		return null;
	}
}
