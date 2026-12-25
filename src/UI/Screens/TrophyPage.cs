using System.Collections.Generic;
using System.Linq;
using AuthorTimeHunting.Service;
using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.UI.Views;
using AuthorTimeHunting.Util;
using Imui.Controls;
using Imui.Core;
using UnityEngine;

namespace AuthorTimeHunting.UI.Screens;

/// <summary>
///     The ATH Menu's Trophies page: every trophy there is as a <see cref="TrophyCard" />, rarest tier first, laid
///     out like a card collection, and on the right the card under the pointer or the focus in big. A mythic trophy
///     shows its back until it is earned. Under the trophies, the stats over every hunt. Opening the page clears the
///     rail's badge.
/// </summary>
public class TrophyPage
{
	private const float _headerRows = 1.4f;

	/// <summary>How much of the page the grid takes; the big card stands in the rest.</summary>
	private const float _gridShare = 0.64f;

	/// <summary>The trophies earned since the page was last open, by title.</summary>
	private readonly HashSet<string> _fresh = [];

	/// <summary>The trophies of each tier, made when the page opens, rarest tier first.</summary>
	private readonly List<(string Header, Color32 Color, List<TrophyKind> Kinds)> _tiers = [];

	private TrophyCabinet _cabinet;

	/// <summary>The trophy shown big: the one last under the pointer or the focus.</summary>
	private TrophyKind _pointed;

	/// <summary>The stats over every hunt in the history, made when the page opens.</summary>
	private List<RunAward> _stats = [];

	private string _total = "";

	/// <summary>Counts the trophies again, marks what is new on its card, and clears the badge.</summary>
	public void Refresh()
	{
		_cabinet = Plugin.Instance.Services.Trophies;
		_fresh.Clear();
		_fresh.UnionWith(_cabinet.Records.Where(record => record.Count > record.Seen).Select(record => record.Title));

		int earned = TrophyCatalog.Collectible.Count(kind => _cabinet.Of(kind.Title) != null);

		_total = $"{UiNumbers.Text(earned)} of {UiNumbers.Text(TrophyCatalog.Collectible.Count)} trophies collected";
		_tiers.Clear();

		foreach (TrophyTier tier in TrophyCatalog.Collectible.Select(kind => kind.Tier).Distinct()
			         .OrderByDescending(tier => tier))
		{
			_tiers.Add(Tier(tier));
		}

		_stats = CareerStats.From(Plugin.Instance.Services.History.Records);
		_pointed ??= _tiers[0].Kinds[0];
		_cabinet.MarkSeen();
	}

	public void Draw(ImGui gui)
	{
		ImRect view = gui.Layout.GetBoundsRect();
		float width = view.W * _gridShare;
		float gap = UiMetrics.Gap(gui) * 2f;

		UiText.Left(gui, _total, Color.Style.Text.Muted, UiMetrics.Row(gui, 1f));

		foreach ((string header, Color32 color, List<TrophyKind> kinds) in _tiers)
		{
			UiText.Left(gui, header, color, UiMetrics.Row(gui, _headerRows));
			DrawCards(gui, kinds, width);
		}

		DrawStats(gui, width);

		TrophyCard.Show(gui, new ImRect(view.X + width + gap, view.Y, view.W - width - gap, view.H), _pointed,
			_cabinet.Of(_pointed.Title), _fresh.Contains(_pointed.Title));
	}

	private (string Header, Color32 Color, List<TrophyKind> Kinds) Tier(TrophyTier tier)
	{
		List<TrophyKind> kinds = TrophyCatalog.Collectible.Where(kind => kind.Tier == tier).ToList();
		int earned = kinds.Count(kind => _cabinet.Of(kind.Title) != null);
		string header = $"{tier.ToString().ToUpperInvariant()}   {UiNumbers.Text(earned)} / {UiNumbers.Text(kinds.Count)}";

		return (header, TrophyCatalog.ColorOf(tier), kinds);
	}

	/// <summary>
	///     The stats over every hunt as cards like a run's stats. The one under the pointer or the focus grows over
	///     its neighbors, as in the recap.
	/// </summary>
	private void DrawStats(ImGui gui, float width)
	{
		if (_stats.Count == 0)
		{
			return;
		}

		UiText.Left(gui, "STATS   over every hunt", TrophyCatalog.ColorOf(TrophyTier.Stats), UiMetrics.Row(gui, _headerRows));

		float gap = gui.Style.Layout.Spacing * 3f;
		float cardWidth = TrophyCard.Width(gui);
		float cardHeight = TrophyCard.Height(gui);
		int columns = Mathf.Max(1, Mathf.FloorToInt((width + gap) / (cardWidth + gap)));
		int rows = (_stats.Count + columns - 1) / columns;
		ImRect area = gui.AddLayoutRectWithSpacing(width, rows * cardHeight + (rows - 1) * gap);
		RunAward pointed = null;
		ImRect pointedRect = default;

		for (int i = 0; i < _stats.Count; i++)
		{
			float x = area.X + i % columns * (cardWidth + gap);
			float top = area.Top - i / columns * (cardHeight + gap);
			ImRect rect = new(x, top - cardHeight, cardWidth, cardHeight);

			if (TrophyCard.DrawAward(gui, rect, _stats[i], 1f) == CardState.Idle)
			{
				continue;
			}

			pointed = _stats[i];
			pointedRect = rect;
		}

		AwardsPanel.Zoom(gui, pointedRect, pointed);
	}

	/// <summary>The tier's cards at their own size, as many side by side as fit, row after row.</summary>
	private void DrawCards(ImGui gui, List<TrophyKind> kinds, float width)
	{
		float gap = gui.Style.Layout.Spacing * 3f;
		float cardWidth = TrophyCard.Width(gui);
		float cardHeight = TrophyCard.Height(gui);
		int columns = Mathf.Max(1, Mathf.FloorToInt((width + gap) / (cardWidth + gap)));
		int rows = (kinds.Count + columns - 1) / columns;
		ImRect area = gui.AddLayoutRectWithSpacing(width, rows * cardHeight + (rows - 1) * gap);

		for (int i = 0; i < kinds.Count; i++)
		{
			float x = area.X + i % columns * (cardWidth + gap);
			float top = area.Top - i / columns * (cardHeight + gap);
			TrophyKind kind = kinds[i];

			bool pointed = TrophyCard.Draw(gui, new ImRect(x, top - cardHeight, cardWidth, cardHeight), kind,
				_cabinet.Of(kind.Title), _fresh.Contains(kind.Title));

			_pointed = pointed ? kind : _pointed;
		}
	}
}
