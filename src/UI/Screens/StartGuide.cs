using System.Collections.Generic;
using AuthorTimeHunting.Gamemodes;
using AuthorTimeHunting.UI.Hud;
using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.UI.Views;
using AuthorTimeHunting.Util;
using Imui.Core;
using UnityEngine;

namespace AuthorTimeHunting.UI.Screens;

/// <summary>
///     The Start Window's guide to a mode, the way a game's tutorial introduces it: the loop in three steps, the
///     items with what each one does and costs, and what each color on the HUD means.
/// </summary>
public class StartGuide
{
	/// <summary>Heights in lines: a section's label, the loop's tiles, an item card, the color chips.</summary>
	private const float _labelLines = 0.75f;

	private const float _loopLines = 1.5f;
	private const float _cardLines = 2.2f;
	private const float _chipLines = 1f;

	/// <summary>The room between two sections, and between two rows of cards, in lines.</summary>
	private const float _sectionGapLines = 0.45f;

	private const float _cardGapLines = 0.25f;

	private const int _columns = 3;

	/// <summary>Sizes as a multiple of the theme's text.</summary>
	private const float _labelSize = 0.75f;

	private const float _nameSize = 1.1f;
	private const float _effectSize = 0.85f;
	private const float _costSize = 0.75f;

	/// <summary>The room inside a tile or card, as a share of a line.</summary>
	private const float _padShare = 0.2f;

	/// <summary>How wide the colored stripe down a card's left edge is, as a share of a line.</summary>
	private const float _stripeShare = 0.08f;

	private const string _arrow = ">";

	private readonly GuideEntry[] _colors;

	private readonly GuideEntry[] _items;

	private readonly GuideEntry[] _loop;

	private readonly MedalArt _medals;

	private readonly RunSettings _settings;

	public StartGuide(RunSettings settings, MedalArt medals)
	{
		_medals = medals;
		_settings = settings;
		_loop = Loop(settings);
		_items = Items(settings);
		_colors = Colors();
	}

	/// <summary>How tall the whole guide is, in lines.</summary>
	public float Lines
	{
		get
		{
			int cardRows = (_items.Length + _columns - 1) / _columns;
			float cards = _cardLines * cardRows + _cardGapLines * (cardRows - 1);

			return _labelLines * 3f + _loopLines + cards + _chipLines + _sectionGapLines * 2f;
		}
	}

	public void Draw(ImGui gui, UiColumn body)
	{
		Label(gui, body, "THE LOOP");
		DrawLoop(gui, body.Row(_loopLines));
		body.Space(_sectionGapLines);

		Label(gui, body, "YOUR ITEMS");
		DrawItems(gui, body);
		body.Space(_sectionGapLines);

		Label(gui, body, "COLORS");
		DrawColors(gui, body.Row(_chipLines));
	}

	private static GuideEntry[] Loop(RunSettings settings)
	{
		string drive = settings.RandomPlaylist ? "Drive a random level" : "Drive the playlist's level";

		return
		[
			new GuideEntry(SkipKind.None, UiIcon.Play, drive, "", "", Color.Style.Text.LevelName),
			new GuideEntry(SkipKind.Author, UiIcon.None, "Beat the " + settings.GoalName.ToLowerInvariant(), "", "",
				Color.Zeepkist.Medal.AuthorText),
			new GuideEntry(SkipKind.None, UiIcon.Skip, "On to the next level", "", "", Color.Style.Status.Positive)
		];
	}

