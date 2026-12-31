using System;
using System.Collections.Generic;
using System.Linq;

namespace AuthorTimeHunting.Ranking;

/// <summary>
///     Animates the live ranking: every row whose place changed since it was last written slides into its new one,
///     so a climb past a medal can be followed instead of the rows just jumping.
/// </summary>
public static class RankingMotion
{
	/// <summary>The moves going on, by the place of the row that is moving.</summary>
	private static readonly Dictionary<int, RankingMove> _moves = new();

	/// <summary>Where each row was, by its <see cref="RankingRow.Id" />, when the rows were last written.</summary>
	private static Dictionary<string, int> _places = new();

	/// <summary>Starts a move for every row of <paramref name="shown" /> that is in another place than last time.</summary>
	public static void Moved(List<GUI_OnlineLeaderboardPosition> rows, List<RankingRow> shown)
	{
		Dictionary<string, int> places = new();

		for (int place = 0; place < rows.Count && place < shown.Count; place++)
		{
			if (shown[place].IsEmpty)
			{
				continue;
			}

			places[shown[place].Id] = place;
			Follow(rows, place, shown[place]);
		}

		_places = places;
	}

	/// <summary>Takes every row to have been where its mirror image is, so the next writing moves them all.</summary>
	public static void Mirror()
	{
		int last = _places.Values.DefaultIfEmpty().Max();
		Dictionary<string, int> mirrored = _places.ToDictionary(row => row.Key, row => last - row.Value);

		Stop();
		_places = mirrored;
	}

	public static void Animate()
	{
		foreach (KeyValuePair<int, RankingMove> move in _moves.ToList())
		{
			if (move.Value.Done)
			{
				move.Value.Restore();
				_moves.Remove(move.Key);
				continue;
			}

			move.Value.Step();
		}
	}

	/// <summary>Puts every moving row back in its place at once, for rows the ranking no longer writes.</summary>
	public static void Stop()
	{
		foreach (RankingMove move in _moves.Values)
		{
			move.Restore();
		}

		_moves.Clear();
		_places.Clear();
	}

	/// <summary>
	///     Keeps a move going while its row stays in its place, ends one whose place another row took, and starts one
	///     for a row that came from elsewhere.
	/// </summary>
	private static void Follow(List<GUI_OnlineLeaderboardPosition> rows, int place, RankingRow row)
	{
		bool moving = _moves.TryGetValue(place, out RankingMove move);

		if (moving && move.Id == row.Id)
		{
			return;
		}

		if (moving)
		{
			move.Restore();
			_moves.Remove(place);
		}

		if (!_places.TryGetValue(row.Id, out int was) || was == place)
		{
			return;
		}

		_moves[place] = new RankingMove(rows[place], rows[Math.Min(was, rows.Count - 1)], row.Id);
	}
}
