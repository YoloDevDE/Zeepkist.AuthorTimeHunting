using System.Collections.Generic;
using AuthorTimeHunting.Gamemodes;
using AuthorTimeHunting.RunBar;
using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.Util;
using Imui.Core;
using UnityEngine;

namespace AuthorTimeHunting.Start;

/// <summary>
///     The Start Window's tutorial to a mode, a page at a time like a board game's rulebook: the object of the hunt,
///     how a level works, what to do when one is too hard, how to skip, and the special rules. An overview sums it up
///     on the page that starts the hunt.
/// </summary>
public class StartGuide
{
	/// <summary>Heights in lines: a page's title, a card's name row, the chain of skips.</summary>
	private const float _titleLines = 0.9f;

	private const float _nameLines = 0.7f;
	private const float _chainLines = 1f;

	/// <summary>The room under every block, and between two rows of cards, in lines.</summary>
	private const float _blockGapLines = 0.3f;

	private const float _cardGapLines = 0.25f;

	/// <summary>Sizes as a multiple of the theme's text.</summary>
	private const float _titleSize = 0.85f;

	private const float _nameSize = 1f;
	private const float _bodySize = 0.95f;
	private const float _cardSize = 0.85f;
	private const float _costSize = 0.75f;

	/// <summary>The room inside a card, as a share of a line.</summary>
	private const float _padShare = 0.2f;

	/// <summary>How wide the colored stripe down a card's left edge is, as a share of a line.</summary>
	private const float _stripeShare = 0.08f;

	/// <summary>The skip that ends the hunt.</summary>
	private const string _finalSkip = "Final Skip";

	private readonly MedalArt _medals;

	/// <summary>Each keyword's look on the HUD - its color, and its medal where it names one.</summary>
	private readonly Dictionary<string, UiKeyword> _palette;

	private readonly RunSettings _settings;

	/// <summary>The tallest page measured last, and the width and line it was measured at: words are measured once.</summary>
	private float _measured;

	private float _measuredLine;
	private float _measuredWidth;

	public StartGuide(RunSettings settings, string description, MedalArt medals)
	{
		_medals = medals;
		_settings = settings;
		_palette = Palette(settings, medals);
		Tutorial = Pages(settings);
		Overview = new GuidePage("AT A GLANCE", UiIcon.Flag, Color.Zeepkist.Medal.AuthorText,
		[
			GuideBlock.Paragraph(description),
			GuideBlock.Cards(Loop(settings), 3),
			GuideBlock.Paragraph(RulebookText.Clock(settings))
		]);
		Ready = new GuidePage("ARE YOU READY?", UiIcon.Check, Color.Style.Status.Positive,
		[
			GuideBlock.Paragraph("That is the whole hunt. Press Ready for the window that starts it: the first level, "
			                     + "and Start once you want the clock to run.")
		]);
	}

	/// <summary>The tutorial's pages, in order.</summary>
	public GuidePage[] Tutorial { get; }

	/// <summary>The page that starts the hunt: the mode in a sentence, the loop, the clock.</summary>
	public GuidePage Overview { get; }

	/// <summary>The tutorial's last page, which asks whether you are ready.</summary>
	public GuidePage Ready { get; }

	/// <summary>
	///     How tall the tallest page comes out at <paramref name="width" />, in lines of <paramref name="line" />, so
	///     the window keeps its size from page to page.
	/// </summary>
	public float Lines(ImGui gui, float width, float line)
	{
		if (Mathf.Approximately(width, _measuredWidth) && Mathf.Approximately(line, _measuredLine))
		{
			return _measured;
		}

		_measuredWidth = width;
		_measuredLine = line;
		_measured = PageLines(gui, Overview, width, line);

		foreach (GuidePage page in Tutorial)
		{
			_measured = Mathf.Max(_measured, PageLines(gui, page, width, line));
		}

		return _measured;
	}

	/// <summary>How tall the overview comes out at <paramref name="width" />, in lines: the start page's middle.</summary>
	public float OverviewLines(ImGui gui, float width, float line)
	{
		return PageLines(gui, Overview, width, line);
	}