	/// <summary>Every item the mode hands out. Free skips, time bonus and overtime only when the mode has them.</summary>
	private static GuideEntry[] Items(RunSettings settings)
	{
		if (!settings.Timed)
		{
			return UntimedItems();
		}

		GuideEntry freeSkip = new(SkipKind.FreeSkip, UiIcon.None, "Free Skip", "Skip any level.",
			$"{settings.FreeSkips}x FREE", Color.Style.Status.FreeSkip);
		GuideEntry goldSkip = new(SkipKind.Gold, UiIcon.None, settings.SkipName + " Skip",
			settings.SkipName + " taken? Skip on.", "FREE",
			Color.Zeepkist.Medal.Gold);
		GuideEntry penaltySkip = new(SkipKind.Penalty, UiIcon.None, "Penalty Skip", "Skip without a medal.",
			"-" + TimeFormatter.FormatDuration(settings.PenaltyTimeMs), Color.Style.Status.Penalty);
		GuideEntry timeBonus = new(SkipKind.None, UiIcon.Hourglass, "Time Gain",
			RunSettings.NameOf(settings.BonusMedal) + " taken? Time back.",
			"+" + TimeFormatter.FormatDuration(settings.TargetBonusMs), Color.Style.Status.Positive);
		GuideEntry broken = new(SkipKind.None, UiIcon.Warning, "Broken", "Level can't be finished?", "TIME BACK",
			Color.Style.Action.Broken);
		GuideEntry pause = new(SkipKind.None, UiIcon.Pause, "Pause", "Take a break.", "CLOCK STOPS",
			Color.Style.Action.Pause);
		GuideEntry overtime = new(SkipKind.None, UiIcon.Stopwatch, "Overtime", "Clock hits 0? Finish this run.",
			"SUDDEN DEATH", Color.Style.Status.Warning);

		List<GuideEntry> items = [freeSkip, goldSkip, penaltySkip, timeBonus, broken, pause, overtime];

		if (settings.FreeSkips <= 0)
		{
			items.Remove(freeSkip);
		}

		if (settings.TargetBonusMs <= 0)
		{
			items.Remove(timeBonus);
		}

		if (!settings.Overtime)
		{
			items.Remove(overtime);
		}

		return items.ToArray();
	}

	private static GuideEntry[] UntimedItems()
	{
		return
		[
			new GuideEntry(SkipKind.FreeSkip, UiIcon.None, "Skip", "Skip any level.", "FREE",
				Color.Style.Status.FreeSkip),
			new GuideEntry(SkipKind.None, UiIcon.Warning, "Broken", "Level can't be finished?", "SKIP",
				Color.Style.Action.Broken),
			new GuideEntry(SkipKind.None, UiIcon.Pause, "Pause", "Take a break.", "ANY TIME", Color.Style.Action.Pause)
		];
	}

	/// <summary>The colors the HUD speaks in, each with what it says.</summary>
	private static GuideEntry[] Colors()
	{
		return
		[
			Chip("Author", Color.Zeepkist.Medal.AuthorText),
			Chip("Gold", Color.Zeepkist.Medal.Gold),
			Chip("Free", Color.Style.Status.FreeSkip),
			Chip("Time's fine", Color.Style.Status.Good),
			Chip("Getting tight", Color.Style.Status.Warning),
			Chip("Costs you", Color.Style.Status.Penalty)
		];
	}

	private static GuideEntry Chip(string name, Color32 colour)
	{
		return new GuideEntry(SkipKind.None, UiIcon.None, name, "", "", colour);
	}

	private static void Label(ImGui gui, UiColumn body, string text)
	{
		UiText.Draw(gui, text, UiText.Muted(gui), body.Row(_labelLines), gui.Style.Layout.TextSize * _labelSize, 0f);
	}

	/// <summary>The three steps side by side, an arrow between each two.</summary>
	private void DrawLoop(ImGui gui, ImRect row)
	{
		float text = gui.Style.Layout.TextSize;
		float arrow = UiText.Width(gui, _arrow, text * _nameSize) * 3f;
		float width = (row.W - arrow * (_loop.Length - 1)) / _loop.Length;

		for (int step = 0; step < _loop.Length; step++)
		{
			float x = row.X + (width + arrow) * step;

			DrawStep(gui, new ImRect(x, row.Y, width, row.H), _loop[step]);
			DrawArrow(gui, new ImRect(x + width, row.Y, arrow, row.H), step);
		}
	}

	private void DrawStep(ImGui gui, ImRect tile, GuideEntry entry)
	{
		float pad = tile.H * _padShare;
		float size = tile.H - pad * 2f;
		ImRect symbol = new(tile.X + pad, tile.Y + pad, size, size);
		float x = symbol.Right + pad;

		gui.Canvas.Rect(tile, Color.Style.Surface.Tile, pad);
		DrawSymbol(gui, symbol, entry);
		UiText.Draw(gui, entry.Name, UiText.Default(gui), new ImRect(x, tile.Y, tile.Right - x - pad, tile.H),
			gui.Style.Layout.TextSize * _nameSize, 0f);
	}

