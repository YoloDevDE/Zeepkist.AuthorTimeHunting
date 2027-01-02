using System;
using System.Collections.Generic;
using System.Linq;
using AuthorTimeHunting.Entities;
using AuthorTimeHunting.Gamemodes;

namespace AuthorTimeHunting.Cards;

/// <summary>The cards the player picked in a hunt, and the rules they make for each of its levels.</summary>
public class CardHand
{
	private readonly List<ActiveCard> _cards = [];

	/// <summary>The levels since the last deal, true for one taken.</summary>
	private readonly List<bool> _collected = [];

	private readonly List<PickedCard> _picked = [];

	/// <summary>Every card the player picked, in order: also the ones that worked at once, and those thrown in a duel.</summary>
	public IReadOnlyList<PickedCard> Picked => _picked;

	/// <summary>The levels that count toward the next deal, true for one taken.</summary>
	public IReadOnlyList<bool> Collected => _collected;

	/// <summary>The lives cards gave the hunt on top of its own, less the ones they took.</summary>
	public int ExtraLives { get; private set; }

	/// <summary>How many of the next cards still count for twice as many levels.</summary>
	public int DoublesLeft { get; private set; }

	/// <summary>Gives the hunt lives, or takes some. Only Devmode does, the cards play themselves.</summary>
	public void AddLives(int lives)
	{
		ExtraLives += lives;
	}

	/// <summary>Notes how a level went. Says how many of the last levels were taken once it is time to deal, null before.</summary>
	public int? Collect(bool taken)
	{
		_collected.Add(taken);

		if (_collected.Count < CardEffects.LevelsPerDeal)
		{
			return null;
		}

		int count = _collected.Count(level => level);

		_collected.Clear();

		return count;
	}

	public bool HasBadCards(int level)
	{
		return On(level).Any(active => !active.Card.Good);
	}

	/// <summary>How many levels the card counts for if it is picked now.</summary>
	public int LevelsOf(HuntCard card)
	{
		return DoublesLeft > 0 ? card.Levels * 2 : card.Levels;
	}

	/// <summary>Notes a card the player picked after the level with this number.</summary>
	public void NotePick(HuntCard card, int level)
	{
		_picked.Add(new PickedCard { Id = card.Id, Level = level });
	}

	/// <summary>The cards that count on the hunt's level with this number, 1 for the first.</summary>
	public List<ActiveCard> On(int level)
	{
		return _cards.Where(card => card.CountsOn(level)).ToList();
	}

	/// <summary>
	///     Plays a card picked at the end of a level. It counts from <paramref name="next" />, the level after it, on. One
	///     that does its work at once has nothing to double, so it uses no double up.
	/// </summary>
	public void Play(HuntCard card, int next)
	{
		switch (card.Effect)
		{
			case CardEffect.ClearBadCards:
				_cards.RemoveAll(active => !active.Card.Good);
				return;

			case CardEffect.ExtraLife:
				ExtraLives++;
				return;

			case CardEffect.LoseLife:
				ExtraLives--;
				return;

			case CardEffect.DoubleCards:
				DoublesLeft = CardEffects.DoubledCards;
				return;

			default:
				_cards.Add(new ActiveCard(card, next, next + LevelsOf(card) - 1));
				DoublesLeft = Math.Max(0, DoublesLeft - 1);
				return;
		}
	}

	/// <summary>Puts back the cards of a run left behind. One this version of ATH does not know is gone.</summary>
	public void Restore(RunSnapshot saved)
	{
		ExtraLives = saved.ExtraLives;
		DoublesLeft = saved.DoublesLeft;
		_cards.AddRange(
			saved.Cards.Where(card => HuntCards.Of(card.Id) != null)
				.Select(card => new ActiveCard(HuntCards.Of(card.Id), card.FirstLevel, card.LastLevel))
		);
		_picked.AddRange(saved.PickedCards);
		_collected.AddRange(saved.CollectedLevels);
	}

	/// <summary>The hunt's rules on that level, harder the longer it goes on, with its cards in play in the order they were picked.</summary>
	public RunSettings RulesOn(int level, RunSettings hunt)
	{
		return On(level)
			.Aggregate(CardEffects.Hardened(hunt, level), (rules, active) => CardEffects.Apply(active.Card.Effect, rules));
	}

	public List<CardSnapshot> ToSnapshot()
	{
		return _cards.Select(active => new CardSnapshot
				{
					Id = active.Card.Id, FirstLevel = active.FirstLevel, LastLevel = active.LastLevel,
				}
			)
			.ToList();
	}
}