	public void Draw(ImGui gui, UiColumn body, float line, GuidePage page)
	{
		Title(gui, body, page);

		foreach (GuideBlock block in page.Blocks)
		{
			DrawBlock(gui, body, line, block);
			body.Space(_blockGapLines);
		}
	}

	private static GuidePage[] Pages(RunSettings settings)
	{
		List<GuidePage> pages =
		[
			new("OBJECT OF THE HUNT", UiIcon.Flag, Color.Zeepkist.Medal.AuthorText,
				[GuideBlock.Cards(Objects(settings), 3)]),
			new("WHEN THE CLOCK RUNS", UiIcon.Stopwatch, Color.Style.Status.Good, ClockRules(settings)),
			new("HOW A LEVEL WORKS", UiIcon.Play, Color.Style.Text.LevelName,
				[GuideBlock.Cards(Steps(settings), 3), GuideBlock.Example(RulebookText.LevelExample(settings))]),
			new("WHEN A LEVEL IS TOO HARD", UiIcon.Warning, Color.Style.Status.Warning, TooHard(settings)),
			new("HOW TO SKIP", UiIcon.Skip, Color.Style.Action.Skip,
				[GuideBlock.Paragraph(RulebookText.SkipWays()), GuideBlock.Cards(Ways(), 3)]),
			new("SPECIAL RULES", UiIcon.Info, Color.Style.Text.Strong, [GuideBlock.Cards(Specials(settings), 2)])
		];

		if (!settings.Timed)
		{
			pages.RemoveAt(1);
		}

		return pages.ToArray();
	}

	/// <summary>When the clock runs and when it stops, with an example of the stop most people do not expect.</summary>
	private static GuideBlock[] ClockRules(RunSettings settings)
	{
		GuideEntry[] cards =
		[
			Card(SkipKind.None, UiIcon.Play, "Runs", RulebookText.ClockRuns(), Color.Style.Status.Good),
			Card(SkipKind.None, UiIcon.Pause, "Stops", RulebookText.ClockStops(settings), Color.Style.Action.Pause)
		];

		return [GuideBlock.Cards(cards, 2), GuideBlock.Example(RulebookText.ClockExample(settings))];
	}

	/// <summary>The goal, the target that wins a level, and the clock.</summary>
	private static GuideEntry[] Objects(RunSettings settings)
	{
		return
		[
			Card(SkipKind.None, UiIcon.Flag, "Goal", RulebookText.Goal(settings), Color.Zeepkist.Medal.AuthorText),
			Card(SkipKind.Author, UiIcon.None, RunSettings.NameOf(settings.Goal), RulebookText.Target(settings),
				Color.Zeepkist.Medal.AuthorText),
			Card(SkipKind.None, UiIcon.Stopwatch, "Clock", RulebookText.Clock(settings), Color.Style.Status.Good)
		];
	}

	/// <summary>A level in three steps: where it comes from, how it is won, what comes next.</summary>
	private static GuideEntry[] Steps(RunSettings settings)
	{
		return
		[
			Card(SkipKind.None, UiIcon.Play, "1  Drive", RulebookText.Source(settings), Color.Style.Text.LevelName),
			Card(SkipKind.Author, UiIcon.None, "2  Win", RulebookText.Attempts(settings),
				Color.Zeepkist.Medal.AuthorText),
			Card(SkipKind.None, UiIcon.Skip, "3  Next Level", RulebookText.Next(settings), Color.Style.Status.Positive)
		];
	}

	/// <summary>The three steps as names alone, for the overview.</summary>
	private static GuideEntry[] Loop(RunSettings settings)
	{
		return
		[
			Card(SkipKind.None, UiIcon.Play, "Drive", "", Color.Style.Text.LevelName),
			Card(SkipKind.Author, UiIcon.None, "Beat the " + RunSettings.NameOf(settings.Goal), "",
				Color.Zeepkist.Medal.AuthorText),
			Card(SkipKind.None, UiIcon.Skip, "Next Level", "", Color.Style.Status.Positive)
		];
	}

