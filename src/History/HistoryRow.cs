using System.Collections.Generic;
using AuthorTimeHunting.Gamemodes;
using AuthorTimeHunting.Trophies;

namespace AuthorTimeHunting.History;

/// <summary>One past run, as the History lists it.</summary>
public readonly struct HistoryRow
{
	public HistoryRow(
		RunRecord record,
		string when,
		string gamemode,
		HuntMedal goal,
		int authorMedals,
		int goldMedals,
		int penalties,
		string levels,
		string driven,
		bool isCurrent,
		IReadOnlyList<TrophyKind> trophies
	)
	{
		Record = record;
		Goal = goal;
		When = when;
		Gamemode = gamemode;
		Levels = levels;
		Driven = driven;
		IsCurrent = isCurrent;
		AuthorMedals = authorMedals;
		GoldMedals = goldMedals;
		Penalties = penalties;
		Trophies = trophies;
	}

	/// <summary>The medal the run hunted, which <see cref="AuthorMedals" /> counts.</summary>
	public HuntMedal Goal { get; }

	/// <summary>How many of the run's goal medal it took, author times or not.</summary>
	public int AuthorMedals { get; }

	public int GoldMedals { get; }

	public int Penalties { get; }

	public RunRecord Record { get; }

	public string When { get; }
	public string Gamemode { get; }
	public string Levels { get; }
	public string Driven { get; }

	public bool IsCurrent { get; }

	/// <summary>The trophies the run earned, without its stats, the rarest first.</summary>
	public IReadOnlyList<TrophyKind> Trophies { get; }
}
