using System.Collections.Generic;
using System.Linq;
using AuthorTimeHunting.Entities;
using AuthorTimeHunting.States.Ath;
using AuthorTimeHunting.UI.Toolkit;

namespace AuthorTimeHunting.Trophies;

/// <summary>The trophies only a multiplayer hunt can earn: for who was there, and for what the player did among them.</summary>
public static class LobbyAwards
{
	/// <summary>How many players make friends, and how many a party, the player included.</summary>
	public const int Friends = 4;

	public const int Party = 10;

	/// <summary>How many levels it takes to be a sniper, or to have drawn first blood.</summary>
	public const int Habit = 5;

	/// <summary>The ones for being there, whatever the levels are.</summary>
	public static void AddAttendance(List<RunAward> awards, IReadOnlyList<Level> levels)
	{
		int most = levels.Select(level => level.LobbySize).DefaultIfEmpty(0).Max();

		AddCrowd(awards, TrophyCatalog.BlockParty, most, Party);
		AddCrowd(awards, TrophyCatalog.FriendsForever, most, Friends);
	}

	/// <summary>The ones for what the player did, on levels raced by enough players to mean something.</summary>
	public static void AddEarned(List<RunAward> awards, AthCtx ctx)
	{
		List<Level> levels = ctx.Levels.Where(level => level.LobbySize >= Friends).ToList();

		AddLevels(
			awards,
			TrophyCatalog.FullHouse,
			"everyone in the lobby took",
			levels.Where(level => level.TakenByAll).ToList(),
			1
		);
		AddLevels(
			awards,
			TrophyCatalog.Sniper,
			"taken after someone else",
			levels.Where(level => level.MedalPlace > 1).ToList(),
			Habit
		);
		AddLevels(
			awards,
			TrophyCatalog.FirstBlood,
			"taken before anyone else",
			levels.Where(level => level.MedalPlace == 1).ToList(),
			Habit
		);

		if (!ctx.CarriedLobby || levels.Count == 0)
		{
			return;
		}

		awards.Add(
			new RunAward(
				TrophyCatalog.TheCarry,
				UiNumbers.Text(ctx.AuthorMedals),
				$"{UiNumbers.Noun(ctx.AuthorMedals, "medal")}, the most in the lobby",
				"",
				[],
				TrophyCatalog.ColorOf(TrophyCatalog.TheCarry.Tier)
			)
		);
	}

	private static void AddCrowd(List<RunAward> awards, TrophyKind kind, int players, int needed)
	{
		if (players < needed)
		{
			return;
		}

		awards.Add(new RunAward(kind, UiNumbers.Text(players), "players in the hunt", "", [], TrophyCatalog.ColorOf(kind.Tier)));
	}

	private static void AddLevels(List<RunAward> awards, TrophyKind kind, string caption, List<Level> levels, int needed)
	{
		if (levels.Count < needed)
		{
			return;
		}

		awards.Add(
			new RunAward(
				kind,
				UiNumbers.Text(levels.Count),
				$"{UiNumbers.Noun(levels.Count, "level")} {caption}",
				"",
				levels.Select(level => level.LevelUid).ToList(),
				TrophyCatalog.ColorOf(kind.Tier)
			)
		);
	}
}