	/// <summary>Why skipping is fine, the chain of skips, why Broken stands apart, the skips, and when one pays.</summary>
	private static GuideBlock[] TooHard(RunSettings settings)
	{
		GuideEntry[] skips = Skips(settings);

		if (!Chained(settings))
		{
			return [GuideBlock.Paragraph(RulebookText.SkipIntro(settings)), GuideBlock.Cards(skips, 2)];
		}

		return
		[
			GuideBlock.Paragraph(RulebookText.SkipIntro(settings)),
			GuideBlock.Chain(skips),
			GuideBlock.Example(RulebookText.BrokenApart()),
			GuideBlock.Cards(skips, 2),
			GuideBlock.Example(RulebookText.SkipExample(settings))
		];
	}

	/// <summary>
	///     The ways past a level in the order they are used: Broken first, for the exceptions, then the cheapest
	///     skip to the dearest, and last the Final Skip that ends the hunt. Without a penalty every skip is free, so
	///     there is Broken and one skip.
	/// </summary>
	private static GuideEntry[] Skips(RunSettings settings)
	{
		GuideEntry broken = new(SkipKind.None, UiIcon.Warning, "Broken", RulebookText.Broken(settings), "FREE",
			Color.Style.Action.Broken);

		if (!Chained(settings))
		{
			return
			[
				broken,
				new GuideEntry(SkipKind.FreeSkip, UiIcon.None, "Skip", RulebookText.AnySkip(), "FREE",
					Color.Style.Status.FreeSkip)
			];
		}

		List<GuideEntry> skips = [broken];

		if (settings.HasSkipMedal)
		{
			skips.Add(new GuideEntry(SkipKind.Gold, UiIcon.None, "Consolation Skip",
				RulebookText.ConsolationSkip(settings), "FREE", Color.Zeepkist.Medal.Gold));
		}

		if (settings.FreeSkips > 0)
		{
			skips.Add(new GuideEntry(SkipKind.FreeSkip, UiIcon.None, "Free Skip", RulebookText.FreeSkip(settings),
				$"{settings.FreeSkips}x FREE", Color.Style.Status.FreeSkip));
		}

		skips.Add(new GuideEntry(SkipKind.Penalty, UiIcon.None, "Penalty Skip", RulebookText.PenaltySkip(settings),
			"-" + PenaltyText.Short(settings), Color.Style.Status.Penalty));
		skips.Add(new GuideEntry(SkipKind.EndsRun, UiIcon.None, _finalSkip, RulebookText.FinalSkip(settings), "GAME OVER",
			Color.Style.Text.Strong));

		return skips.ToArray();
	}

	/// <summary>The ways to skip: the chat, the Run Bar, and the pause menu while it has the hunt's buttons.</summary>
	private static GuideEntry[] Ways()
	{
		GuideEntry chat = Card(SkipKind.None, UiIcon.Info, "Chat", RulebookText.ChatSkip(), Color.Style.Text.Strong);
		GuideEntry runBar = Card(SkipKind.None, UiIcon.Skip, "Run Bar", RulebookText.HudSkip(), Color.Style.Action.Skip);

		if (!Plugin.Instance.MyConfig.PauseMenuQuickaccess.Value)
		{
			return [chat, runBar];
		}

		return
		[
			chat, runBar,
			Card(SkipKind.None, UiIcon.Pause, "Pause Menu", RulebookText.MenuSkip(), Color.Style.Action.Pause)
		];
	}

	/// <summary>Overtime when the mode has it, and the pause.</summary>
	private static GuideEntry[] Specials(RunSettings settings)
	{
		GuideEntry pause = Card(SkipKind.None, UiIcon.Pause, "Pause", RulebookText.Pause(settings),
			Color.Style.Action.Pause);
		string overtime = RulebookText.Overtime(settings);

		if (overtime == null)
		{
			return [pause];
		}

		return [Card(SkipKind.None, UiIcon.Stopwatch, "Overtime", overtime, Color.Style.Status.Warning), pause];
	}

