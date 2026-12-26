using AuthorTimeHunting.LevelCard;
using AuthorTimeHunting.RunBar;
using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.Util;
using BepInEx.Configuration;
using Imui.Controls;
using Imui.Core;
using UnityEngine;

namespace AuthorTimeHunting.Menu;

/// <summary>The HUD's settings, on the Settings page and in the Adjust UI window alike.</summary>
public static class HudSettings
{
	private const int _minPercent = PluginConfig.MinSizePercent;

	private const int _maxPercent = PluginConfig.MaxSizePercent;

	private const int _maxOffset = 500;

	private const float _headingRows = 0.85f;

	private static readonly LevelCardLayout[] _cardLayouts =
		[LevelCardLayout.Auto, LevelCardLayout.Full, LevelCardLayout.Compact];

	private static readonly MedalListMode[] _medalModes =
	[
		MedalListMode.FromMinimum, MedalListMode.Relevant, MedalListMode.Next, MedalListMode.Adjacent,
		MedalListMode.All, MedalListMode.None
	];

	private static readonly SplitRowMode[] _splitRows =
		[SplitRowMode.All, SplitRowMode.Adjacent, SplitRowMode.Driven, SplitRowMode.Last, SplitRowMode.None];

	private static readonly SplitColumnMode[] _splitColumns =
	[
		SplitColumnMode.Full, SplitColumnMode.Time, SplitColumnMode.Delta, SplitColumnMode.Speed,
		SplitColumnMode.Compact
	];

	/// <summary>
	///     The Stopwatch, the Checkpoint Splits, the Run Bar and the Level Card, each under its own heading: its switch first, then
	///     where it
	///     sits, how big it is and what it shows, and a button that puts it all back.
	/// </summary>
	public static void Draw(ImGui gui, PluginConfig config)
	{
		DrawStopwatch(gui, config);
		DrawSplits(gui, config);
		DrawRunBar(gui, config);
		DrawLevelCard(gui, config);
	}

	private static void DrawStopwatch(ImGui gui, PluginConfig config)
	{
		Heading(gui, "STOPWATCH");
		UiFields.Toggle(gui, "Show Stopwatch", config.ShowStopwatch);
		UiFields.Number(gui, "Stopwatch Offset X", config.StopwatchOffsetX, 5, -_maxOffset, _maxOffset);
		UiFields.Number(gui, "Stopwatch Offset Y", config.StopwatchOffsetY, 5, -_maxOffset, _maxOffset);
		UiFields.Slider(gui, "Stopwatch Scale", config.StopwatchScale, 5, _minPercent, _maxPercent, "%");
		UiFields.Slider(gui, "Stopwatch Font", config.StopwatchFont, 5, _minPercent, _maxPercent, "%");
		DrawReset(gui, "Reset Stopwatch",
		[
			config.ShowStopwatch, config.StopwatchOffsetX, config.StopwatchOffsetY, config.StopwatchScale,
			config.StopwatchFont
		]);
	}

	private static void DrawSplits(ImGui gui, PluginConfig config)
	{
		Heading(gui, "CHECKPOINT SPLITS");
		UiFields.Toggle(gui, "Checkpoint Splits", config.Splits);
		config.SplitRows.Value = UiFields.Choice(gui, "Split Rows", config.SplitRows.Value, _splitRows,
			mode => mode.ToString(), config.SplitRows.Description.Description);
		config.SplitColumns.Value = UiFields.Choice(gui, "Split Columns", config.SplitColumns.Value, _splitColumns,
			mode => mode.ToString(), config.SplitColumns.Description.Description);
		DrawReset(gui, "Reset Checkpoint Splits", [config.Splits, config.SplitRows, config.SplitColumns]);
	}

	private static void DrawRunBar(ImGui gui, PluginConfig config)
	{
		Heading(gui, "RUN BAR");
		UiFields.Toggle(gui, "Show Run Bar", config.ShowRunBar);
		RunBarPicker.Draw(gui, config);
		UiFields.Number(gui, "Run Bar Offset X", config.RunBarOffsetX, 5, -_maxOffset, _maxOffset);
		UiFields.Number(gui, "Run Bar Offset Y", config.RunBarOffsetY, 5, -_maxOffset, _maxOffset);
		UiFields.Slider(gui, "Run Bar Scale", config.RunBarScale, 5, _minPercent, _maxPercent, "%");
		UiFields.Slider(gui, "Run Bar Font", config.RunBarFont, 5, _minPercent, _maxPercent, "%");
		UiFields.Slider(gui, "Run Bar Opacity", config.RunBarOpacity, 5, 0, 100, "%");
		DrawReset(gui, "Reset Run Bar",
		[
			config.ShowRunBar, config.RunBarLayout, config.RunBarVertical, config.RunBarHorizontal,
			config.RunBarOffsetX, config.RunBarOffsetY, config.RunBarScale, config.RunBarFont, config.RunBarOpacity
		]);
	}

	private static void DrawLevelCard(ImGui gui, PluginConfig config)
	{
		Heading(gui, "LEVEL CARD");
		UiFields.Toggle(gui, "Show Level Card", config.ShowLevelCard);
		UiFields.Toggle(gui, "Show Level Card Medals", config.ShowLevelCardMedals);
		UiFields.Toggle(gui, "Mirror Level Card", config.MirrorLevelCard);
		UiFields.Slider(gui, "Level Card Scale", config.LevelCardScale, 5, _minPercent, _maxPercent, "%");
		UiFields.Slider(gui, "Level Card Font", config.LevelCardFont, 5, _minPercent, _maxPercent, "%");
		UiFields.Slider(gui, "Level Card Opacity", config.LevelCardOpacity, 5, 0, 100, "%");
		config.LevelCardLayout.Value = UiFields.Choice(gui, "Level Card Layout", config.LevelCardLayout.Value,
			_cardLayouts, layout => layout.ToString(), config.LevelCardLayout.Description.Description);
		config.LevelCardMedals.Value = UiFields.Choice(gui, "Level Card Medals", config.LevelCardMedals.Value,
			_medalModes, MedalModeName, config.LevelCardMedals.Description.Description);
		UiFields.Toggle(gui, "Short Medal Names in Ranking", config.ShortRankingMedalNames);
		UiFields.Toggle(gui, "Show Game Level Name", config.ShowGameLevelName);
		DrawReset(gui, "Reset Level Card",
		[
			config.ShowLevelCard, config.ShowLevelCardMedals, config.MirrorLevelCard, config.LevelCardScale, config.LevelCardFont,
			config.LevelCardOpacity, config.LevelCardLayout, config.LevelCardMedals, config.ShortRankingMedalNames,
			config.ShowGameLevelName
		]);
	}

	private static void Heading(ImGui gui, string title)
	{
		gui.AddSpacing();
		UiWidgets.Heading(gui, UiMetrics.Row(gui, _headingRows), title);
	}

	/// <summary>A button that puts every one of <paramref name="entries" /> back to its default.</summary>
	private static void DrawReset(ImGui gui, string label, ConfigEntryBase[] entries)
	{
		if (!UiWidgets.IconButton(gui, UiMetrics.ButtonRow(gui), UiIcon.Restart, label, Color.Style.Action.Restart))
		{
			return;
		}

		foreach (ConfigEntryBase entry in entries)
		{
			entry.BoxedValue = entry.DefaultValue;
		}
	}

	private static string MedalModeName(MedalListMode mode)
	{
		return mode switch
		{
			MedalListMode.FromMinimum => "Minimum",
			MedalListMode.Adjacent => "Adjacent",
			_ => mode.ToString()
		};
	}
}
