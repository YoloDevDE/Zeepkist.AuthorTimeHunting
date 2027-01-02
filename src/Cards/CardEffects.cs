using System;
using AuthorTimeHunting.Gamemodes;

namespace AuthorTimeHunting.Cards;

/// <summary>What each card changes in the rules of a level, and when it would change anything at all.</summary>
public static class CardEffects
{
	public const int ShortSeconds = 30;

	public const int LongSeconds = 60;

	public const int ManyRecords = 50;

	public const int FewRecords = 5;

	public const int MoreMinutes = 3;

	public const int LessMinutes = 2;

	public const int Attempts = 5;

	/// <summary>How many of the next cards count for twice as many levels.</summary>
	public const int DoubledCards = 3;

	/// <summary>How many levels are collected before cards are dealt. The majority of them makes the cards good or bad.</summary>
	public const int LevelsPerDeal = 3;

	/// <summary>How many levels a hunt with cards plays before its target gets one medal harder.</summary>
	public const int LevelsPerMedal = 5;

	/// <summary>
	///     A copy of the rules with the card in play. Two cards about the same thing do not add up to an empty pool of
	///     levels: the later one wins.
	/// </summary>
	public static RunSettings Apply(CardEffect effect, RunSettings rules)
	{
		RunSettings changed = rules.Copy();

		switch (effect)
		{
			case CardEffect.EasierTarget:
				return WithTarget(changed, 1);

			case CardEffect.HarderTarget:
				return WithTarget(changed, -1);

			case CardEffect.ShortLevels:
				changed.LeastAuthorSeconds = 0;
				changed.MostAuthorSeconds = ShortSeconds;
				break;

			case CardEffect.LongLevels:
				changed.LeastAuthorSeconds = LongSeconds;
				changed.MostAuthorSeconds = 0;
				break;

			case CardEffect.PopularLevels:
				changed.LeastRecords = ManyRecords;
				changed.MostRecords = 0;
				break;

			case CardEffect.DesertedLevels:
				changed.LeastRecords = 0;
				changed.MostRecords = FewRecords;
				break;

			case CardEffect.MoreTime:
				changed.MinutesPerLevel += MoreMinutes;
				break;

			case CardEffect.LessTime:
				changed.MinutesPerLevel = Math.Max(1, changed.MinutesPerLevel - LessMinutes);
				break;

			case CardEffect.RandomTargets:
				changed.RandomTargets = true;
				break;

			case CardEffect.FewAttempts:
				changed.AttemptsPerLevel = Attempts;
				break;

			case CardEffect.NoPause:
				changed.PauseAllowed = false;
				break;
		}

		return changed;
	}

	/// <summary>Whether the card would do something on this level, under its rules and with the cards in hand.</summary>
	public static bool Fits(CardEffect effect, RunSettings rules, CardHand hand, int level)
	{
		return effect switch
		{
			CardEffect.EasierTarget => !rules.HuntsRandomTargets && rules.Goal is not (HuntMedal.Bronze or HuntMedal.AnyTime),
			CardEffect.HarderTarget => !rules.HuntsRandomTargets && rules.Goal != HuntMedal.WorldRecord,
			CardEffect.ShortLevels => DrawsAny(rules) && rules.MostAuthorSeconds == 0,
			CardEffect.LongLevels => DrawsAny(rules) && rules.LeastAuthorSeconds == 0,
			CardEffect.PopularLevels => DrawsAny(rules) && rules.LeastRecords < ManyRecords,
			CardEffect.DesertedLevels => DrawsAny(rules) && rules.MostRecords != FewRecords,
			CardEffect.MoreTime => rules.LevelLimitMinutes > 0,
			CardEffect.LessTime => rules.LevelLimitMinutes > LessMinutes,
			CardEffect.RandomTargets => !rules.HuntsRandomTargets,
			CardEffect.FewAttempts => rules.AttemptLimit == 0 || rules.AttemptLimit > Attempts,
			CardEffect.NoPause => rules.PauseAllowed,
			CardEffect.ClearBadCards => hand.HasBadCards(level),
			CardEffect.ExtraLife => rules.LifeCount > 0,
			CardEffect.DoubleCards => hand.DoublesLeft == 0,
			CardEffect.RandomRespawns => rules.Duel,
			CardEffect.LoseLife => rules.Duel && rules.LifeCount > 0,
			_ => false,
		};
	}

	/// <summary>
	///     The hunt's rules on that level before its cards: every <see cref="LevelsPerMedal" /> levels the target is one medal
	///     harder, so the good cards do not make a long hunt too easy. Not in a duel, which is over before that.
	/// </summary>
	public static RunSettings Hardened(RunSettings hunt, int level)
	{
		int steps = (level - 1) / LevelsPerMedal;

		if (steps <= 0 || !hunt.DealsCards || hunt.Duel)
		{
			return hunt;
		}

		return WithTarget(hunt, -steps);
	}

	/// <summary>The pool any level can come from. A narrower one could run empty with a card on top.</summary>
	private static bool DrawsAny(RunSettings rules)
	{
		return rules.RandomPlaylist && rules.Pool == LevelPool.Any;
	}

	/// <summary>
	///     The target <paramref name="steps" /> further down the ladder. Levels without the medal are left out, else
	///     their author time would stand in and the card would do nothing.
	/// </summary>
	private static RunSettings WithTarget(RunSettings rules, int steps)
	{
		if (rules.HuntsRandomTargets)
		{
			return rules;
		}

		int index = RunSettings.LadderIndex(rules.Goal) + steps;
		int last = RunSettings.LadderIndex(HuntMedal.Bronze);
		RunSettings changed = rules.WithGoal(RunSettings.Ladder[Math.Max(0, Math.Min(index, last))]);

		changed.WithoutRecord = WithoutRecord.SkipLevel;

		return changed;
	}
}
