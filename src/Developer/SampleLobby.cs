using System;
using System.Collections.Generic;
using System.Linq;
using AuthorTimeHunting.Community;
using AuthorTimeHunting.Duel;
using AuthorTimeHunting.Entities;
using AuthorTimeHunting.Gamemodes;
using AuthorTimeHunting.History;
using AuthorTimeHunting.Recap;
using AuthorTimeHunting.Util;
using UnityEngine;
using ZeepSDK.Level;

namespace AuthorTimeHunting.Developer;

/// <summary>A made-up lobby on a level, for the Animation Test's multiplayer Level Summary.</summary>
public static class SampleLobby
{
	/// <summary>The lobby after <paramref name="level" />, scored by <paramref name="rules" />. A broken one nobody finished.</summary>
	public static LobbyLevelView Of(Level level, RunSettings rules)
	{
		bool broken = level.LevelBroken;
		float target = (float)level.TargetTime;
		LobbyRow you = Row(level, "You", PlayerManager.Instance.GetChatColor(), broken ? 0f : target * 0.995f, 3);
		LobbyRow sniper = Row(level, "Sniper", SampleDuel.OpponentColor, broken ? 0f : target * 0.98f, 6);
		LobbyRow close = Row(level, "Unlucky", Color.Style.Status.Positive, broken ? 0f : target * 1.002f, 11);
		LobbyRow late = Row(level, "Late", Color.Style.Status.Close, broken ? 0f : target * 1.2f, 2);

		you.IsLocal = true;
		you.IsFirst = you.HasTarget;
		sniper.SnipeLeft = sniper.HasTarget ? TimeSpan.FromSeconds(3) : null;

		return new LobbyLevelView(
			[you, sniper, close, late, Row(level, "Newcomer", Color.Style.Text.Default, 0f, 0)],
			target,
			rules,
			broken
		);
	}

	/// <summary>The same players after a whole hunt by <paramref name="rules" /> on the levels of <paramref name="own" />.</summary>
	public static LobbyRecapView Recap(RunReportView own, RunSettings rules)
	{
		string[] names = ["You", "Sniper", "Unlucky", "Late", "Newcomer"];
		Color32[] colors =
		[
			PlayerManager.Instance.GetChatColor(), SampleDuel.OpponentColor, Color.Style.Status.Positive,
			Color.Style.Status.Close, Color.Style.Text.Default,
		];
		int[] medals = [6, 7, 3, 1, 0];
		int[] firsts = [5, 2, 2, 0, 0];
		int[] points = rules.HasTeams ? [93, 41, 93, 41, 93] : [58, 61, 29, 6, 0];
		List<LobbyRow> lobby = names.Select((name, i) => new LobbyRow
				{
					SteamId = (ulong)i + 1,
					Name = name,
					NameColour = colors[i],
					IsLocal = i == 0,
					Finishes = 11 - i * 2,
				}
			)
			.ToList();
		LobbyTally tally = new();
		CommunityMessage message = new()
		{
			Goal = HuntMedal.Author,
			Result = "12 levels played",
			RanOutOfTime = true,
			TeamScore = 9,
			ScoresPoints = rules.ScoresPoints,
			Medals = ById(medals),
			Firsts = ById(firsts),
			Points = rules.ScoresPoints ? ById(points) : [],
			Teams = rules.HasTeams ? ById([1, 2, 1, 2, 1]) : [],
		};

		tally.Note(new Level(LevelApi.CurrentLevel), lobby);

		return new LobbyRecapView(
			message,
			tally,
			new Dictionary<ulong, string>(),
			own.Levels.Select((level, i) => new LobbyRecapLevel(level, i % 4 == 3 ? null : lobby[i % 3])).ToList(),
			rules.HasSnipe
		);
	}

	private static Dictionary<ulong, int> ById(int[] counts)
	{
		return Enumerable.Range(0, counts.Length).ToDictionary(i => (ulong)i + 1, i => counts[i]);
	}

	private static LobbyRow Row(Level level, string name, Color32 colour, float best, int finishes)
	{
		return new LobbyRow
		{
			Name = name,
			NameColour = colour,
			Best = best,
			Medal = best > 0f ? level.FastestMedal(best) : null,
			HasTarget = best > 0f && level.MedalFor(best) == LevelStatus.Target,
			Finishes = best > 0f ? finishes : 0,
		};
	}
}
