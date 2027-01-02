using System;
using System.Collections.Generic;
using System.Linq;
using AuthorTimeHunting.Entities;
using AuthorTimeHunting.Gamemodes;
using AuthorTimeHunting.UI.Toolkit;

namespace AuthorTimeHunting.Cards;

/// <summary>Every card there is, and the three a hunt deals out of them.</summary>
public static class HuntCards
{
	private const int _dealt = 3;

	/// <summary>The chances of a light card and of a heavy one.</summary>
	private const int _often = 3;

	private const int _rare = 1;

	/// <summary>The one with two edges: a good card, but the bad ones picked next last longer too.</summary>
	public static readonly HuntCard DoubleDown = new(
		"double-down",
		"Double Down",
		true,
		CardEffect.DoubleCards,
		0,
		_often,
		UiIcon.Layers,
		"Your next cards last **twice as long**. The **bad ones** too!"
	);

	private static readonly Random _random = new();

	private static readonly HuntCard[] _all =
	[
		new(
			"breather",
			"Breather",
			true,
			CardEffect.EasierTarget,
			1,
			_often,
			UiIcon.Feather,
			"The target is **one medal** easier."
		),
		new(
			"holiday",
			"Holiday",
			true,
			CardEffect.EasierTarget,
			3,
			_rare,
			UiIcon.Balloon,
			"The target is **one medal** easier."
		),
		new(
			"sprint",
			"Sprint",
			true,
			CardEffect.ShortLevels,
			2,
			_often,
			UiIcon.Rocket,
			$"Only levels with an author time up to **{CardEffects.ShortSeconds}s|time**."
		),
		new(
			"crowd-pleaser",
			"Crowd Pleaser",
			true,
			CardEffect.PopularLevels,
			3,
			_often,
			UiIcon.People,
			$"Only levels with **{CardEffects.ManyRecords}** records or more."
		),
		new(
			"extra-time",
			"Extra Time",
			true,
			CardEffect.MoreTime,
			2,
			_often,
			UiIcon.Hourglass,
			$"**{CardEffects.MoreMinutes} min|time** more on every level."
		),
		new(
			"clean-slate",
			"Clean Slate",
			true,
			CardEffect.ClearBadCards,
			0,
			_often,
			UiIcon.Sparkles,
			"Takes every **bad card** out of the hunt."
		),
		new("extra-life", "Extra Life", true, CardEffect.ExtraLife, 0, _rare, UiIcon.Heart, "**One more** life."), DoubleDown,
		new(
			"raised-bar",
			"Raised Bar",
			false,
			CardEffect.HarderTarget,
			1,
			_often,
			UiIcon.Climb,
			"The target is **one medal** harder."
		),
		new(
			"high-bar",
			"High Bar",
			false,
			CardEffect.HarderTarget,
			3,
			_rare,
			UiIcon.Fire,
			"The target is **one medal** harder."
		),
		new(
			"marathon",
			"Marathon",
			false,
			CardEffect.LongLevels,
			2,
			_often,
			UiIcon.Signpost,
			$"Only levels with an author time of **{CardEffects.LongSeconds}s|time** or more."
		),
		new(
			"ghost-town",
			"Ghost Town",
			false,
			CardEffect.DesertedLevels,
			2,
			_often,
			UiIcon.Moon,
			$"Only levels with **{CardEffects.FewRecords}** records or fewer."
		),
		new(
			"rush",
			"Rush",
			false,
			CardEffect.LessTime,
			2,
			_often,
			UiIcon.Alarm,
			$"**{CardEffects.LessMinutes} min|time** less on every level."
		),
		new(
			"wild-card",
			"Wild Card",
			false,
			CardEffect.RandomTargets,
			3,
			_rare,
			UiIcon.Dice,
			"Every level has a **random medal** as its target."
		),
		new(
			"few-shots",
			"Few Shots",
			false,
			CardEffect.FewAttempts,
			2,
			_often,
			UiIcon.Bullseye,
			$"Only **{CardEffects.Attempts}** attempts per level."
		),
		new("no-breaks", "No Breaks", false, CardEffect.NoPause, 3, _often, UiIcon.Coffee, "No **ATH Pause**."),
		new(
			"gremlin",
			"Gremlin",
			false,
			CardEffect.RandomRespawns,
			2,
			_often,
			UiIcon.Restart,
			"**Respawns** you in the middle of an attempt, every now and then."
		),
		new("heartbreaker", "Heartbreaker", false, CardEffect.LoseLife, 0, _rare, UiIcon.Heartbreak, "**One** life less."),
	];

	public static IReadOnlyList<HuntCard> All => _all;

	/// <summary>
	///     Up to three cards that do something on the level with this number, under its rules and with the cards in hand.
	///     No two have the same effect.
	/// </summary>
	public static List<HuntCard> Deal(bool good, RunSettings rules, CardHand hand, int level)
	{
		return Deal(_all.Where(card => card.Good == good && CardEffects.Fits(card.Effect, rules, hand, level)));
	}

	/// <summary>Up to three cards out of these, no two with the same effect.</summary>
	public static List<HuntCard> Deal(IEnumerable<HuntCard> cards)
	{
		List<HuntCard> deck = cards.ToList();
		List<HuntCard> dealt = [];

		while (dealt.Count < _dealt && deck.Count > 0)
		{
			HuntCard card = Draw(deck);

			dealt.Add(card);
			deck.RemoveAll(other => other.Effect == card.Effect);
		}

		return dealt;
	}

	/// <summary>The cards this version of ATH knows: one from another version has no name or symbol here.</summary>
	public static List<PickedCard> Known(IEnumerable<PickedCard> cards)
	{
		return (cards ?? []).Where(card => Of(card.Id) != null).ToList();
	}

	/// <summary>The card with this id, or null when this version of ATH has none.</summary>
	public static HuntCard Of(string id)
	{
		return _all.FirstOrDefault(card => card.Id == id);
	}

	/// <summary>One card of the deck, each as likely as its chance says.</summary>
	private static HuntCard Draw(List<HuntCard> deck)
	{
		return deck.OrderByDescending(card => Math.Pow(_random.NextDouble(), 1d / card.Chance)).First();
	}
}
