using System.Linq;
using AuthorTimeHunting.Entities;
using AuthorTimeHunting.RunBar;
using AuthorTimeHunting.Service;
using AuthorTimeHunting.States.Ath;
using AuthorTimeHunting.Util;
using UnityEngine;

namespace AuthorTimeHunting.Cards;

/// <summary>Respawns the player at a random moment of an attempt, on some of them, while its card is in play.</summary>
public class Gremlin(AthCtx hunt)
{
	/// <summary>How likely it strikes in an attempt.</summary>
	private const float _chance = 0.5f;

	/// <summary>Between which shares of the author time it strikes.</summary>
	private const float _earliest = 0.2f;

	private const float _latest = 0.8f;

	/// <summary>When in the attempt it strikes, or null when it does not.</summary>
	private double? _strikesAt;

	/// <summary>A new attempt begins.</summary>
	public void Arm()
	{
		bool active = hunt.Cards.On(hunt.LevelNumber).Any(card => card.Card.Effect == CardEffect.RandomRespawns);

		_strikesAt = null;

		if (!active || Random.value >= _chance)
		{
			return;
		}

		_strikesAt = hunt.CurrentLevel.AuthorTime * Random.Range(_earliest, _latest);
	}

	/// <summary>Never on a last attempt or on a level already taken, as a respawn there would cost more than time.</summary>
	public void Check()
	{
		Level level = hunt.CurrentLevel;

		if (_strikesAt == null || GameStateObserver.RunTime < _strikesAt || hunt.OnLastAttempt || hunt.Overtime
		    || level.TargetAcquired || GameStateObserver.IsGamePaused || !AutoRespawn.Respawn())
		{
			return;
		}

		_strikesAt = null;
		RunMessage.Show("The Gremlin got you", Color.Style.Status.Bad);
	}
}
