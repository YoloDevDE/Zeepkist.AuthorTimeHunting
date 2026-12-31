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

/// <summary>What the Duel Progress says in symbols: the medals to get, the lives, the skips and the cards.</summary>
public static class DuelBadges
{
	/// <summary>The room around a symbol, as a share of the row's height.</summary>
	private const float _pad = 0.1f;

	/// <summary>How small a medal gets before a number says it instead, as a share of the row's height.</summary>
	private const float _leastTarget = 0.5f;

	private const float _checkSize = 0.7f;

	/// <summary>How wide a row of this height is with <paramref name="count" /> symbols.</summary>
	public static float Width(ImRect row, int count)
	{
		return row.H * count;
	}

	/// <summary>Whether the row has room for a medal for every target. Without a number of targets there is none.</summary>
	public static bool FitsTargets(ImRect row, RunSettings rules)
	{
		return rules.EndTargets > 0 && row.W / rules.EndTargets >= row.H * _leastTarget;
	}

	/// <summary>A medal for every target the duel takes, the ones the player has crossed off with a checkmark, else their number.</summary>
	public static void DrawTargets(ImGui gui, ImRect rect, DuelEntry entry, RunSettings rules)
	{
		Texture2D medal = Plugin.Instance.Services.Medals.Of(rules.Goal);

		if (!FitsTargets(rect, rules))
		{
			ImRect icon = rect.TakeLeft(rect.H, gui.Style.Layout.InnerSpacing, out ImRect count);

			UiWidgets.Medal(gui, icon.WithPadding(rect.H * _pad), medal, Color.Zeepkist.Medal.AuthorText);
			UiText.Draw(gui, entry.CountOf(rules), Color.Style.Text.Strong, count, gui.Style.Layout.TextSize, 0f);
			return;
		}

		for (int target = 0; target < rules.EndTargets; target++)
		{
			DrawTarget(gui, Symbol(rect, target, rules.EndTargets), medal, target < entry.Score.Targets, entry.CheckColor);
		}
	}

	private static void DrawTarget(ImGui gui, ImRect cell, Texture2D medal, bool taken, Color32 check)
	{
		ImRect icon = cell.WithPadding(cell.H * _pad);

		UiWidgets.Medal(gui, icon, medal, Color.Zeepkist.Medal.AuthorText);

		if (!taken)
		{
			return;
		}

		gui.Canvas.Circle(icon.Center, icon.H * 0.52f, Color.Style.Surface.Shade);
		UiIcons.Draw(gui, icon.WithPadding(icon.H * (1f - _checkSize) * 0.5f), UiIcon.Check, check);
	}

	/// <summary>The skips that were neither a target nor a life: with the lower medal, for free, or off a broken level.</summary>
	public static List<SkipKind> SkipsOf(DuelEntry entry)
	{
		return entry.Score.Past.Where(kind => kind is SkipKind.Gold or SkipKind.FreeSkip or SkipKind.Broken).ToList();
	}

	/// <summary>One symbol for every one of those skips, the same as on the Skip button.</summary>
	public static void DrawSkips(ImGui gui, ImRect rect, DuelEntry entry, RunSettings rules)
	{
		MedalArt medals = Plugin.Instance.Services.Medals;
		List<SkipKind> skips = SkipsOf(entry);

		for (int i = 0; i < skips.Count; i++)
		{
			ImRect cell = Symbol(rect, i, skips.Count);

			ControlPanel.SkipBadge(gui, cell.WithPadding(cell.H * _pad), skips[i], medals, rules.Goal, rules.SkipMedal);
		}
	}

	/// <summary>A gold "1" for who is ahead.</summary>
	public static void DrawLeader(ImGui gui, ImRect rect, DuelEntry entry)
	{
		if (!entry.Leads)
		{
			return;
		}

		UiIcons.Draw(gui, rect.WithPadding(rect.H * _pad), UiIcon.One, Color.Zeepkist.Medal.Gold);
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

	private static Color32 ColorOf(HuntCard card)
	{
		return card.Good ? Color.Style.Status.Good : Color.Style.Status.Bad;
	}

	private static ImRect Cell(ImRect row, int index)
	{
		return new ImRect(row.X + row.H * index, row.Y, row.H, row.H);
	}

	/// <summary>The same for a row that has to hold all <paramref name="count" />: they shrink until they fit.</summary>
	private static ImRect Symbol(ImRect row, int index, int count)
	{
		float size = Mathf.Min(row.H, row.W / count);

		return new ImRect(row.X + size * index, row.Center.y - size * 0.5f, size, size);
	}
}
