using System.Collections.Generic;
using System.Linq;
using AuthorTimeHunting.Cards;
using AuthorTimeHunting.States.Ath;

namespace AuthorTimeHunting.Duel;

/// <summary>
///     The cards of a duel: bad ones to throw at the opponent for a level taken, and good ones for oneself for a level lost
///     while behind. None of them changes which levels come up, as both players hunt the same ones.
/// </summary>
public static class DuelCards
{
	/// <summary>What everyone can throw.</summary>
	private static readonly string[] _light = ["raised-bar", "rush", "few-shots", "gremlin"];

	/// <summary>What the leader cannot throw.</summary>
	private static readonly string[] _heavy = ["high-bar", "wild-card", "heartbreaker"];

	private static readonly string[] _own = ["breather", "holiday", "extra-time", "clean-slate", "extra-life"];

	/// <summary>Three cards after a level, or none when nothing is to be dealt.</summary>
	public static List<HuntCard> Deal(bool taken, AthCtx hunt, IReadOnlyList<DuelRival> rivals)
	{
		List<DuelScore> scores = rivals.Where(rival => !rival.Gone && !rival.Score.Over).Select(rival => rival.Score).ToList();

		if (scores.Count == 0)
		{
			return [];
		}

		if (taken)
		{
			return HuntCards.Deal(Thrown(hunt, scores));
		}

		return scores.Any(score => score.Targets > hunt.AuthorMedals) ? HuntCards.Deal(Own(hunt)) : [];
	}

	public static bool CanBeThrown(HuntCard card)
	{
		return card != null && (_light.Contains(card.Id) || _heavy.Contains(card.Id));
	}

	/// <summary>The opponent's last life is safe, so there is no card against it.</summary>
	private static IEnumerable<HuntCard> Thrown(AthCtx hunt, List<DuelScore> scores)
	{
		bool leads = scores.All(score => score.Targets < hunt.AuthorMedals);
		bool lastLife = scores.All(score => score.Lives <= 1);

		return (leads ? _light : _light.Concat(_heavy)).Select(HuntCards.Of)
			.Where(card => card.Effect != CardEffect.LoseLife || !lastLife)
			.Where(card => CardEffects.Fits(card.Effect, hunt.Settings, hunt.Cards, 0));
	}

	private static IEnumerable<HuntCard> Own(AthCtx hunt)
	{
		return _own.Select(HuntCards.Of)
			.Where(card => CardEffects.Fits(card.Effect, hunt.NextRules, hunt.Cards, hunt.LevelNumber + 1));
	}
}
