using System;
using System.Collections.Generic;
using System.Linq;
using AuthorTimeHunting.Gamemodes;
using AuthorTimeHunting.History;
using AuthorTimeHunting.Menu;
using AuthorTimeHunting.RunBar;
using AuthorTimeHunting.Trophies;
using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.Util;
using Imui.Controls;
using Imui.Core;
using UnityEngine;

namespace AuthorTimeHunting.Start;

/// <summary>
///     The Start Window's tutorial to a mode, a page at a time like a board game's rulebook: first what a hunt is,
///     then its levels, its target, how a level is won or lost, the clock, the skips and the pause menu. An overview
///     sums it up on the page that starts the hunt.
/// </summary>
public class StartGuide
{
	/// <summary>Heights in lines: a page's banner, a card's name row, a row of rule tiles.</summary>
	private const float _titleLines = 1.5f;

	private const float _nameLines = 0.95f;
	private const float _ruleLines = 1.4f;

	/// <summary>How tall a screenshot is, in lines.</summary>
	private const float _pictureLines = 7f;

	/// <summary>The room under every block, and between two rows of cards, in lines.</summary>
	private const float _blockGapLines = 0.3f;

	private const float _cardGapLines = 0.25f;

	/// <summary>How many rule tiles stand side by side on the start page.</summary>
	private const int _ruleColumns = 3;

	/// <summary>Where the page about the clock is, which a hunt without one leaves out.</summary>
	private const int _timerPage = 4;

	/// <summary>Sizes as a multiple of the theme's text.</summary>
	private const float _titleSize = 1.3f;

	private const float _nameSize = 1f;
	private const float _leadSize = 1.25f;
	private const float _bodySize = 1f;
	private const float _cardSize = 0.95f;
	private const float _costSize = 0.75f;

	/// <summary>The room inside a card, as a share of a line.</summary>
	private const float _padShare = 0.2f;

	/// <summary>The skip that ends the hunt.</summary>
	private const string _finalSkip = "Final Skip";

	private readonly MedalArt _medals;

	/// <summary>Each keyword's look on the HUD - its color, and its medal where it names one.</summary>
	private readonly Dictionary<string, UiKeyword> _palette;

	/// <summary>The rules the start page shows as tiles.</summary>
	private readonly List<ReportRow> _rules;

	private readonly RunSettings _settings;

	/// <summary>The width and line the pages were measured at: words are measured once.</summary>
	private float _measuredLine;

	private float _measuredWidth;

	/// <summary>How tall each page of the tutorial is, in lines.</summary>
	private float[] _pageLines = [];

	private float _tallestPage;

	public StartGuide(RunSettings settings, string description, MedalArt medals, Texture2D pauseMenu)
	{
		_medals = medals;
		_settings = settings;
		_palette = Palette(settings, medals);
		Tutorial = Pages(settings, pauseMenu);
		_rules = RuleRows.Shown(settings);
		Trophies = EligibleTrophies.Of(settings);
		Overview = new GuidePage(
			"TARGET: " + RuleRows.Target(settings).ToUpperInvariant(),
			UiIcon.Flag,
			MedalColours.Of(settings.Goal),
			[GuideBlock.Paragraph(description)]
		);
	}

	/// <summary>The tutorial's pages, in order. The last one asks whether you are ready.</summary>
	public GuidePage[] Tutorial { get; }

	/// <summary>The page that starts the hunt: its target and the mode in a sentence, over the rules as tiles.</summary>
	public GuidePage Overview { get; }

	/// <summary>The trophies the hunt can earn, beside the first level on the start page.</summary>
	public List<TrophyKind> Trophies { get; }

	/// <summary>A page of the tutorial: its banner on top, the rest in the middle of the room the tallest page needs.</summary>
	public void Draw(ImGui gui, UiColumn body, float line, int index)
	{
		GuidePage page = Tutorial[index];

		Title(gui, body, page, square => UiIcons.Draw(gui, square, page.Icon, page.Colour));
		body.Space((_tallestPage - _pageLines[index]) * 0.5f);
		DrawBlocks(gui, body, line, page);
	}

	/// <summary>The start page's middle. A hop runs along its tiles from <paramref name="since" /> on.</summary>
	public void DrawOverview(ImGui gui, UiColumn body, float line, float since)
	{
		Title(gui, body, Overview, square => UiWidgets.Medal(gui, square, _medals.Of(_settings.Goal), Overview.Colour));
		DrawBlocks(gui, body, line, Overview);
		RuleTiles.DrawAll(
			gui,
			body.Row(RuleTiles.Rows(_rules.Count, _ruleColumns) * _ruleLines),
			_rules,
			_settings,
			_ruleColumns,
			since
		);
	}

