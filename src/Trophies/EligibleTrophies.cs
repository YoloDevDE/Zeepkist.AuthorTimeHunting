using System.Collections.Generic;
using System.Linq;
using AuthorTimeHunting.Gamemodes;
using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.Util;
using Imui.Controls;
using Imui.Core;
using UnityEngine;

namespace AuthorTimeHunting.Trophies;

/// <summary>
///     The trophies a hunt with the given rules can earn, as small chips on a panel, the rarest first, with a check on
///     the ones collected. A mythic only shows once it is earned, as "???" unless mythics are revealed.
/// </summary>
public static class EligibleTrophies
{
	private const float _titleRows = 1.2f;

	/// <summary>The room around a chip's symbol and check, as a share of its height.</summary>
	private const float _chipPad = 0.15f;

	/// <summary>How much of its line the note takes, beside Reveal Mythics.</summary>
	private const float _noteShare = 0.65f;

	private const string _note = "The mythics you have not found yet are not listed.";

	public static void Draw(ImGui gui, RunSettings rules, int columns)
	{
		TrophyCabinet cabinet = Plugin.Instance.Services.Trophies;
		List<TrophyKind> kinds = Of(rules);

		float pad = UiMetrics.Gap(gui);
		float gap = pad * 0.5f;
		float chip = UiMetrics.ButtonHeight(gui);
		int lines = (kinds.Count + columns - 1) / columns;
		float top = gui.GetRowHeight() * (_titleRows + 1f) + gap;

		gui.AddSpacing(pad);

		ImRect panel = gui.AddLayoutRect(gui.GetLayoutWidth(), pad * 2f + top + lines * (chip + gap));
		ImRect inner = panel.WithPadding(pad);

		gui.Canvas.Rect(panel, Color.Style.Surface.Panel, pad * 0.5f);
		DrawTitle(gui, inner, kinds, kinds.Count(kind => cabinet.Of(kind.Title) != null));

		for (int i = 0; i < kinds.Count; i++)
		{
			float y = inner.Top - top - chip - i / columns * (chip + gap);
			ImRect line = new(inner.X, y, inner.W, chip);

			DrawChip(gui, UiWidgets.Column(gui, line, i % columns, columns), kinds[i], cabinet.Of(kinds[i].Title) != null);
		}
	}

	/// <summary>The trophies a hunt with these rules can earn, the rarest first, without the mythics not found yet.</summary>
	public static List<TrophyKind> Of(RunSettings rules)
	{
		TrophyCabinet cabinet = Plugin.Instance.Services.Trophies;

		return TrophyCatalog.Collectible.Where(kind => kind.IsEligible(rules))
			.Where(kind => kind.Tier != TrophyTier.Mythic || cabinet.Of(kind.Title) != null)
			.OrderByDescending(kind => kind.Tier)
			.ToList();
	}

	/// <summary>The symbol and the name in the tier's color. How to earn it stands on the card beside the page.</summary>
	private static void DrawChip(ImGui gui, ImRect chip, TrophyKind kind, bool collected)
	{
		Color32 tier = TrophyCatalog.ColorOf(kind.Tier);
		float pad = chip.H * _chipPad;
		float side = chip.H - pad * 2f;
		ImRect symbol = new(chip.X + pad, chip.Y + pad, side, side);
		ImRect check = new(chip.Right - pad - side, chip.Y + pad, side, side);
		ImRect name = new(symbol.Right + pad, chip.Y, (collected ? check.X : chip.Right) - symbol.Right - pad * 2f, chip.H);

		UiFocus.Register(gui.GetNextControlId(), chip);
		UiFields.Describe(
			gui,
			chip,
			kind.ShownTitle,
			$"{kind.ShownHowTo}. {kind.Tier}, {(collected ? "collected" : "not collected yet")}."
		);
		gui.Canvas.Rect(chip, Color.Style.Surface.Track, chip.H * _chipPad);
		gui.Canvas.RectOutline(chip, tier, Mathf.Max(1f, chip.H * 0.03f), chip.H * _chipPad);
		AwardChips.DrawSymbol(gui, symbol, kind, tier, kind.Hidden);
		UiText.Draw(
			gui,
			kind.ShownTitle,
			tier,
			name,
			UiText.Fit(gui, kind.ShownTitle, gui.Style.Layout.TextSize * 0.85f, name.W),
			0f
		);

		if (!collected)
		{
			return;
		}

		UiIcons.Draw(gui, check, UiIcon.Check, Color.Style.Status.Good);
	}

	private static void DrawTitle(ImGui gui, ImRect area, List<TrophyKind> kinds, int collected)
	{
		UiColumn rows = new(area, gui.GetRowHeight());
		ImRect title = rows.Row(_titleRows);
		float text = gui.Style.Layout.TextSize;

		UiWidgets.Heading(gui, title, "ELIGIBLE TROPHIES");
		UiText.Draw(
			gui,
			$"{UiNumbers.Text(collected)} of {UiNumbers.Text(kinds.Count)} collected",
			Color.Style.Text.Default,
			title,
			text,
			1f
		);

		ImRect note = rows.Row(1f).TakeLeft(area.W * _noteShare, out ImRect reveal);

		UiText.Draw(gui, _note, Color.Style.Text.Muted, note, UiText.Fit(gui, _note, text * 0.85f, note.W), 0f);

		if (kinds.All(kind => kind.Tier != TrophyTier.Mythic))
		{
			return;
		}

		MythicSwitch.Draw(gui, reveal);
	}
}