	private void DrawArrow(ImGui gui, ImRect rect, int step)
	{
		if (step >= _loop.Length - 1)
		{
			return;
		}

		UiText.Centre(gui, _arrow, UiText.Muted(gui), rect, gui.Style.Layout.TextSize * _nameSize);
	}

	/// <summary>The cards in rows of three, left to right and then down.</summary>
	private void DrawItems(ImGui gui, UiColumn body)
	{
		for (int first = 0; first < _items.Length; first += _columns)
		{
			DrawCardRow(gui, NextCardRow(body, first), first);
		}
	}

	private void DrawCardRow(ImGui gui, ImRect row, int first)
	{
		float gap = gui.Style.Layout.Spacing * 3f;
		float width = (row.W - gap * (_columns - 1)) / _columns;
		int count = Mathf.Min(_columns, _items.Length - first);

		for (int column = 0; column < count; column++)
		{
			DrawCard(gui, new ImRect(row.X + (width + gap) * column, row.Y, width, row.H), _items[first + column]);
		}
	}

	private static ImRect NextCardRow(UiColumn body, int item)
	{
		if (item > 0)
		{
			body.Space(_cardGapLines);
		}

		return body.Row(_cardLines);
	}

	/// <summary>The stripe in the item's color, its symbol, its name and what it does, and the cost in the corner.</summary>
	private void DrawCard(ImGui gui, ImRect card, GuideEntry entry)
	{
		float line = card.H / _cardLines;
		float pad = line * _padShare;
		float text = gui.Style.Layout.TextSize;
		float size = line * 1.1f;
		ImRect symbol = new(card.X + pad * 2f, card.Top - pad - size, size, size);
		float x = symbol.Right + pad * 1.5f;
		float width = card.Right - x - pad;

		gui.Canvas.Rect(card, Color.Style.Surface.Tile, pad * 1.5f);
		gui.Canvas.Rect(new ImRect(card.X, card.Y + pad * 2f, line * _stripeShare, card.H - pad * 4f), entry.Colour);
		DrawSymbol(gui, symbol, entry);

		UiText.Draw(gui, entry.Name, entry.Colour, new ImRect(x, card.Top - pad - line * 0.7f, width, line * 0.7f),
			text * _nameSize, 0f);
		UiText.Draw(gui, entry.Effect, UiText.Default(gui), new ImRect(x, card.Top - pad - line * 1.3f, width,
			line * 0.6f), text * _effectSize, 0f);
		DrawCost(gui, card, entry, pad, line * 0.6f);
	}

	/// <summary>What the item costs, on a dark pill in the card's bottom right corner.</summary>
	private static void DrawCost(ImGui gui, ImRect card, GuideEntry entry, float pad, float height)
	{
		float size = gui.Style.Layout.TextSize * _costSize;
		float width = UiText.Width(gui, entry.Cost, size) + height;
		ImRect pill = new(card.Right - pad - width, card.Y + pad, width, height);

		gui.Canvas.Rect(pill, Color.Style.Surface.Track, height * 0.5f);
		UiText.Centre(gui, entry.Cost, entry.Colour, pill, size);
	}

	/// <summary>Each color as a dot and its meaning, in a row of pills.</summary>
	private void DrawColors(ImGui gui, ImRect row)
	{
		float size = gui.Style.Layout.TextSize;
		float gap = gui.Style.Layout.Spacing * 3f;
		float x = row.X;

		foreach (GuideEntry chip in _colors)
		{
			float width = row.H * 1.2f + UiText.Width(gui, chip.Name, size);
			ImRect pill = new(x, row.Y, width, row.H);

			gui.Canvas.Rect(pill, Color.Style.Surface.Tile, row.H * 0.5f);
			gui.Canvas.Circle(new Vector2(pill.X + row.H * 0.5f, pill.Center.y), row.H * 0.22f, chip.Colour);
			UiText.Draw(gui, chip.Name, UiText.Default(gui), new ImRect(pill.X + row.H * 0.9f, row.Y,
				width - row.H * 0.9f, row.H), size, 0f);

			x += width + gap;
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
}
