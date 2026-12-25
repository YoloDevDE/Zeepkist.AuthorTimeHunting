using AuthorTimeHunting.Entities;
using AuthorTimeHunting.Gamemodes;

namespace AuthorTimeHunting.UI.Views;

/// <summary>One past run, as the five columns the history tab shows.</summary>
public readonly struct HistoryRow
{
	public HistoryRow(RunRecord record, string when, string gamemode, HuntMedal goal, int authorMedals, int goldMedals,
		int penalties, string levels, string driven, bool isCurrent)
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
}