	private static GuideEntry Card(SkipKind skip, UiIcon icon, string name, string text, Color32 colour)
	{
		return new GuideEntry(skip, icon, name, text, "", colour);
	}

	/// <summary>Whether skips come in a chain, cheapest first. Without a penalty every skip is free.</summary>
	private static bool Chained(RunSettings settings)
	{
		return settings.SkipsCost;
	}

	/// <summary>The keywords of the rules, each in the color the HUD shows it in, a medal in front where it names one.</summary>
	private static Dictionary<string, UiKeyword> Palette(RunSettings settings, MedalArt medals)
	{
		UiKeyword goal = new(Color.Zeepkist.Medal.AuthorText, medals.Of(settings.Goal));
		UiKeyword free = Look(Color.Style.Status.FreeSkip);
		UiKeyword penalty = Look(Color.Style.Status.Penalty);
		UiKeyword broken = Look(Color.Style.Action.Broken);
		UiKeyword skip = Look(Color.Style.Action.Skip);
		UiKeyword warning = Look(Color.Style.Status.Warning);

		Dictionary<string, UiKeyword> palette = new()
		{
			[RulebookText.Keyword(settings.SkipMedal)] = new UiKeyword(Color.Zeepkist.Medal.Gold,
				medals.Of(settings.SkipMedal)),
			["first skip"] = free,
			[$"first {settings.FreeSkips} skips"] = free,
			["free skip"] = free,
			["for free"] = free,
			["penalty skip"] = penalty,
			["ends the hunt"] = penalty,
			["final skip"] = Look(Color.Style.Text.Strong),
			["overtime"] = warning,
			["drive"] = Look(Color.Style.Status.Good),
			["respawn"] = Look(Color.Style.Status.Good),
			["crash"] = Look(Color.Style.Status.Good),
			["photo mode"] = Look(Color.Style.Status.Good),
			["cross the finish"] = Look(Color.Style.Action.Pause),
			["loading"] = Look(Color.Style.Action.Pause),
			["broken"] = broken,
			["/ath broken"] = broken,
			["ath broken"] = broken,
			["cannot be finished"] = broken,
			["cheated"] = broken,
			["kacky"] = broken,
			["zdl"] = broken,
			["skip"] = skip,
			["/fs"] = skip,
			["ath skip"] = skip,
			["get your time back"] = Look(Color.Style.Status.Positive),
			["ath pause"] = Look(Color.Style.Action.Pause),
			["00:00"] = warning,
			["no clock"] = Look(Color.Style.Status.Good)
		};

		palette[RulebookText.Keyword(settings.Goal)] = goal;
		palette[RulebookText.Timer(settings.DurationMs)] = Look(Color.Style.Status.Good);
		palette[RulebookText.Timer(settings.TargetBonusMs)] = Look(Color.Style.Status.Positive);
		palette[PenaltyText.Short(settings)] = penalty;

		return palette;
	}

	private static UiKeyword Look(Color32 colour)
	{
		return new UiKeyword(colour, null);
	}

	private static float CardWidth(ImGui gui, float width, int columns)
	{
		return (width - Gap(gui) * (columns - 1)) / columns;
	}

	private static float Gap(ImGui gui)
	{
		return gui.Style.Layout.Spacing * 3f;
	}

	/// <summary>A page's name in its color, its symbol in front.</summary>
	private static void Title(ImGui gui, UiColumn body, GuidePage page)
	{
		ImRect row = body.Row(_titleLines);
		float size = row.H * 0.75f;
		ImRect symbol = new(row.X, row.Y + (row.H - size) * 0.5f, size, size);
		float x = symbol.Right + size * 0.4f;

		UiIcons.Draw(gui, symbol, page.Icon, page.Colour);
		UiText.Draw(gui, page.Title, page.Colour, new ImRect(x, row.Y, row.Right - x, row.H),
			gui.Style.Layout.TextSize * _titleSize, 0f);
	}

