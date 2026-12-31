using System;
using AuthorTimeHunting.Entities;
using AuthorTimeHunting.Gamemodes;
using AuthorTimeHunting.Recap;
using AuthorTimeHunting.Util;
using UnityEngine;

namespace AuthorTimeHunting.Developer;

/// <summary>A made-up lobby on a level, for the Animation Test's multiplayer Level Summary.</summary>
public static class SampleLobby
{
	/// <summary>The lobby after <paramref name="level" />, scored by <paramref name="rules" />. A broken one nobody finished.</summary>
	public static LobbyLevelView Of(Level level, RunSettings rules)
	{
		bool broken = level.LevelBroken;
		float target = (float)level.TargetTime;
		LobbyRow you = Row(level, "You", Color.Style.Text.Yours, broken ? 0f : target * 0.995f, 3);
		LobbyRow sniper = Row(level, "Sniper", Color.Style.Status.Overtime, broken ? 0f : target * 0.98f, 6);
		LobbyRow close = Row(level, "Unlucky", Color.Style.Status.Positive, broken ? 0f : target * 1.002f, 11);
		LobbyRow late = Row(level, "Late", Color.Style.Status.Close, broken ? 0f : target * 1.2f, 2);

		you.IsLocal = true;
		you.IsFirst = you.HasTarget;
		sniper.SnipeLeft = sniper.HasTarget ? TimeSpan.FromSeconds(3) : null;

		return new LobbyLevelView([you, sniper, close, late, Row(level, "Newcomer", Color.Style.Text.Default, 0f, 0)], target,
			rules, broken);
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
			Finishes = best > 0f ? finishes : 0
		};
	}
}