	/// <summary>How tall the overview comes out at <paramref name="width" />, in lines: the start page's middle.</summary>
	public float OverviewLines(ImGui gui, float width, float line)
	{
		return PageLines(gui, Overview, width, line) + RuleTiles.Rows(_rules.Count, _ruleColumns) * _ruleLines;
	}

	/// <summary>How tall the tutorial's tallest page comes out at <paramref name="width" />, in lines: every page gets that room.</summary>
	public float TutorialLines(ImGui gui, float width, float line)
	{
		if (Mathf.Approximately(width, _measuredWidth) && Mathf.Approximately(line, _measuredLine))
		{
			return _tallestPage;
		}

		_measuredWidth = width;
		_measuredLine = line;
		_pageLines = Tutorial.Select(page => PageLines(gui, page, width, line)).ToArray();
		_tallestPage = _pageLines.Max();

		return _tallestPage;
	}

	/// <summary>What Broken is for: Kacky and ZDL levels are a rule of play here.</summary>
	private static GuideEntry[] BrokenLevels()
	{
		return
		[
			Card(SkipKind.None, UiIcon.Cone, "Impossible", "The level **cannot be finished**.", Color.Style.Skip.Broken),
			Card(
				SkipKind.None,
				UiIcon.Thief,
				"Cheated",
				"Its author time is **cheated**, so nobody can beat it fairly.",
				Color.Style.Status.Bad
			),
			Card(
				SkipKind.None,
				UiIcon.Tornado,
				"Kacky or ZDL",
				"Not meant for a hunt. Kacky levels mostly have **Kacky** or **KIZ** in " + "their name: Kacky in Zeepkist.",
				Color.Style.Tier.Epic
			),
		];
	}

	private static GuideEntry Card(SkipKind skip, UiIcon icon, string name, string text, Color32 colour)
	{
		return new GuideEntry(skip, icon, name, text, "", colour);
	}

	private static float CardWidth(ImGui gui, float width, int columns)
	{
		return (width - Gap(gui) * (columns - 1)) / columns;
	}