	/// <summary>What the skip costs, on a dark pill at the right end of its name's row. Nothing for a card without.</summary>
	private static void DrawCost(ImGui gui, ImRect row, GuideEntry entry, float height)
	{
		if (entry.Cost.Length == 0)
		{
			return;
		}

		float size = gui.Style.Layout.TextSize * _costSize;
		float width = UiText.Width(gui, entry.Cost, size) + height;
		ImRect pill = new(row.Right - width, row.Y + (row.H - height) * 0.5f, width, height);

		gui.Canvas.Rect(pill, Color.Style.Surface.Track, height * 0.5f);
		UiText.Centre(gui, entry.Cost, entry.Colour, pill, size);
	}

	/// <summary>A muted bracket or arrow of the chain. Returns where the next part starts.</summary>
	private static float ChainText(ImGui gui, ImRect row, float x, string text, float size)
	{
		float width = UiText.Width(gui, text, size);

		UiText.Draw(gui, text, UiText.Muted(gui), new ImRect(x, row.Y, width + size, row.H), size, 0f);

		return x + width;
	}

	private float PageLines(ImGui gui, GuidePage page, float width, float line)
	{
		float lines = _titleLines;

		foreach (GuideBlock block in page.Blocks)
		{
			lines += BlockLines(gui, block, width, line) + _blockGapLines;
		}

		return lines;
	}

	private float BlockLines(ImGui gui, GuideBlock block, float width, float line)
	{
		return block.Kind switch
		{
			GuideBlockKind.Cards => CardLines(gui, block, width, line),
			GuideBlockKind.Chain => _chainLines,
			_ => TextHeight(gui, block.Text, width) / line
		};
	}

	private float TextHeight(ImGui gui, string text, float width)
	{
		return UiRichText.Height(gui, text, width, gui.Style.Layout.TextSize * _bodySize, _palette);
	}

	/// <summary>Every row of cards, each as tall as its longest rule needs, with the gaps between them.</summary>
	private float CardLines(ImGui gui, GuideBlock block, float width, float line)
	{
		float lines = 0f;
		float cardWidth = CardWidth(gui, width, block.Columns);

		for (int first = 0; first < block.Entries.Length; first += block.Columns)
		{
			lines += CardRowLines(gui, block, first, cardWidth, line) + _cardGapLines;
		}

		return lines - _cardGapLines;
	}

	/// <summary>A row of cards: a name row and the longest rule of the row, inside the card's padding.</summary>
	private float CardRowLines(ImGui gui, GuideBlock block, int first, float cardWidth, float line)
	{
		float size = gui.Style.Layout.TextSize * _cardSize;
		float pad = line * _padShare;
		float tallest = 0f;

		for (int index = first; index < Mathf.Min(first + block.Columns, block.Entries.Length); index++)
		{
			tallest = Mathf.Max(tallest,
				UiRichText.Height(gui, block.Entries[index].Effect, cardWidth - pad * 3f, size, _palette));
		}

		float text = tallest > 0f ? tallest + pad : 0f;

		return _nameLines + (text + pad * 2f) / line;
	}

	private void DrawBlock(ImGui gui, UiColumn body, float line, GuideBlock block)
	{
		switch (block.Kind)
		{
			case GuideBlockKind.Cards:
				DrawCards(gui, body, line, block);
				break;
			case GuideBlockKind.Chain:
				DrawChain(gui, body.Row(_chainLines), block.Entries);
				break;
			case GuideBlockKind.Example:
				DrawText(gui, body, line, block.Text, UiText.Muted(gui));
				break;
			default:
				DrawText(gui, body, line, block.Text, UiText.Default(gui));
				break;
		}
	}

	/// <summary>Running text as tall as its lines.</summary>
	private void DrawText(ImGui gui, UiColumn body, float line, string text, Color32 colour)
	{
		float height = TextHeight(gui, text, body.Width);

		UiRichText.Draw(gui, text, colour, body.Row(height / line), gui.Style.Layout.TextSize * _bodySize, _palette);
	}

