using System;
using System.Collections.Generic;
using System.Linq;
using AuthorTimeHunting.Community;
using AuthorTimeHunting.Gamemodes;
using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.Util;
using UnityEngine;

namespace AuthorTimeHunting.Recap;

/// <summary>The recap of the whole lobby after a multiplayer hunt, as the <see cref="LobbyRecapPage" /> shows it.</summary>
public class LobbyRecapView
{
	private const string _unknownName = "Unknown player";

	/// <summary>How many winners are named before only their number is.</summary>
	private const int _namedWinners = 2;

	/// <summary>
	///     Reads the standings out of the hunt's last <paramref name="message" />. <paramref name="names" /> has the name of
	///     everyone seen in the hunt, for who left before a level ended.
	/// </summary>
	public LobbyRecapView(
		CommunityMessage message,
		LobbyTally tally,
		IReadOnlyDictionary<ulong, string> names,
		IReadOnlyList<LobbyRecapLevel> levels,
		bool hasSnipe
	)
	{
		Levels = levels;
		Goal = message.Goal;
		ScoresPoints = message.ScoresPoints;
		HasTeams = message.HasTeams;
		KnowsFirsts = message.Firsts.Values.Any(firsts => firsts > 0);
		ShowsSnipes = hasSnipe && KnowsFirsts;
		Counts = ShownCounts();

		List<LobbyStanding> players = tally.Players.Select(player => player.SteamId)
			.Concat(message.Medals.Keys)
			.Concat(message.Points.Keys)
			.Distinct()
			.Select(steamId => Standing(steamId, message, tally, names))
			.ToList();

		foreach (LobbyStanding player in players)
		{
			player.Place = 1 + Ahead(player, players);
		}

		Players = players.OrderBy(player => player.Place)
			.ThenBy(player => player.Team)
			.ThenByDescending(player => player.Medals)
			.ThenByDescending(player => player.Firsts)
			.ThenBy(player => player.Name)
			.ToList();
		AddTitles();
		Headline = HeadlineOf(message);
		Ending = message.RanOutOfTime ? $"{message.Result}, time is up" : message.Result;
	}

	/// <summary>Everyone, the best first.</summary>
	public IReadOnlyList<LobbyStanding> Players { get; }

	public IReadOnlyList<LobbyRecapLevel> Levels { get; }

	/// <summary>The medal the hunt was after.</summary>
	public HuntMedal Goal { get; }

	public bool ScoresPoints { get; }

	public bool HasTeams { get; }

	/// <summary>Whether the host's ATH said who was first on the levels, which an older one does not.</summary>
	public bool KnowsFirsts { get; }

	public bool ShowsSnipes { get; }

	/// <summary>The counts' columns: the points where they decide, and the firsts and snipes only when they are known.</summary>
	public IReadOnlyList<LobbyCount> Counts { get; }

	/// <summary>What the lobby did together, or who won: "7 ATs for the lobby", "Alice wins with 34 points".</summary>
	public string Headline { get; }

	/// <summary>"12 levels played, time is up".</summary>
	public string Ending { get; }

	private static int CountOf(IReadOnlyDictionary<ulong, int> counts, ulong steamId)
	{
		return counts.TryGetValue(steamId, out int count) ? count : 0;
	}

	private static LobbyStanding Standing(
		ulong steamId,
		CommunityMessage message,
		LobbyTally tally,
		IReadOnlyDictionary<ulong, string> names
	)
	{
		LobbyRow seen = tally.Players.FirstOrDefault(player => player.SteamId == steamId);

		return new LobbyStanding
		{
			Name = seen?.Name ?? (names.TryGetValue(steamId, out string name) ? name : _unknownName),
			NameColour = seen?.NameColour ?? Color.Style.Text.Default,
			IsLocal = seen?.IsLocal == true,
			Team = CountOf(message.Teams, steamId),
			Medals = CountOf(message.Medals, steamId),
			Firsts = CountOf(message.Firsts, steamId),
			Finishes = tally.FinishesOf(steamId),
			Points = CountOf(message.Points, steamId),
		};
	}

	/// <summary>Whoever has the most gets the title, also two who are level. Nobody when nobody has any, or all have the same.</summary>
	private void AddTitle(Func<LobbyStanding, int> count, LobbyTitle title)
	{
		int most = Players.Select(count).DefaultIfEmpty(0).Max();
		List<LobbyStanding> holders = Players.Where(player => count(player) == most).ToList();

		if (most == 0 || holders.Count == Players.Count)
		{
			return;
		}

		holders.ForEach(holder => holder.Titles.Add(title));
	}

	private void AddTitles()
	{
		AddTitle(player => player.Medals, new LobbyTitle(UiIcon.Award, "Most medals", Color.Zeepkist.Medal.AuthorText));
		AddTitle(player => player.Finishes, new LobbyTitle(UiIcon.Repeat, "Most finishes", Color.Style.Status.Info));

		if (KnowsFirsts)
		{
			AddTitle(player => player.Firsts, new LobbyTitle(UiIcon.Flag, "Most firsts", Color.Zeepkist.Medal.Gold));
		}

		if (!ShowsSnipes)
		{
			return;
		}

		AddTitle(player => player.Snipes, new LobbyTitle(UiIcon.Thief, "Most snipes", Color.Style.Status.Bad));
	}

	/// <summary>How many places are ahead of the player: other teams with more points, or players who did better.</summary>
	private int Ahead(LobbyStanding player, List<LobbyStanding> players)
	{
		if (HasTeams)
		{
			return players.Where(other => other.Points > player.Points).Select(other => other.Team).Distinct().Count();
		}

		return players.Count(other => Score(other).CompareTo(Score(player)) > 0);
	}

	private string HeadlineOf(CommunityMessage message)
	{
		if (!ScoresPoints)
		{
			return $"{message.TeamScore} {CommunityMessage.Plural(Goal)} for the lobby";
		}

		List<LobbyStanding> best = Players.Where(player => player.Place == 1 && player.Points > 0).ToList();
		List<string> winners = best.Select(player => HasTeams ? $"Team {player.Team}" : player.Name).Distinct().ToList();

		if (winners.Count == 0)
		{
			return "Nobody scored a point";
		}

		string points = UiNumbers.Noun(best[0].Points, "point");

		if (winners.Count == 1)
		{
			return $"{winners[0]} wins with {best[0].Points} {points}";
		}

		string shared = winners.Count > _namedWinners ? $"{winners.Count} winners" : string.Join(" and ", winners);

		return $"{shared} share the win with {best[0].Points} {points}";
	}

	private (int, int, int) Score(LobbyStanding player)
	{
		return (ScoresPoints ? player.Points : 0, player.Medals, player.Firsts);
	}

	private List<LobbyCount> ShownCounts()
	{
		List<LobbyCount> counts = [];

		if (ScoresPoints)
		{
			counts.Add(LobbyCount.Points);
		}

		counts.Add(LobbyCount.Medals);

		if (KnowsFirsts)
		{
			counts.Add(LobbyCount.Firsts);
		}

		if (ShowsSnipes)
		{
			counts.Add(LobbyCount.Snipes);
		}

		counts.Add(LobbyCount.Finishes);

		return counts;
	}
}
