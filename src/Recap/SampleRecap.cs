using System.Collections.Generic;
using System.Linq;
using AuthorTimeHunting.Cards;
using AuthorTimeHunting.Entities;
using AuthorTimeHunting.History;
using AuthorTimeHunting.Trophies;
using AuthorTimeHunting.UI.Toolkit;

namespace AuthorTimeHunting.Recap;

/// <summary>The last hunt's report with made-up trophies on the levels it drove, to look at a recap without a hunt.</summary>
public static class SampleRecap
{
	/// <summary>How many made-up cards each tier hands out.</summary>
	private const int _cardsPerTier = 5;

	public static RunReportView Of(params TrophyTier[] tiers)
	{
		RunRecord last = Plugin.Instance.Services.History.Records.LastOrDefault();
		List<string> levels = (last?.Levels ?? []).Select(level => level.Uid).Where(uid => !string.IsNullOrEmpty(uid))
			.Take(2).ToList();
		List<RunAward> awards = TrophyCatalog.All.Where(kind => tiers.Contains(kind.Tier))
			.GroupBy(kind => kind.Tier).SelectMany(tier => SampleTier(tier.ToList(), levels)).ToList();

		return RunReportView.FromRecord(last ?? new RunRecord()).WithAwards(awards);
	}

	/// <summary>The same with a few trophies and every card there is picked once.</summary>
	public static RunReportView WithCards()
	{
		return Of(TrophyTier.Common, TrophyTier.Rare)
			.WithCards(HuntCards.All.Select((card, i) => new PickedCard { Id = card.Id, Level = i + 1 }).ToList());
	}

	private static IEnumerable<RunAward> SampleTier(List<TrophyKind> kinds, List<string> levels)
	{
		return Enumerable.Range(0, _cardsPerTier).Select(i => kinds[i % kinds.Count]).Select((kind, i) =>
			new RunAward(kind, UiNumbers.Text(i + 1), "made up for the preview", "Sample trophy", levels,
				TrophyCatalog.ColorOf(kind.Tier)));
	}
}