	/// <summary>
	///     The skips in the order a skip takes them, each as its badge and name with an arrow between: Broken in
	///     brackets first, then the cheapest to the dearest.
	/// </summary>
	private void DrawChain(ImGui gui, ImRect row, GuideEntry[] skips)
	{
		float size = gui.Style.Layout.TextSize * _nameSize;
		float x = ChainText(gui, row, row.X, "(", size);

		x = ChainText(gui, row, ChainLink(gui, row, x, skips[0], size), ")", size);

		for (int index = 1; index < skips.Length; index++)
		{
			x = ChainLink(gui, row, ChainText(gui, row, x, "  >  ", size), skips[index], size);
		}
	}

	/// <summary>A skip's badge and its name in its color. Returns where the next part starts.</summary>
	private float ChainLink(ImGui gui, ImRect row, float x, GuideEntry entry, float size)
	{
		float badge = row.H * 0.75f;
		float name = x + badge * 1.25f;
		float width = UiText.Width(gui, entry.Name, size);

		DrawSymbol(gui, new ImRect(x, row.Y + (row.H - badge) * 0.5f, badge, badge), entry);
		UiText.Draw(gui, entry.Name, entry.Colour, new ImRect(name, row.Y, width + size, row.H), size, 0f);

		return name + width;
	}

	/// <summary>The cards side by side, row after row.</summary>
	private void DrawCards(ImGui gui, UiColumn body, float line, GuideBlock block)
	{
		float cardWidth = CardWidth(gui, body.Width, block.Columns);

		for (int first = 0; first < block.Entries.Length; first += block.Columns)
		{
			if (first > 0)
			{
				body.Space(_cardGapLines);
			}

			DrawCardRow(gui, body.Row(CardRowLines(gui, block, first, cardWidth, line)), block, first, cardWidth, line);
		}
	}

	private void DrawCardRow(ImGui gui, ImRect row, GuideBlock block, int first, float cardWidth, float line)
	{
		for (int index = first; index < Mathf.Min(first + block.Columns, block.Entries.Length); index++)
		{
			float x = row.X + (cardWidth + Gap(gui)) * (index - first);

			DrawCard(gui, new ImRect(x, row.Y, cardWidth, row.H), block.Entries[index], line);
		}
	}

	/// <summary>The stripe in the card's color, its symbol and name with any cost beside, and its rule under them.</summary>
	private void DrawCard(ImGui gui, ImRect card, GuideEntry entry, float line)
	{
		float pad = line * _padShare;
		float size = line * _nameLines;
		ImRect symbol = new(card.X + pad * 2f, card.Top - pad - size, size, size);
		float x = symbol.Right + pad * 1.5f;
		ImRect name = new(x, symbol.Y, card.Right - x - pad, size);

		gui.Canvas.Rect(card, Color.Style.Surface.Tile, pad * 1.5f);
		gui.Canvas.Rect(new ImRect(card.X, card.Y + pad * 2f, line * _stripeShare, card.H - pad * 4f), entry.Colour);
		DrawSymbol(gui, symbol, entry);

		UiText.Draw(gui, entry.Name, entry.Colour, name, gui.Style.Layout.TextSize * _nameSize, 0f);
		DrawCost(gui, name, entry, size * 0.85f);
		UiRichText.Draw(gui, entry.Effect, UiText.Default(gui), new ImRect(card.X + pad * 2f, card.Y + pad,
			card.W - pad * 3f, symbol.Y - card.Y - pad * 1.5f), gui.Style.Layout.TextSize * _cardSize, _palette);
	}

	/// <summary>The Skip button's own picture for a skip, the icon otherwise, a dot in the entry's color without either.</summary>
	private void DrawSymbol(ImGui gui, ImRect rect, GuideEntry entry)
	{
		if (entry.Skip != SkipKind.None)
		{
			ControlPanel.SkipBadge(gui, rect, entry.Skip, _medals, _settings.Goal, _settings.SkipMedal);
			return;
		}

		if (entry.Icon != UiIcon.None)
		{
			UiIcons.Draw(gui, rect, entry.Icon, entry.Colour);
			return;
		}

		gui.Canvas.Circle(rect.Center, rect.H * 0.3f, entry.Colour);
	}
}
