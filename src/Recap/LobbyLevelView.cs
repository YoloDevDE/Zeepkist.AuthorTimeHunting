using System;
using System.Collections.Generic;
using System.Linq;
using AuthorTimeHunting.Gamemodes;
using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.Util;
using UnityEngine;

namespace AuthorTimeHunting.Recap;

/// <summary>How the whole lobby did on the level that just ended, fastest first, with who stood out.</summary>
public class LobbyLevelView
{
	/// <summary>How many titles there are at most, so each stays something special.</summary>
	private const int _maxTitles = 3;

	/// <summary>How many finishes are worth a title, and how near the target a miss is close, as a share of its time.</summary>
	private const int _manyFinishes = 3;

	private const double _closeShare = 0.05d;

	/// <summary>
	///     Sorts the lobby and scores it by the hunt's <paramref name="rules" />, which are null while they are not known.
	///     A level written off scores nothing.
	/// </summary>
	public LobbyLevelView(IEnumerable<LobbyRow> lobby, double target, RunSettings rules, bool broken)
	{
		Rows = lobby.OrderBy(row => row.Best > 0f ? row.Best : float.MaxValue).ThenBy(row => row.Name).ToList();
		Medalists = Rows.Count(row => row.HasTarget);
		ScoresPoints = rules?.ScoresPoints == true;

		if (ScoresPoints && !broken)
		{
			Score(rules);
		}

		AddTitles(target);
	}

	public IReadOnlyList<LobbyRow> Rows { get; }

	/// <summary>How many of the lobby have the target.</summary>
	public int Medalists { get; }

	public bool ScoresPoints { get; }

	private static string CloseText(LobbyRow row, double target)
	{
		return $"SO CLOSE  {TimeFormatter.FormatDelta(row.Best - target)}";
	}

	private static bool IsClose(LobbyRow row, double target)
	{
		return !row.HasTarget && row.Best > 0f && row.Best <= target * (1d + _closeShare);
	}

	private static string SniperText(TimeSpan left)
	{
		return $"SNIPER  {(int)Math.Ceiling(left.TotalSeconds)} s left";
	}

	/// <summary>The rarest first, until there are enough.</summary>
	private void AddTitles(double target)
	{
		List<(LobbyRow Row, LobbyTitle Title)> titles = [];

		titles.AddRange(
			Rows.Where(row => row.IsFirst)
				.Take(1)
				.Select(row => (row, new LobbyTitle(UiIcon.Flag, "FIRST MEDAL", Color.Zeepkist.Medal.Gold)))
		);
		titles.AddRange(
			Rows.Where(row => row.SnipeLeft != null)
				.OrderBy(row => row.SnipeLeft)
				.Take(1)
				.Select(row => (row, new LobbyTitle(UiIcon.Thief, SniperText(row.SnipeLeft.Value), Color.Style.Status.Bad)))
		);
		titles.AddRange(
			Rows.Where(row => IsClose(row, target))
				.Take(1)
				.Select(row => (row, new LobbyTitle(UiIcon.Bullseye, CloseText(row, target), Color.Style.Status.Close)))
		);
		titles.AddRange(
			Rows.Where(HasMostFinishes)
				.Select(row => (row, new LobbyTitle(UiIcon.Repeat, "MOST FINISHES", Color.Style.Status.Info)))
		);

		foreach ((LobbyRow row, LobbyTitle title) in titles.Take(_maxTitles))
		{
			row.Titles.Add(title);
		}
	}

	/// <summary>Whether the player finished more than a few times and more often than anyone else, of whom someone did too.</summary>
	private bool HasMostFinishes(LobbyRow row)
	{
		return row.Finishes >= _manyFinishes && Rows.Any(other => other != row && other.Finishes > 0) &&
		       Rows.All(other => other == row || other.Finishes < row.Finishes);
	}

	private void Score(RunSettings rules)
	{
		List<LobbyRow> placed = Rows.Where(row => row.HasTarget).ToList();

		for (int place = 0; place < placed.Count; place++)
		{
			placed[place].Points = rules.PointsFor(place, placed.Count);
		}
	}
}
