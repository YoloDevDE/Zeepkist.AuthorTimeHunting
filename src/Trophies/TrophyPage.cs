using System.Collections.Generic;
using System.Linq;
using AuthorTimeHunting.Menu;
using AuthorTimeHunting.Service;
using AuthorTimeHunting.Share;
using AuthorTimeHunting.States.Ath;
using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.Util;
using Imui.Controls;
using Imui.Core;
using UnityEngine;

namespace AuthorTimeHunting.Trophies;

/// <summary>
///     The ATH Menu's Trophies page: every trophy there is as a <see cref="TrophyCard" />, laid out like a card
///     collection, searched, filtered, grouped and sorted by its <see cref="TrophyFilter" />, and on the right the card
///     under the pointer or the focus in big. A mythic trophy shows its back until it is earned. Under the
///     trophies, the stats over every hunt. The whole collection can be shared: a picture of every earned trophy beside
///     its progress, into the clipboard. Opening the page clears the rail's badge.
/// </summary>
public class TrophyPage
{
	private const float _headerRows = 1.4f;

	/// <summary>How much of the page the grid takes; the big card stands in the rest.</summary>
	private const float _gridShare = 0.64f;

	/// <summary>How much of the shared picture's width the collection's progress takes; the trophies stand in the rest.</summary>
	private const float _shareProgressShare = 0.3f;

	/// <summary>How much of the header row the Share button takes.</summary>
	private const float _shareButtonShare = 0.28f;

	/// <summary>How much of the header row the search takes.</summary>
	private const float _searchShare = 0.32f;

	private const string _shareLabel = "Share Collection";

	private readonly TrophyFilter _filter = new();

	/// <summary>The trophies earned since the page was last open, by title.</summary>
	private readonly HashSet<string> _fresh = [];

	/// <summary>The trophies the filter shows, in groups under their headings.</summary>
	private readonly List<(string Header, Color32 Color, List<TrophyKind> Kinds)> _groups = [];

	/// <summary>The trophies of each tier, made when the page opens, rarest tier first.</summary>
	private readonly List<(string Header, Color32 Color, List<TrophyKind> Kinds)> _tiers = [];

	private TrophyCabinet _cabinet;

	/// <summary>Whether the filters stand open over the cards. Closed each time the page opens.</summary>
	private bool _filtersOpen;

	/// <summary>The trophy shown big: the one last under the pointer or the focus.</summary>
	private TrophyKind _pointed;

	/// <summary>Where the picture of the shared collection was drawn last, in screen pixels.</summary>
	private RectInt _shareArea;

	/// <summary>Whether the collection is being shared: the page draws its picture alone until it is saved.</summary>
	private bool _sharing;

	/// <summary>The stats over every hunt in the history, made when the page opens.</summary>
	private List<RunAward> _stats = [];

	private string _total = "";

	public void Draw(ImGui gui)
	{
		ImRect view = gui.Layout.GetBoundsRect();
		float width = view.W * _gridShare;
		float gap = UiMetrics.Gap(gui) * 2f;

		if (_sharing)
		{
			DrawSharePicture(gui, view);
			return;
		}

		float header = UiMetrics.ButtonHeight(gui);
		float band = header + gui.Style.Layout.Spacing;

		ImRect top = new(view.X, view.Top - header, width, header);

		gui.AddLayoutRectWithSpacing(width, header);
		DrawSearch(gui, top);
		DrawFilterButton(gui, top);
		gui.Canvas.PushClipRect(new ImRect(view.X, view.Y, view.W, view.H - band));

		try
		{
			DrawGrid(gui, width);
		}
		finally
		{
			gui.Canvas.PopClipRect();
		}

		DrawHeader(gui, top);

		ImRect side = new(view.X + width + gap, view.Y, view.W - width - gap, view.H);

		TrophyCard.Show(gui, side, _pointed, _cabinet.Of(_pointed.Title), _fresh.Contains(_pointed.Title));
	}

	/// <summary>Counts the trophies again, marks what is new on its card, and clears the badge.</summary>
	public void Refresh()
	{
		_cabinet = Plugin.Instance.Services.Trophies;
		_filtersOpen = false;
		_fresh.Clear();
		_fresh.UnionWith(_cabinet.Records.Where(record => record.IsNew).Select(record => record.Title));

		int earned = TrophyCatalog.Collectible.Count(kind => _cabinet.Of(kind.Title) != null);

		_total = $"{UiNumbers.Text(earned)} of {UiNumbers.Text(TrophyCatalog.Collectible.Count)} trophies collected";
		_tiers.Clear();
		_tiers.AddRange(Tiers(TrophyCatalog.Collectible));

		_stats = CareerStats.From(Plugin.Instance.Services.History.Records);
		_pointed ??= _tiers[0].Kinds[0];
		Arrange();
		_cabinet.MarkSeen();
	}

