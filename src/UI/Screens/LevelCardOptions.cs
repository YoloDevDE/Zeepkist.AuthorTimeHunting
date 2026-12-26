using System;
using System.Collections.Generic;
using System.Linq;
using AuthorTimeHunting.UI.Hud;
using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.Util;
using BepInEx.Configuration;
using Imui.Controls;
using Imui.Core;
using UnityEngine;

namespace AuthorTimeHunting.UI.Screens;

/// <summary>
///     The Level Card's options, an island of its own under the header while open: the layout, Mirror, and the
///     medals and the splits as checkboxes, each with its choices under it while ticked.
/// </summary>
public class LevelCardOptions
{
	/// <summary>How big the words are, as a multiple of the theme's text.</summary>
	private const float _textSize = 0.85f;

	/// <summary>The room between two rows, in rows.</summary>
	private const float _rowGapRows = 0.2f;

	/// <summary>How big a checkbox is, against its row.</summary>
	private const float _boxShare = 0.7f;

	private const string _layoutLabel = "Layout";

	private const string _mirrorLabel = "Mirror";

	private const string _medalsLabel = "Medals";

	private const string _listLabel = "List";

	private const string _splitsLabel = "Splits";

	private const string _rowsLabel = "Rows";

	private const string _numbersLabel = "Numbers";

	private static readonly LevelCardLayout[] _layouts =
		[LevelCardLayout.Auto, LevelCardLayout.Full, LevelCardLayout.Compact];

	private static readonly MedalListMode[] _medalModes =
	[
		MedalListMode.FromMinimum, MedalListMode.Relevant, MedalListMode.Next, MedalListMode.Adjacent,
		MedalListMode.All
	];

	private static readonly SplitRowMode[] _splitRows =
		[SplitRowMode.All, SplitRowMode.Adjacent, SplitRowMode.Driven, SplitRowMode.Last];

	private static readonly SplitColumnMode[] _splitColumns =
	[
		SplitColumnMode.Full, SplitColumnMode.Time, SplitColumnMode.Delta, SplitColumnMode.Speed,
		SplitColumnMode.Compact
	];

	public bool Open { get; set; }

	/// <summary>
	///     How big the island is with <paramref name="pad" /> around its rows: as wide as its widest choices, so it
	///     keeps its width while a checkbox opens or closes.
	/// </summary>
	public Vector2 Size(ImGui gui, float pad)
	{
		float row = gui.GetRowHeight();
		float gap = gui.Style.Layout.InnerSpacing;
		float chips = new[]
		{
			ChipsWidth(gui, _layouts.Select(LayoutName)), ChipsWidth(gui, _medalModes.Select(MedalName)),
			ChipsWidth(gui, _splitRows.Select(mode => mode.ToString())),
			ChipsWidth(gui, _splitColumns.Select(mode => mode.ToString()))
		}.Max();
		int rows = Rows();

		return new Vector2(LabelWidth(gui) + gap * 2f + chips + pad * 2f,
			row * rows + row * _rowGapRows * (rows - 1) + pad * 2f);
	}

	/// <summary>Every option, one row each, from the top of <paramref name="inner" /> down.</summary>
	public void Draw(ImGui gui, ImRect inner)
	{
		PluginConfig config = Plugin.Instance.MyConfig;
		float row = gui.GetRowHeight();
		float chips = inner.X + LabelWidth(gui) + gui.Style.Layout.InnerSpacing * 2f;
		UiColumn rows = new(inner, row);

		Choice(gui, rows.Row(1f), chips, _layoutLabel, _layouts, config.LevelCardLayout, LayoutName);
		rows.Space(_rowGapRows);
		Check(gui, rows.Row(1f), _mirrorLabel, config.MirrorLevelCard);
		rows.Space(_rowGapRows);
		DrawMedals(gui, rows, chips);
		DrawSplits(gui, rows, chips);
	}

	/// <summary>The medals' checkbox, and which medals they list while ticked.</summary>
	private static void DrawMedals(ImGui gui, UiColumn rows, float chips)
	{
		PluginConfig config = Plugin.Instance.MyConfig;

		Check(gui, rows.Row(1f), _medalsLabel, config.ShowLevelCardMedals);
		rows.Space(_rowGapRows);

		if (!config.ShowLevelCardMedals.Value)
		{
			return;
		}

		Choice(gui, rows.Row(1f), chips, _listLabel, _medalModes, config.LevelCardMedals, MedalName);
		rows.Space(_rowGapRows);
	}

	/// <summary>The splits' checkbox, and which checkpoints and numbers they show while ticked.</summary>
	private static void DrawSplits(ImGui gui, UiColumn rows, float chips)
	{
		PluginConfig config = Plugin.Instance.MyConfig;

		Check(gui, rows.Row(1f), _splitsLabel, config.Splits);

		if (!config.Splits.Value)
		{
			return;
		}

		rows.Space(_rowGapRows);
		Choice(gui, rows.Row(1f), chips, _rowsLabel, _splitRows, config.SplitRows, mode => mode.ToString());
		rows.Space(_rowGapRows);
		Choice(gui, rows.Row(1f), chips, _numbersLabel, _splitColumns, config.SplitColumns, mode => mode.ToString());
	}

