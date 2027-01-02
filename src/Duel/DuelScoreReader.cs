using System.Collections.Generic;
using System.Linq;
using AuthorTimeHunting.Entities;
using AuthorTimeHunting.RunBar;
using AuthorTimeHunting.Service;
using AuthorTimeHunting.States.Ath;

namespace AuthorTimeHunting.Duel;

/// <summary>Reads the player's own score, and what they are doing, from their hunt.</summary>
public static class DuelScoreReader
{
	/// <summary><paramref name="before" /> is the score read last, for the moment of the last target.</summary>
	public static DuelScore Read(AthCtx hunt, DuelScore before)
	{
		int spent = hunt.SpentMs;
		int targets = hunt.AuthorMedals;
		Level level = hunt.CurrentLevel;
		List<Level> past = hunt.Levels.Where(played => KindOf(played) != SkipKind.None).ToList();

		return new DuelScore
		{
			Targets = targets,
			Level = hunt.LevelNumber,
			SpentMs = spent,
			LastTargetMs = targets == before.Targets ? before.LastTargetMs : spent,
			Over = hunt.IsOver,
			Activity = ActivityOf(hunt),
			LevelName = level?.Name,
			LevelMs = level == null ? 0 : (int)level.GetPlayDuration().TotalMilliseconds,
			Attempt = level?.Attempt ?? 0,
			BestSeconds = level == null || level.PersonalBestTime < 0f ? 0f : level.PersonalBestTime,
			HasTarget = level?.TargetAcquired == true,
			Lives = hunt.Settings.LifeCount == 0 ? null : hunt.LivesLeft,
			Cards = CardsOf(hunt),
			Past = past.Select(KindOf).ToList(),
			PastMs = past.Select(TimeOf).ToList(),
			Readiness = before.Readiness,
			HasReports = before.HasReports,
			LobbyId = GameStateObserver.LobbyId,
		};
	}

	private static DuelActivity ActivityOf(AthCtx hunt)
	{
		if (hunt.IsOver)
		{
			return DuelActivity.Done;
		}

		if (hunt.IsPaused)
		{
			return DuelActivity.Paused;
		}

		if (hunt.CurrentLevel == null || !GameStateObserver.IsRacing)
		{
			return DuelActivity.Loading;
		}

		if (GameStateObserver.IsGamePaused)
		{
			return DuelActivity.InMenu;
		}

		return GameStateObserver.HasFinished ? DuelActivity.Finished : DuelActivity.Driving;
	}

	private static string CardsOf(AthCtx hunt)
	{
		List<string> cards = hunt.Cards.On(hunt.LevelNumber).Select(active => active.Card.Id).ToList();

		return cards.Count == 0 ? null : string.Join(" ", cards);
	}

	/// <summary>How a level went, or None while it is still open.</summary>
	private static SkipKind KindOf(Level level)
	{
		if (level.LevelBroken)
		{
			return SkipKind.Broken;
		}

		if (level.TargetAcquired)
		{
			return SkipKind.Author;
		}

		// The last life ends the hunt, but it is a life like the ones before.
		return level.LeftBy == SkipKind.EndsRun ? SkipKind.Life : level.LeftBy ?? SkipKind.None;
	}

	/// <summary>A broken level gives its time back.</summary>
	private static int TimeOf(Level level)
	{
		return level.LevelBroken ? 0 : (int)level.GetPlayDuration().TotalMilliseconds;
	}
}
