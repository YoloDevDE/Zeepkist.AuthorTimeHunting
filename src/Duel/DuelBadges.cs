using System.Collections.Generic;
using System.Linq;
using AuthorTimeHunting.Cards;
using AuthorTimeHunting.Gamemodes;
using AuthorTimeHunting.RunBar;
using AuthorTimeHunting.Service;
using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.Util;
using Imui.Controls;
using Imui.Core;
using UnityEngine;

namespace AuthorTimeHunting.Duel;

/// <summary>What the Duel Progress says in symbols: how each level went, the lives and the cards.</summary>
public static class DuelBadges
{
	/// <summary>The room around a symbol, as a share of the row's height.</summary>
	private const float _pad = 0.1f;

	private const float _openDot = 0.18f;

	/// <summary>How wide a row of this height is with <paramref name="count" /> symbols.</summary>
	public static float Width(ImRect row, int count)
	{
		return row.H * count;
	}

	/// <summary>How many symbols the levels take: one each, the newest ones as far as they fit.</summary>
	public static int LevelCount(ImRect row, DuelEntry entry)
	{
		return Mathf.Min(LevelsOf(entry).Count, Mathf.FloorToInt(row.W / row.H));
	}

	/// <summary>
	///     One symbol for every level, the same as on the Skip button: the medal, the medal of a Consolation Skip, a coin for a
	///     Free Skip, a broken heart for a life. A dot is the level being played.
	/// </summary>
	public static void DrawLevels(ImGui gui, ImRect rect, DuelEntry entry, RunSettings rules)
	{
		MedalArt medals = Plugin.Instance.Services.Medals;
		List<SkipKind> levels = LevelsOf(entry);
		int count = LevelCount(rect, entry);

		for (int i = 0; i < count; i++)
		{
			SkipKind kind = levels[levels.Count - count + i];
			ImRect cell = Cell(rect, i);

			if (kind == SkipKind.None)
			{
				gui.Canvas.Circle(cell.Center, cell.H * _openDot, Color.Style.Text.Muted);
				continue;
			}

			ControlPanel.SkipBadge(gui, cell.WithPadding(cell.H * _pad), kind, medals, rules.Goal, rules.SkipMedal);
		}
	}

	/// <summary>A heart for every life the duel starts with, the lost ones faint.</summary>
	public static void DrawLives(ImGui gui, ImRect rect, DuelEntry entry, int lives)
	{
		for (int life = 0; life < lives; life++)
		{
			ImRect cell = Cell(rect, life);

			UiIcons.Draw(gui, cell.WithPadding(cell.H * _pad), UiIcon.Heart,
				life < entry.Score.Lives ? Color.Style.Status.Bad : Color.Style.Surface.TileHovered);
		}
	}

	/// <summary>The cards that count right now: their symbols, then their names.</summary>
	public static void DrawCards(ImGui gui, ImRect rect, DuelEntry entry, float size)
	{
		List<HuntCard> cards = entry.Cards;

		for (int i = 0; i < cards.Count; i++)
		{
			ImRect cell = Cell(rect, i);

			UiIcons.Draw(gui, cell.WithPadding(cell.H * _pad), cards[i].Icon, ColorOf(cards[i]));
		}

		float symbols = Width(rect, cards.Count) + gui.Style.Layout.InnerSpacing;
		ImRect names = new(rect.X + symbols, rect.Y, Mathf.Max(1f, rect.W - symbols), rect.H);
		string text = string.Join(", ", cards.Select(card => card.Name));

		UiText.Draw(gui, text, Color.Style.Text.Default, names, UiText.Fit(gui, text, size, names.W), 0f);
	}

	/// <summary>A symbol with a short text behind it.</summary>
	public static void DrawValue(ImGui gui, ImRect rect, UiIcon icon, string text, Color32 color, float size)
	{
		ImRect symbol = rect.TakeLeft(rect.H, gui.Style.Layout.InnerSpacing, out ImRect words);

		UiIcons.Draw(gui, symbol.WithPadding(rect.H * _pad), icon, color);
		UiText.Draw(gui, text, color, words, UiText.Fit(gui, text, size, words.W), 0f);
	}

	private static List<SkipKind> LevelsOf(DuelEntry entry)
	{
		List<SkipKind> levels = entry.Score.Past.ToList();

		if (entry.Score.Level > 0 && !entry.Score.HasTarget && !entry.Score.Over)
		{
			levels.Add(SkipKind.None);
		}

		return levels;
	}

	private static Color32 ColorOf(HuntCard card)
	{
		return card.Good ? Color.Style.Status.Good : Color.Style.Status.Bad;
	}

	private static ImRect Cell(ImRect row, int index)
	{
		return new ImRect(row.X + row.H * index, row.Y, row.H, row.H);
	}
}
