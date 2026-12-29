using System.Collections.Generic;
using System.Linq;
using AuthorTimeHunting.Gamemodes;
using AuthorTimeHunting.History;
using AuthorTimeHunting.Share;
using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.Util;
using Imui.Controls;
using Imui.Core;
using UnityEngine;

namespace AuthorTimeHunting.Menu;

/// <summary>
///     A card with every rule of the setup at a glance, whichever tab is open: the target's medal on top with a button
///     for the code, and under it a colored tile for each rule. A tile hops when its rule changes, and has a
///     dot while it is not the preset's.
/// </summary>
public class SetupSummary
{
	/// <summary>How much of the card's width Copy Code takes.</summary>
	private const float _buttonShare = 0.32f;

	/// <summary>How tall the top and a tile are, in lines.</summary>
	private const float _topLines = 2.6f;

	private const float _tileLines = 1.9f;

	private const int _columns = 2;

	/// <summary>How low a line may get, in rows, before the card is left out.</summary>
	private const float _leastRows = 0.6f;

	/// <summary>How big the words are, in heights of their line.</summary>
	private const float _labelSize = 0.95f;

	private const float _valueSize = 0.8f;

	/// <summary>How much of its color a tile, the top, and a tile that just changed have.</summary>
	private const float _tint = 0.16f;

	private const float _topTint = 0.28f;

	private const float _changedTint = 0.55f;

	/// <summary>How long a tile hops, in seconds, and how much its symbol grows.</summary>
	private const float _hopSeconds = 0.45f;

	private const float _hop = 0.35f;

	/// <summary>How big the dot of a changed rule is, in lines.</summary>
	private const float _dotLines = 0.32f;

	/// <summary>What each tile said last, and when that changed.</summary>
	private readonly Dictionary<string, (string Value, float ChangedAt)> _seen = new();

	/// <summary>Draws the card at the bottom of <paramref name="room" />, or nothing when it does not fit.</summary>
	public void Draw(ImGui gui, ImRect room, string title, string code, RunSettings setup, IReadOnlyList<ReportRow> rules,
		IReadOnlyList<SetupChange> changes)
	{
		float pad = UiMetrics.Gap(gui);
		float gap = pad * 0.5f;
		int rows = (rules.Count + _columns - 1) / _columns;
		float spare = room.H - pad * 2f - gap * rows;
		float lines = _topLines + rows * _tileLines;
		float line = Mathf.Min(gui.GetRowHeight(), spare / lines);

		if (line < gui.GetRowHeight() * _leastRows)
		{
			return;
		}

		ImRect card = new(room.X, room.Y, room.W, pad * 2f + gap * rows + line * lines);
		ImRect inner = card.WithPadding(pad);
		Color32 accent = MedalColours.Of(setup.Goal);
		ImRect top = new(inner.X, inner.Top - line * _topLines, inner.W, line * _topLines);

		gui.Canvas.Rect(card, Color.Style.Surface.Panel, pad * 0.6f);
		gui.Canvas.RectOutline(card, accent, 2f, pad * 0.6f);
		DrawTop(gui, top, title, code, setup, accent);
		DrawDot(gui, top, RuleRows.TargetLabel, line * _dotLines, changes);
		DrawTiles(gui, new ImRect(inner.X, inner.Y, inner.W, top.Y - gap - inner.Y), rules, line, setup, changes);
	}

	/// <summary>The target's medal, big, the gamemode's name with the target under it, and Copy Code.</summary>
	private static void DrawTop(ImGui gui, ImRect rect, string title, string code, RunSettings setup, Color32 accent)
	{
		float pad = rect.H * 0.12f;
		float width = rect.W * _buttonShare;
		float height = Mathf.Min(UiMetrics.ButtonHeight(gui), rect.H - pad * 2f);
		ImRect medal = new(rect.X + pad, rect.Y + pad, rect.H - pad * 2f, rect.H - pad * 2f);
		ImRect button = new(rect.Right - pad - width, rect.Center.y - height * 0.5f, width, height);
		ImRect words = new(medal.Right + pad, medal.Y, button.X - medal.Right - pad * 2f, medal.H);
		ImRect name = new(words.X, words.Center.y, words.W, words.H * 0.5f);
		ImRect target = new(words.X, words.Y, words.W, words.H * 0.5f);

		gui.Canvas.Rect(rect, Tinted(accent, _topTint), rect.H * 0.14f);
		UiWidgets.Medal(gui, medal, Plugin.Instance.Services.Medals.Of(setup.Goal), accent);
		UiText.Draw(gui, title, Color.Style.Text.Strong, name, name.H * _valueSize, 0f);
		UiText.Draw(gui, RuleRows.Target(setup), accent, target, target.H * _valueSize, 0f);

		if (!UiWidgets.IconButton(gui, button, UiIcon.Copy, "Copy Code", Color.Style.Action.Skip))
		{
			return;
		}

		RuleCodeClipboard.Copy(code);
	}