	/// <summary>What a level taken and a level lost bring in a hunt with cards.</summary>
	private static GuideEntry[] Cards(RunSettings settings)
	{
		if (!settings.DealsCards)
		{
			return [];
		}

		return
		[
			Card(SkipKind.None, UiIcon.Layers, "Good Card", RulebookText.GoodCard(settings), Color.Style.Status.Positive),
			Card(SkipKind.None, UiIcon.LayersFull, "Bad Card", RulebookText.BadCard(settings), Color.Style.Status.Bad),
		];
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

	private static float Gap(ImGui gui)
	{
		return gui.Style.Layout.Spacing * 3f;
	}

	/// <summary>What to know about the levels: of a playlist its order and end, else which ones, how long, how often.</summary>
	private static GuideEntry[] Levels(RunSettings settings)
	{
		if (!settings.RandomPlaylist)
		{
			return
			[
				Card(
					SkipKind.None,
					UiIcon.Playlist,
					settings.ShufflePlaylist ? "Random Order" : "In Order",
					RulebookText.PlaylistOrder(settings),
					Color.Style.Text.LevelName
				),
				Card(
					SkipKind.None,
					UiIcon.Flag,
					"At the End",
					GamemodeRules.PlaylistThrough(settings),
					Color.Style.Clock.Overtime
				),
			];
		}

		string pool = RulebookText.Pool(settings);
		string rerolls = GamemodeRules.Rerolls(settings);
		List<GuideEntry> cards =
		[
			Card(SkipKind.None, UiIcon.Stopwatch, "Short Levels", RulebookText.Length(), Color.Style.Status.Positive),
		];

		if (pool != null)
		{
			cards.Insert(0, Card(SkipKind.None, UiIcon.Compass, "Special Levels", pool, Color.Style.Tier.Mythic));
		}

		if (settings.RejectDuplicateLevels)
		{
			cards.Add(
				Card(SkipKind.None, UiIcon.Repeat, "No Repeats", "No level comes up **twice** in a hunt.", Color.Style.Tier.Epic)
			);
		}

		if (rerolls != null)
		{
			cards.Add(Card(SkipKind.None, UiIcon.Restart, "First Level", rerolls, Color.Style.Status.Info));
		}

		return cards.ToArray();
	}

	private static UiKeyword Look(Color32 colour)
	{
		return new UiKeyword(colour, null);
	}

	/// <summary>How to open the pause menu, a screenshot of it where there is one, and what is on its sides.</summary>
	private static GuideBlock[] Menus(Texture2D pauseMenu)
	{
		GuideBlock intro = GuideBlock.Paragraph(RulebookText.PauseMenu());
		GuideEntry[] sides = Sides();
		GuideBlock cards = GuideBlock.Cards(sides);

		if (pauseMenu == null)
		{
			return [intro, cards];
		}

		return [intro, GuideBlock.Screenshot(pauseMenu), cards];
	}

	/// <summary>The two ways a level ends, and what brings the next one.</summary>
	private static GuideEntry[] Outcomes(RunSettings settings)
	{
		return
		[
			Card(SkipKind.None, UiIcon.Check, "Won", RulebookText.Won(), Color.Style.Status.Positive),
			Card(SkipKind.None, UiIcon.Heartbreak, "Lost", RulebookText.GiveUp(settings), Color.Style.Status.Bad),
			Card(
				SkipKind.None,
				UiIcon.Play,
				"Next Level",
				RulebookText.NextLevel(settings, Plugin.Instance.MyConfig.Autoskip.Value),
				Color.Style.Text.LevelName
			),
		];
	}

	private static GuidePage[] Pages(RunSettings settings, Texture2D pauseMenu)
	{
		List<GuidePage> pages =
		[
			new(
				"WELCOME TO AUTHOR TIME HUNTING",
				UiIcon.Flag,
				Color.Zeepkist.Medal.AuthorText,
				[
					GuideBlock.Lead(RulebookText.Goal(settings)), GuideBlock.Cards(Parameters(settings)),
					GuideBlock.Paragraph(RulebookText.Flow(settings)),
				]
			),
			new(
				"THE LEVELS",
				settings.RandomPlaylist ? UiIcon.Dice : UiIcon.Playlist,
				Color.Style.Text.LevelName,
				[GuideBlock.Paragraph(RulebookText.Source(settings)), GuideBlock.Cards(Levels(settings))],
				HudSpot.LevelCard
			),
			new("YOUR TARGET", UiIcon.Bullseye, MedalColours.Of(settings.Goal), Winning(settings), HudSpot.Target),
			new(
				"WIN OR LOSE",
				UiIcon.Trophy,
				Color.Style.Status.Positive,
				[GuideBlock.Cards(Outcomes(settings)), GuideBlock.Example(RulebookText.ScoreExample(settings))],
				HudSpot.Score
			),
			new("THE TIMER", UiIcon.Alarm, Color.Style.Status.Bad, Timer(settings), HudSpot.Timer),
			new(
				"WHEN A LEVEL IS TOO HARD",
				UiIcon.Skip,
				Color.Style.Status.Missed,
				[GuideBlock.Paragraph(RulebookText.SkipIntro(settings)), GuideBlock.Cards(Skips(settings))],
				HudSpot.Skip
			),
			new(
				"BROKEN LEVELS",
				UiIcon.Warning,
				Color.Style.Skip.Broken,
				[
					GuideBlock.Paragraph(RulebookText.BrokenIntro()), GuideBlock.Cards(BrokenLevels()),
					GuideBlock.Paragraph(RulebookText.BrokenResult(settings)),
				],
				HudSpot.Broken
			),
			new("THE PAUSE MENU", UiIcon.Pause, Color.Style.Status.Info, Menus(pauseMenu)),
			new(
				"ARE YOU READY?",
				UiIcon.Check,
				Color.Style.Status.Positive,
				[
					GuideBlock.Lead("That is all you need to know."), GuideBlock.Cards(Parameters(settings)),
					GuideBlock.Paragraph("Press Ready to see your first level, and Start once you want to go."),
				]
			),
		];

		if (!settings.Timed)
		{
			pages.RemoveAt(_timerPage);
		}

		return pages.ToArray();
	}

	/// <summary>The keywords of the rules, each in the color the HUD shows it in, a medal in front where it names one.</summary>
	private static Dictionary<string, UiKeyword> Palette(RunSettings settings, MedalArt medals)
	{
		UiKeyword goal = new(MedalColours.Of(settings.Goal), medals.Of(settings.Goal));
		UiKeyword clock = Look(Color.Style.Status.Bad);
		UiKeyword levels = Look(Color.Style.Text.LevelName);
		UiKeyword free = Look(Color.Style.Skip.Free);
		UiKeyword penalty = Look(Color.Style.Skip.Penalty);
		UiKeyword broken = Look(Color.Style.Action.Broken);
		UiKeyword skip = Look(Color.Style.Action.Skip);
		UiKeyword warning = Look(Color.Style.Status.Warning);

		Dictionary<string, UiKeyword> palette = new()
		{
			[RulebookText.Keyword(settings.SkipMedal)] =
				new UiKeyword(MedalColours.Of(settings.SkipMedal), medals.Of(settings.SkipMedal)),
			["first skip"] = free,
			[$"first {settings.FreeSkips} skips"] = free,
			["free skip"] = free,
			["for free"] = free,
			["penalty skip"] = penalty,
			["ends the hunt"] = penalty,
			["final skip"] = Look(Color.Style.Status.Alert),
			["overtime"] = warning,
			["drive"] = Look(Color.Style.Status.Good),
			["respawn"] = Look(Color.Style.Status.Good),
			["crash"] = Look(Color.Style.Status.Good),
			["photo mode"] = Look(Color.Style.Status.Good),
			["cross the finish"] = Look(Color.Style.Action.Pause),
			["life"] = penalty,
			["lives"] = penalty,
			["loading"] = Look(Color.Style.Action.Pause),
			["broken"] = broken,
			["/ath broken"] = broken,
			["ath broken"] = broken,
			["cannot be finished"] = broken,
			["cheated"] = broken,
			["kacky"] = broken,
			["kiz"] = broken,
			["skip"] = skip,
			["/fs"] = skip,
			["ath skip"] = skip,
			["get your time back"] = Look(Color.Style.Status.Positive),
			["ath pause"] = Look(Color.Style.Action.Pause),
			["won"] = Look(Color.Style.Status.Positive),
			["opponent"] = clock,
			["timer"] = clock,
			["lose time"] = clock,
			["00:00"] = clock,
			["target"] = goal,
			["targets"] = goal,
			[RulebookText.RandomLevels] = levels,
			[RulebookText.SetPlaylist] = levels,
			[$"'{settings.PlaylistName}'"] = levels,
			["give up"] = penalty,
			["start"] = Look(Color.Style.Action.Pause),
			["escape"] = Look(Color.Style.Action.Pause),
			["no clock"] = Look(Color.Style.Status.Good),
		};

		palette[RulebookText.Keyword(settings.Goal)] = goal;
		palette[RulebookText.Medals(settings.Goal)] = goal;
		palette[RulebookText.Timer(settings.DurationMs)] = clock;
		palette[RulebookText.Timer(settings.TargetBonusMs)] = Look(Color.Style.Status.Positive);
		palette[PenaltyText.Short(settings)] = penalty;

		return palette;
	}

	/// <summary>What makes this hunt: its target, its time and its levels.</summary>
	private static GuideEntry[] Parameters(RunSettings settings)
	{
		bool counts = settings.Timed || settings.LevelLimitMinutes > 0;
		Color32 colour = counts ? Color.Style.Status.Bad : Color.Style.Status.Good;

		GuideEntry[] parameters =
		[
			TargetCard(settings, "Your **target** on every level."),
			Card(SkipKind.None, UiIcon.Alarm, RulebookText.ClockName(settings), RulebookText.ClockRole(settings), colour),
			Card(
				SkipKind.None,
				settings.RandomPlaylist ? UiIcon.Dice : UiIcon.Playlist,
				settings.RandomPlaylist ? "Random Levels" : "Set Playlist",
				RulebookText.LevelsRole(settings),
				Color.Style.Text.LevelName
			),
		];

		if (settings.LifeCount == 0)
		{
			return parameters;
		}

		string lives = settings.LifeCount == 1 ? "1 Life" : $"{settings.LifeCount} Lives";

		return [.. parameters, Card(SkipKind.None, UiIcon.Heart, lives, RulebookText.Lives(), Color.Style.Status.Bad)];
	}

	/// <summary>The two sides of the pause menu, the hunt's only while the settings show it, and the ways without it.</summary>
	private static GuideEntry[] Sides()
	{
		GuideEntry left = Card(SkipKind.None, UiIcon.Flag, "Left: ATH", RulebookText.MenuLeft(), Color.Zeepkist.Medal.AuthorText);
		GuideEntry without = Card(
			SkipKind.None,
			UiIcon.Info,
			"Without the Menu",
			RulebookText.SkipWays(),
			Color.Style.Status.Positive
		);

		if (!Plugin.Instance.MyConfig.PauseMenuHuntButtons.Value)
		{
			return [left, without];
		}

		return
		[
			left, Card(SkipKind.None, UiIcon.Skip, "Right: Hunt", RulebookText.MenuRight(), Color.Style.Status.Info), without,
		];
	}

	/// <summary>
	///     The skips in the order they are used: the cheapest to the dearest, and last the Final Skip that ends the
	///     hunt. Without a penalty every skip is free, so there is one.
	/// </summary>
	private static GuideEntry[] Skips(RunSettings settings)
	{
		if (!settings.SkipsCost && settings.LifeCount > 0)
		{
			return
			[
				new GuideEntry(
					SkipKind.Life,
					UiIcon.None,
					"Skip",
					RulebookText.AnySkip(settings),
					"-1 LIFE",
					Color.Style.Status.Bad
				),
				.. Cards(settings),
			];
		}

		if (!settings.SkipsCost)
		{
			return
			[
				new GuideEntry(
					SkipKind.FreeSkip,
					UiIcon.None,
					"Skip",
					RulebookText.AnySkip(settings),
					"FREE",
					Color.Style.Skip.Free
				),
			];
		}

		List<GuideEntry> skips = [];

		if (settings.HasSkipMedal)
		{
			skips.Add(
				new GuideEntry(
					SkipKind.Gold,
					UiIcon.None,
					"Consolation Skip",
					RulebookText.ConsolationSkip(settings),
					"FREE",
					MedalColours.Of(settings.SkipMedal)
				)
			);
		}

		if (settings.FreeSkips > 0)
		{
			skips.Add(
				new GuideEntry(
					SkipKind.FreeSkip,
					UiIcon.None,
					"Free Skip",
					RulebookText.FreeSkip(settings),
					$"{settings.FreeSkips}x FREE",
					Color.Style.Skip.Free
				)
			);
		}

		skips.Add(
			new GuideEntry(
				SkipKind.Penalty,
				UiIcon.None,
				"Penalty Skip",
				RulebookText.PenaltySkip(settings),
				"-" + PenaltyText.Short(settings),
				Color.Style.Status.Bad
			)
		);
		skips.Add(
			new GuideEntry(
				SkipKind.EndsRun,
				UiIcon.None,
				_finalSkip,
				RulebookText.FinalSkip(settings),
				"GAME OVER",
				Color.Style.Status.Alert
			)
		);

		return skips.ToArray();
	}

	/// <summary>The hunt's target with its medal, or a die where every level has another one.</summary>
	private static GuideEntry TargetCard(RunSettings settings, string text)
	{
		if (settings.HuntsRandomTargets)
		{
			return Card(SkipKind.None, UiIcon.Dice, settings.GoalName, text, Color.Style.Tier.Mythic);
		}

		return Card(SkipKind.Author, UiIcon.None, settings.GoalName, text, MedalColours.Of(settings.Goal));
	}

	/// <summary>The timer you play against: when it runs, when it stops and what comes after it.</summary>
	private static GuideBlock[] Timer(RunSettings settings)
	{
		List<GuideEntry> cards =
		[
			Card(SkipKind.None, UiIcon.Play, "Runs", RulebookText.ClockRuns(), Color.Style.Status.Positive),
			Card(SkipKind.None, UiIcon.Pause, "Stops", RulebookText.ClockStops(settings), Color.Style.Status.Close),
		];
		string overtime = RulebookText.Overtime(settings);

		if (overtime != null)
		{
			cards.Add(Card(SkipKind.None, UiIcon.Fire, "Overtime", overtime, Color.Style.Clock.Overtime));
		}

		return
		[
			GuideBlock.Lead(RulebookText.Opponent()), GuideBlock.Paragraph(RulebookText.Clock(settings)),
			GuideBlock.Cards(cards.ToArray()), GuideBlock.Example(RulebookText.ClockExample(settings)),
		];
	}

	/// <summary>A page's name on a banner in its color, its symbol big in front.</summary>
	private static void Title(ImGui gui, UiColumn body, GuidePage page, Action<ImRect> symbol)
	{
		ImRect banner = body.Row(_titleLines - _blockGapLines);
		float pad = banner.H * 0.14f;
		float size = banner.H - pad * 2f;
		ImRect square = new(banner.X + pad * 2f, banner.Y + pad, size, size);
		float x = square.Right + pad * 2f;

		UiTile.Back(gui, banner, page.Colour, UiTile.BannerTint, banner.H * 0.18f);
		symbol(square);
		UiText.Draw(
			gui,
			page.Title,
			Color.Style.Text.Strong,
			new ImRect(x, banner.Y, banner.Right - x - pad, banner.H),
			gui.Style.Layout.TextSize * _titleSize,
			0f
		);
		body.Space(_blockGapLines);
	}

	/// <summary>What a target is, the one of this hunt, how often you may try, and an example.</summary>
	private static GuideBlock[] Winning(RunSettings settings)
	{
		GuideEntry[] cards =
		[
			TargetCard(settings, RulebookText.Target(settings)),
			Card(SkipKind.None, UiIcon.Restart, "Attempts", RulebookText.Attempts(settings), Color.Style.Attempt.Number),
		];

		return
		[
			GuideBlock.Paragraph(RulebookText.Targets(settings)), GuideBlock.Cards(cards),
			GuideBlock.Example(RulebookText.LevelExample(settings)),
		];
	}

	private float BlockLines(ImGui gui, GuideBlock block, float width, float line)
	{
		return block.Kind switch
		{
			GuideBlockKind.Cards => CardLines(gui, block, width, line),
			GuideBlockKind.Screenshot => _pictureLines,
			GuideBlockKind.Lead => TextHeight(gui, block.Text, width, _leadSize) / line,
			_ => TextHeight(gui, block.Text, width, _bodySize) / line,
		};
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
			tallest = Mathf.Max(
				tallest,
				UiRichText.Height(gui, block.Entries[index].Effect, cardWidth - pad * 3f, size, _palette)
			);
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
			case GuideBlockKind.Screenshot:
				gui.Image(block.Picture, body.Row(_pictureLines), true);
				break;
			case GuideBlockKind.Example:
				DrawText(gui, body, line, block.Text, UiText.Muted(gui), _bodySize);
				break;
			case GuideBlockKind.Lead:
				DrawText(gui, body, line, block.Text, Color.Style.Text.Strong, _leadSize);
				break;
			default:
				DrawText(gui, body, line, block.Text, UiText.Default(gui), _bodySize);
				break;
		}
	}