	/// <summary>How many rows show: four always, one more under ticked medals, two more under ticked splits.</summary>
	private static int Rows()
	{
		PluginConfig config = Plugin.Instance.MyConfig;
		int medals = config.ShowLevelCardMedals.Value ? 1 : 0;
		int splits = config.Splits.Value ? 2 : 0;

		return 4 + medals + splits;
	}

	/// <summary>
	///     A label, and from <paramref name="left" /> on one chip per choice, the picked one lit. A chip picks its
	///     choice.
	/// </summary>
	private static void Choice<T>(ImGui gui, ImRect row, float left, string label, T[] choices, ConfigEntry<T> entry,
		Func<T, string> name)
	{
		float gap = gui.Style.Layout.InnerSpacing;
		float x = left;

		Label(gui, new ImRect(row.X, row.Y, left - row.X, row.H), label);

		foreach (T choice in choices)
		{
			string text = name(choice);
			ImRect chip = new(x, row.Y, ChipWidth(gui, text), row.H);

			x = chip.Right + gap;

			if (Chip(gui, chip, text, Equals(entry.Value, choice)))
			{
				entry.Value = choice;
			}
		}
	}

	/// <summary>A small button with its word on it, lit while picked. Says whether it was clicked.</summary>
	private static bool Chip(ImGui gui, ImRect chip, string text, bool picked)
	{
		uint id = gui.GetNextControlId();
		bool clicked = gui.InvisibleButton(id, chip);
		Color32 hovered = gui.IsControlHovered(id) ? Color.Style.Surface.ButtonHovered : Color.Style.Surface.Button;
		Color32 back = picked ? Color.Style.Action.Skip : hovered;
		Color32 colour = picked ? Color.Style.Surface.White : Color.Style.Text.Default;

		gui.Canvas.Rect(chip, back, chip.H * 0.3f);
		UiText.Centre(gui, text, colour, chip, TextSize(gui));

		return clicked;
	}

	/// <summary>A checkbox and its word, the whole row clickable. Flips <paramref name="entry" />.</summary>
	private static void Check(ImGui gui, ImRect row, string label, ConfigEntry<bool> entry)
	{
		float size = row.H * _boxShare;
		ImRect box = new(row.X, row.Center.y - size * 0.5f, size, size);
		float textLeft = box.Right + gui.Style.Layout.InnerSpacing * 2f;
		ImRect hit = new(row.X, row.Y, textLeft - row.X + UiText.Width(gui, label, TextSize(gui)), row.H);
		uint id = gui.GetNextControlId();

		if (gui.InvisibleButton(id, hit))
		{
			entry.Value = !entry.Value;
		}

		DrawBox(gui, box, entry.Value, gui.IsControlHovered(id));
		Label(gui, new ImRect(textLeft, row.Y, row.Right - textLeft, row.H), label);
	}

	/// <summary>The box: lit with a check while ticked, an outline while not.</summary>
	private static void DrawBox(ImGui gui, ImRect box, bool ticked, bool hovered)
	{
		float radius = box.H * 0.2f;

		if (!ticked)
		{
			gui.Canvas.Rect(box, hovered ? Color.Style.Surface.ButtonHovered : Color.Style.Surface.Button, radius);
			gui.Canvas.RectOutline(box, Color.Style.Text.Muted, 1f, radius);
			return;
		}

		gui.Canvas.Rect(box, Color.Style.Action.Skip, radius);
		UiIcons.Draw(gui, box.WithPadding(box.H * 0.15f), UiIcon.Check, Color.Style.Surface.White);
	}

	private static void Label(ImGui gui, ImRect rect, string text)
	{
		UiText.Draw(gui, text, Color.Style.Text.Default, rect, TextSize(gui), 0f);
	}

	/// <summary>How wide the labels are: the widest word, or a checkbox and its word, whichever is wider.</summary>
	private static float LabelWidth(ImGui gui)
	{
		float size = TextSize(gui);
		float box = gui.GetRowHeight() * _boxShare + gui.Style.Layout.InnerSpacing * 2f;
		float words = new[] { _layoutLabel, _listLabel, _rowsLabel, _numbersLabel }
			.Max(label => UiText.Width(gui, label, size));
		float checks = new[] { _mirrorLabel, _medalsLabel, _splitsLabel }
			.Max(label => UiText.Width(gui, label, size));

		return Mathf.Max(words, box + checks);
	}

	private static float ChipsWidth(ImGui gui, IEnumerable<string> texts)
	{
		float gap = gui.Style.Layout.InnerSpacing;

		return texts.Sum(text => ChipWidth(gui, text) + gap) - gap;
	}

	private static float ChipWidth(ImGui gui, string text)
	{
		return UiText.Width(gui, text, TextSize(gui)) + gui.GetRowHeight() * 0.8f;
	}

	private static float TextSize(ImGui gui)
	{
		return gui.Style.Layout.TextSize * _textSize;
	}

	private static string LayoutName(LevelCardLayout layout)
	{
		return layout.ToString();
	}

	private static string MedalName(MedalListMode mode)
	{
		return mode switch
		{
			MedalListMode.FromMinimum => "Minimum",
			_ => mode.ToString()
		};
	}
}