	/// <summary>Two tiles side by side, row after row. A last one alone takes the whole width.</summary>
	private void DrawTiles(ImGui gui, ImRect area, IReadOnlyList<ReportRow> rules, float line, RunSettings setup,
		IReadOnlyList<SetupChange> changes)
	{
		float gap = UiMetrics.Gap(gui) * 0.5f;
		float height = line * _tileLines;

		for (int i = 0; i < rules.Count; i++)
		{
			bool alone = i == rules.Count - 1 && i % _columns == 0;
			float width = alone ? area.W : (area.W - gap) / _columns;
			float left = area.X + i % _columns * (width + gap);
			float top = area.Top - i / _columns * (height + gap);

			ImRect tile = new(left, top - height, width, height);

			DrawTile(gui, tile, rules[i], setup);
			DrawDot(gui, tile, rules[i].Label, line * _dotLines, changes);
		}
	}

	/// <summary>A rule in its own color: its symbol at the left, its name small over what it is set to.</summary>
	private void DrawTile(ImGui gui, ImRect tile, ReportRow rule, RunSettings setup)
	{
		Color32 accent = Accent(rule.Label);
		float hop = Hop(rule);
		float pad = tile.H * 0.14f;
		float side = tile.H - pad * 2f;
		float grown = side * 0.8f * (1f + _hop * hop);
		ImRect badge = new(tile.X + pad, tile.Y + pad, side, side);
		ImRect symbol = new(badge.Center.x - grown * 0.5f, badge.Center.y - grown * 0.5f, grown, grown);
		ImRect words = new(badge.Right + pad, badge.Y, tile.Right - badge.Right - pad * 2f, side);
		ImRect label = new(words.X, words.Y + words.H * 0.58f, words.W, words.H * 0.42f);
		ImRect value = new(words.X, words.Y, words.W, words.H * 0.58f);

		gui.Canvas.Rect(tile, Tinted(accent, Mathf.Lerp(_tint, _changedTint, hop)), tile.H * 0.18f);
		DrawSymbol(gui, symbol, rule.Label, accent, setup);
		UiText.Draw(gui, rule.Label.ToUpperInvariant(), accent, label, label.H * _labelSize, 0f);
		UiText.Draw(gui, rule.Value, Color.Style.Text.Strong, value, value.H * _valueSize, 0f);
	}

	/// <summary>A dot in the upper right corner of a rule the player changed.</summary>
	private static void DrawDot(ImGui gui, ImRect tile, string label, float size, IReadOnlyList<SetupChange> changes)
	{
		if (changes.All(change => change.Label != label))
		{
			return;
		}

		gui.Canvas.Circle(new Vector2(tile.Right - size, tile.Top - size), size * 0.5f, SetupChanges.Accent);
	}

	/// <summary>The game's own art where it has some for the rule, else a symbol in the tile's color.</summary>
	private static void DrawSymbol(ImGui gui, ImRect rect, string label, Color32 accent, RunSettings setup)
	{
		MedalArt art = Plugin.Instance.Services.Medals;

		switch (label)
		{
			case RuleRows.PerSkipLabel:
				UiWidgets.Medal(gui, rect, art.Skull, accent);
				return;
			case RuleRows.FreeSkipsLabel:
				UiWidgets.Medal(gui, rect, art.Supercoin, accent);
				return;
			case RuleRows.AttemptsLabel when setup.AttemptLimit == 1:
				UiWidgets.Medal(gui, rect, art.YannicEyes, accent);
				return;
			case RuleRows.LevelsLabel when !setup.RandomPlaylist:
				UiIcons.Draw(gui, rect, UiIcon.Playlist, accent);
				return;
			case RuleRows.PlayersLabel when !setup.Multiplayer:
				UiIcons.Draw(gui, rect, UiIcon.One, accent);
				return;
			default:
				UiIcons.Draw(gui, rect, Icon(label), accent);
				return;
		}
	}

	private static UiIcon Icon(string label)
	{
		return label switch
		{
			RuleRows.PlayersLabel => UiIcon.People,
			RuleRows.ClockLabel => UiIcon.Alarm,
			RuleRows.TimeGainLabel => UiIcon.Hourglass,
			RuleRows.EndsAfterLabel => UiIcon.Flag,
			RuleRows.LevelsLabel => UiIcon.Dice,
			_ => UiIcon.Repeat
		};
	}

	private static Color32 Accent(string label)
	{
		return label switch
		{
			RuleRows.PlayersLabel => Color.Style.Text.Yours,
			RuleRows.ClockLabel => Color.Style.Status.Overtime,
			RuleRows.TimeGainLabel => Color.Style.Status.Positive,
			RuleRows.EndsAfterLabel => Color.Style.Tier.Mythic,
			RuleRows.LevelsLabel => Color.Style.Status.FreeSkip,
			RuleRows.PerSkipLabel => Color.Style.Status.Bad,
			RuleRows.FreeSkipsLabel => Color.Zeepkist.Medal.Gold,
			_ => Color.Style.Tier.Epic
		};
	}

	/// <summary>1 the moment the rule changed, down to 0 when its tile is at rest. A rule seen first does not hop.</summary>
	private float Hop(ReportRow rule)
	{
		if (!_seen.TryGetValue(rule.Label, out (string Value, float ChangedAt) last))
		{
			_seen[rule.Label] = (rule.Value, float.MinValue);
			return 0f;
		}

		if (last.Value != rule.Value)
		{
			_seen[rule.Label] = (rule.Value, Time.unscaledTime);
			return 1f;
		}

		return 1f - Mathf.Clamp01((Time.unscaledTime - last.ChangedAt) / _hopSeconds);
	}

	private static Color32 Tinted(Color32 color, float share)
	{
		return new Color32(color.r, color.g, color.b, (byte)(255 * share));
	}
}