	private static ImRect FilterButton(ImGui gui, ImRect row)
	{
		float right = row.Right - row.W * _shareButtonShare - gui.Style.Layout.InnerSpacing;

		return new ImRect(right - row.H, row.Y, row.H, row.H);
	}

	private static string PlayerName()
	{
		string name = RunArchive.PlayerName();

		return string.IsNullOrEmpty(name) ? "Player" : name;
	}

	private static ImRect SearchField(ImGui gui, ImRect row)
	{
		float width = row.W * _searchShare;

		return new ImRect(FilterButton(gui, row).X - gui.Style.Layout.InnerSpacing - width, row.Y, width, row.H);
	}

	/// <summary>Puts the trophies the filter shows into their groups: tier by tier, or all in one.</summary>
	private void Arrange()
	{
		List<TrophyKind> kinds = _filter.Apply(TrophyCatalog.Collectible, _cabinet);

		_groups.Clear();
		_groups.AddRange(_filter.ByTier ? Tiers(kinds) : [Everything(kinds)]);

		if (kinds.Count == 0)
		{
			_groups.Clear();
			_groups.Add(("No trophy fits", Color.Style.Text.Muted, []));
			return;
		}

		_pointed = kinds.Contains(_pointed) ? _pointed : _groups[0].Kinds[0];
	}