	private void DrawBlocks(ImGui gui, UiColumn body, float line, GuidePage page)
	{
		foreach (GuideBlock block in page.Blocks)
		{
			DrawBlock(gui, body, line, block);
			body.Space(_blockGapLines);
		}
	}

	/// <summary>A card: its symbol and name with any cost beside, and its rule under them.</summary>
	private void DrawCard(ImGui gui, ImRect card, GuideEntry entry, float line)
	{
		float pad = line * _padShare;
		float size = line * _nameLines;
		ImRect symbol = new(card.X + pad * 2f, card.Top - pad - size, size, size);
		float x = symbol.Right + pad * 1.5f;
		ImRect name = new(x, symbol.Y, card.Right - x - pad, size);

		gui.Canvas.Rect(card, Color.Style.Surface.Tile, pad * 1.5f);
		DrawSymbol(gui, symbol, entry);

		UiText.Draw(gui, entry.Name, entry.Colour, name, gui.Style.Layout.TextSize * _nameSize, 0f);
		DrawCost(gui, name, entry, size * 0.85f);
		UiRichText.Draw(
			gui,
			entry.Effect,
			UiText.Default(gui),
			new ImRect(card.X + pad * 2f, card.Y + pad, card.W - pad * 3f, symbol.Y - card.Y - pad * 1.5f),
			gui.Style.Layout.TextSize * _cardSize,
			_palette,
			UiAlign.Left,
			false
		);
	}

	private void DrawCardRow(ImGui gui, ImRect row, GuideBlock block, int first, float cardWidth, float line)
	{
		for (int index = first; index < Mathf.Min(first + block.Columns, block.Entries.Length); index++)
		{
			float x = row.X + (cardWidth + Gap(gui)) * (index - first);

			DrawCard(gui, new ImRect(x, row.Y, cardWidth, row.H), block.Entries[index], line);
		}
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

	/// <summary>Running text as tall as its lines.</summary>
	private void DrawText(ImGui gui, UiColumn body, float line, string text, Color32 colour, float size)
	{
		float height = TextHeight(gui, text, body.Width, size);

		UiRichText.Draw(
			gui,
			text,
			colour,
			body.Row(height / line),
			gui.Style.Layout.TextSize * size,
			_palette,
			UiAlign.Left,
			false
		);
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

	private float TextHeight(ImGui gui, string text, float width, float size)
	{
		return UiRichText.Height(gui, text, width, gui.Style.Layout.TextSize * size, _palette);
	}
}