	/// <summary>An earned trophy as a calling card: how often, and since when.</summary>
	private RunAward Chip(TrophyKind kind)
	{
		TrophyRecord record = _cabinet.Of(kind.Title);

		return new RunAward(
			kind,
			$"{UiNumbers.Text(record.Count)}x",
			$"since {record.FirstEarned:yyyy-MM-dd}",
			"",
			[],
			TrophyCatalog.ColorOf(kind.Tier)
		);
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

			bool pointed = TrophyCard.Draw(
				gui,
				new ImRect(x, top - cardHeight, cardWidth, cardHeight),
				kind,
				_cabinet.Of(kind.Title),
				_fresh.Contains(kind.Title)
			);

			_pointed = pointed ? kind : _pointed;
		}
	}

	private void DrawFilter(ImGui gui)
	{
		if (!_filter.DrawChoices(gui))
		{
			return;
		}

		Arrange();
	}

	/// <summary>
	///     Opens and closes the filters: gray, and blue while they are open or leave trophies out. They open at the top
	///     of the page, so it scrolls there.
	/// </summary>
	private void DrawFilterButton(ImGui gui, ImRect row)
	{
		bool lit = _filtersOpen || _filter.NarrowsByChoice;
		Color32 color = lit ? Color.Style.Action.Skip : Color.Style.Text.Muted;

		if (!UiWidgets.GlyphButton(gui, FilterButton(gui, row), UiIcon.Sliders, color, true))
		{
			return;
		}

		_filtersOpen = !_filtersOpen;
		gui.SetScrollOffset(Vector2.zero);
	}

	private void DrawFilters(ImGui gui, float width)
	{
		if (!_filtersOpen)
		{
			return;
		}

		UiBlock.Draw(gui, width, () => DrawFilter(gui));
	}

	/// <summary>
	///     The filters while they are open, every group's cards under its heading, then the stats, which no search is for; cut off under
	///     the header, which stays on top.
	/// </summary>
	private void DrawGrid(ImGui gui, float width)
	{
		DrawFilters(gui, width);
		DrawReveal(gui, width);

		foreach ((string header, Color32 color, List<TrophyKind> kinds) in _groups)
		{
			UiText.Left(gui, header, color, UiMetrics.Row(gui, _headerRows));
			DrawCards(gui, kinds, width);
		}

		if (_filter.Narrows)
		{
			return;
		}

		DrawStats(gui, width);
	}

	/// <summary>
	///     How many trophies are collected, and at the right Share once there is one to show: at the top of the page
	///     whatever the scroll.
	/// </summary>
	private void DrawHeader(ImGui gui, ImRect row)
	{
		float button = row.W * _shareButtonShare;
		float count = SearchField(gui, row).X - gui.Style.Layout.InnerSpacing - row.X;

		UiText.Left(gui, _total, Color.Style.Text.Muted, new ImRect(row.X, row.Y, count - row.H, row.H));
		DrawReset(gui, new ImRect(row.X + count - row.H, row.Y, row.H, row.H));

		if (Earned().Count == 0 || !UiWidgets.IconButton(
			    gui,
			    new ImRect(row.Right - button, row.Y, button, row.H),
			    UiIcon.Share,
			    _shareLabel,
			    Color.Style.Action.Skip
		    ))
		{
			return;
		}

		string text = ShareText.OfCollection(PlayerName(), Earned(), _total);

		_sharing = true;
		Plugin.Instance.StartCoroutine(ShareCapture.Take(() => _shareArea, text, Shared));
	}

	/// <summary>
	///     The collection: how many trophies are earned of all there are, then each tier's count in its
	///     color.
	/// </summary>
	private void DrawProgress(ImGui gui, ImRect rect)
	{
		float text = gui.Style.Layout.TextSize;
		UiColumn rows = new(rect, gui.GetRowHeight());

		UiText.Draw(gui, "COLLECTION", Color.Style.Text.Muted, rows.Row(1f), text * 0.8f, 0f);
		UiText.Draw(gui, _total, Color.Style.Text.Strong, rows.Row(1.4f), text * 1.2f, 0f);
		rows.Space(0.5f);

		foreach ((string header, Color32 color, List<TrophyKind> _) in _tiers)
		{
			UiText.Draw(gui, header, color, rows.Row(_headerRows), text, 0f);
		}
	}

	/// <summary>Shows every trophy again, beside the search while any is left out.</summary>
	private void DrawReset(ImGui gui, ImRect rect)
	{
		if (!_filter.Narrows || !UiWidgets.GlyphButton(gui, rect, UiIcon.Restart, Color.Style.Action.Restart, true))
		{
			return;
		}

		_filter.Reset();
		Arrange();
	}

	/// <summary>Reveal Mythics, once a mythic is earned. The search finds one by its name only while it is revealed.</summary>
	private void DrawReveal(ImGui gui, float width)
	{
		if (Earned().All(kind => kind.Tier != TrophyTier.Mythic) || !MythicSwitch.Draw(
			    gui,
			    gui.AddLayoutRectWithSpacing(width, UiMetrics.ButtonHeight(gui))
		    ))
		{
			return;
		}

		Arrange();
	}

	/// <summary>
	///     The search, between the count and the filter button. It is drawn before the cards: what it is typed into would lose the
	///     keyboard if the number of cards before it changed.
	/// </summary>
	private void DrawSearch(ImGui gui, ImRect row)
	{
		if (!_filter.DrawSearch(gui, SearchField(gui, row)))
		{
			return;
		}

		Arrange();
	}

	/// <summary>
	///     The picture the collection is shared as, over the ATH Menu's backdrop: the player bar on top, the progress
	///     tier by tier on the left, and every earned trophy as a small calling card on the right, rarest first.
	/// </summary>
	private void DrawSharePicture(ImGui gui, ImRect view)
	{
		float gap = UiMetrics.Gap(gui) * 2f;
		float barHeight = PlayerBar.Height(gui);
		ImRect bar = new(view.X, view.Top - barHeight, view.W, barHeight);
		ImRect body = new(view.X, view.Y, view.W, bar.Y - gap - view.Y);
		ImRect progress = new(body.X, body.Y, body.W * _shareProgressShare, body.H);
		ImRect chips = new(progress.Right + gap, body.Y, body.Right - progress.Right - gap, body.H);

		ModServices services = Plugin.Instance.Services;

		UiScreen.MenuBackdrop(gui, view, services.MenuBackground.Texture, services.MenuPattern.Texture);
		PlayerBar.Draw(gui, bar, false);
		DrawProgress(gui, progress);
		AwardChips.Draw(gui, chips, Earned().Select(Chip).ToList());
		UiScreen.Credit(gui, view);
		_shareArea = ShareCapture.Pixels(gui, view);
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

			CardState state = TrophyCard.DrawAward(gui, rect, _stats[i], 1f);

			if (state == CardState.Idle)
			{
				continue;
			}

			if (state == CardState.Pressed)
			{
				AwardsPanel.LeadsOn(_stats[i]);
			}

			pointed = _stats[i];
			pointedRect = rect;
		}

		AwardsPanel.Zoom(gui, pointedRect, pointed, _stats);
	}

	/// <summary>The trophies earned so far, rarest tier first.</summary>
	private List<TrophyKind> Earned()
	{
		return _tiers.SelectMany(tier => tier.Kinds).Where(kind => _cabinet.Of(kind.Title) != null).ToList();
	}

	private (string Header, Color32 Color, List<TrophyKind> Kinds) Everything(List<TrophyKind> kinds)
	{
		return (Heading("TROPHIES", kinds), Color.Style.Text.Strong, kinds);
	}

	/// <summary>A group's name and how many of its trophies are earned.</summary>
	private string Heading(string name, List<TrophyKind> kinds)
	{
		int earned = kinds.Count(kind => _cabinet.Of(kind.Title) != null);

		return $"{name}   {UiNumbers.Text(earned)} / {UiNumbers.Text(kinds.Count)}";
	}

	private void Shared(bool copied)
	{
		_sharing = false;
		FrogNotification.Success(copied ? "Picture copied - paste it in Discord" : "Discord text copied", 4f);
	}

	/// <summary>The trophies by tier, the rarest first.</summary>
	private IEnumerable<(string Header, Color32 Color, List<TrophyKind> Kinds)> Tiers(IEnumerable<TrophyKind> kinds)
	{
		return kinds.GroupBy(kind => kind.Tier)
			.OrderByDescending(tier => tier.Key)
			.Select(tier => (Heading(tier.Key.ToString().ToUpperInvariant(), tier.ToList()), TrophyCatalog.ColorOf(tier.Key),
				tier.ToList())
			);
	}
}
