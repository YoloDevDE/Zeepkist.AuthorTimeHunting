using System;
using System.Linq;
using AuthorTimeHunting.LevelCard;
using AuthorTimeHunting.Ranking;
using AuthorTimeHunting.RunBar;
using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.Util;
using BepInEx.Configuration;
using Imui.Controls;
using Imui.Core;
using UnityEngine;

namespace AuthorTimeHunting.QuickEdit;

/// <summary>
///     One HUD window's settings for Quick Edit: its switch, its place, its offsets, how big and solid it is, its
///     theme, and then what it shows; the Stopwatch's and the Game Level Name's; and those of the whole HUD, which
///     belong to no window.
/// </summary>
public static class HudWindowEditor
{
	private const int _minPercent = PluginConfig.MinSizePercent;

	private const int _maxPercent = PluginConfig.MaxSizePercent;

	private const string _lightThemeWarning = "ATH is mostly tested on dark themes, so this one may look off in "
	                                          + "places. Other themes will be tuned later.";

	/// <summary>The most options a row shows side by side; one with more opens as a dropdown.</summary>
	private const int _maxSideBySide = 4;

	/// <summary>How tall a group's heading is, in rows.</summary>
	private const float _groupRows = 0.8f;

	private static readonly LevelCardLayout[] _cardLayouts =
		[LevelCardLayout.Auto, LevelCardLayout.Full, LevelCardLayout.Compact];

	private static readonly LevelCardLayout[] _medalsLayouts = [LevelCardLayout.Full, LevelCardLayout.Compact];

	private static readonly CardOrientation[] _orientations =
		[CardOrientation.Auto, CardOrientation.Horizontal, CardOrientation.Vertical];

	private static readonly MedalListMode[] _medalModes =
	[
		MedalListMode.FromMinimum, MedalListMode.Relevant, MedalListMode.Next, MedalListMode.Adjacent,
		MedalListMode.All, MedalListMode.None
	];

	private static readonly LiveRankingMode[] _rankingModes =
	[
		LiveRankingMode.DoNothing, LiveRankingMode.TurnOff, LiveRankingMode.FromMinimum, LiveRankingMode.Relevant,
		LiveRankingMode.Next, LiveRankingMode.Adjacent, LiveRankingMode.All
	];

	private static readonly MedalLabelMode[] _medalLabels =
	[
		MedalLabelMode.IconAndName, MedalLabelMode.IconAndAbbreviation, MedalLabelMode.Icon,
		MedalLabelMode.Abbreviation, MedalLabelMode.Name
	];

	private static readonly MedalColorMode[] _medalColors = [MedalColorMode.Color, MedalColorMode.Shades];

	private static readonly MedalTimeMode[] _medalTimes =
		[MedalTimeMode.TimeAndDelta, MedalTimeMode.Time, MedalTimeMode.Delta, MedalTimeMode.None];

	private static readonly ZeepStyle[] _themes =
	[
		ZeepStyle.Light, ZeepStyle.LightTough, ZeepStyle.Dark, ZeepStyle.DarkTouch, ZeepStyle.Dear, ZeepStyle.Orange,
		ZeepStyle.Terminal, ZeepStyle.Wire
	];

	private static readonly MirrorMode[] _mirrorModes = [MirrorMode.Auto, MirrorMode.On, MirrorMode.Off];

	private static readonly SplitRowMode[] _splitRows =
		[SplitRowMode.All, SplitRowMode.Adjacent, SplitRowMode.Driven, SplitRowMode.Last, SplitRowMode.None];

	private static readonly SplitColumnMode[] _splitColumns =
	[
		SplitColumnMode.Full, SplitColumnMode.Time, SplitColumnMode.Delta, SplitColumnMode.Speed,
		SplitColumnMode.Compact
	];

	public static void Draw(ImGui gui, HudTarget target)
	{
		switch (target)
		{
			case HudTarget.Stopwatch:
				DrawStopwatch(gui);
				return;
			case HudTarget.GameLevelName:
				Check(gui, "Show", Shown(target));
				return;
			case HudTarget.LiveRanking:
				DrawLiveRanking(gui);
				return;
		}

		PluginConfig config = Plugin.Instance.MyConfig;
		HudWindow window = Window(target);

		Check(gui, "Show", Shown(target));
		Group(gui, "Place");
		UiFields.Resettable(gui, PlaceEntries(window), () => DrawPlace(gui, target, window));
		UiFields.Resettable(gui, [window.OffsetX],
			() => UiFields.Drag(gui, "Offset X", window.OffsetX, 5, -PluginConfig.MaxOffset, PluginConfig.MaxOffset));
		UiFields.Resettable(gui, [window.OffsetY],
			() => UiFields.Drag(gui, "Offset Y", window.OffsetY, 5, -PluginConfig.MaxOffset, PluginConfig.MaxOffset));
		Group(gui, "Size");
		UiFields.Resettable(gui, [window.Scale],
			() => UiFields.Slider(gui, "Scale", window.Scale, 5, _minPercent, _maxPercent, "%"));
		UiFields.Resettable(gui, [window.Font],
			() => UiFields.Slider(gui, "Font", window.Font, 5, _minPercent, _maxPercent, "%"));
		UiFields.Resettable(gui, [window.Opacity],
			() => UiFields.Slider(gui, "Opacity", window.Opacity, 5, 0, 100, "%"));

		Group(gui, "Theme");
		Check(gui, "Override Theme", window.ThemeOverride);
		DrawTheme(gui, window);

		switch (target)
		{
			case HudTarget.LevelCard:
				DrawLevelCard(gui, config);
				break;
			case HudTarget.Medals:
				DrawMedals(gui, config);
				break;
			case HudTarget.Splits:
				DrawSplits(gui, config);
				break;
		}
	}

	/// <summary>
	///     The settings of the whole HUD: its theme over ZeepSDK's, which every window takes unless it overrides it
	///     too.
	/// </summary>
	public static void DrawAllHud(ImGui gui)
	{
		PluginConfig config = Plugin.Instance.MyConfig;

		Group(gui, "Theme");
		Check(gui, "Override ZeepSDK Theme", config.HudThemeOverride);
		DrawHudTheme(gui, config);
	}

	/// <summary>Every setting <see cref="Draw" /> and <see cref="DrawAllHud" /> show, for Reset All HUD.</summary>
	public static ConfigEntryBase[] AllEntries()
	{
		PluginConfig config = Plugin.Instance.MyConfig;
		ConfigEntryBase[] windows = Enum.GetValues(typeof(HudTarget)).Cast<HudTarget>().SelectMany(Entries).ToArray();

		return [config.HudThemeOverride, config.HudTheme, .. windows];
	}

	/// <summary>The Stopwatch in the middle, which is the game's race timer: its switch, offsets and size.</summary>
	private static void DrawStopwatch(ImGui gui)
	{
		PluginConfig config = Plugin.Instance.MyConfig;

		Check(gui, "Show", config.ShowStopwatch);
		Group(gui, "Place");
		UiFields.Resettable(gui, [config.StopwatchOffsetX],
			() => UiFields.Drag(gui, "Offset X", config.StopwatchOffsetX, 5, -PluginConfig.MaxOffset, PluginConfig.MaxOffset));
		UiFields.Resettable(gui, [config.StopwatchOffsetY],
			() => UiFields.Drag(gui, "Offset Y", config.StopwatchOffsetY, 5, -PluginConfig.MaxOffset, PluginConfig.MaxOffset));
		Group(gui, "Size");
		UiFields.Resettable(gui, [config.StopwatchScale],
			() => UiFields.Slider(gui, "Scale", config.StopwatchScale, 5, _minPercent, _maxPercent, "%"));
		UiFields.Resettable(gui, [config.StopwatchFont],
			() => UiFields.Slider(gui, "Font", config.StopwatchFont, 5, _minPercent, _maxPercent, "%"));
	}

	/// <summary>The HUD's own theme, while it overrides ZeepSDK's.</summary>
	private static void DrawHudTheme(ImGui gui, PluginConfig config)
	{
		if (!config.HudThemeOverride.Value)
		{
			return;
		}

		Choice(gui, "Theme", config.HudTheme, _themes, HudTheme.Name);
		DrawThemeWarning(gui, config.HudTheme.Value);
	}

	/// <summary>Every setting <see cref="Draw" /> shows for the window, for a button that puts them back.</summary>
	public static ConfigEntryBase[] Entries(HudTarget target)
	{
		PluginConfig config = Plugin.Instance.MyConfig;
		if (target == HudTarget.GameLevelName)
		{
			return [config.ShowGameLevelName];
		}

		if (target == HudTarget.LiveRanking)
		{
			return [config.LiveRanking, config.ShortRankingMedalNames];
		}

		if (target == HudTarget.Stopwatch)
		{
			return
			[
				config.ShowStopwatch, config.StopwatchOffsetX, config.StopwatchOffsetY, config.StopwatchScale,
				config.StopwatchFont
			];
		}

		ConfigEntryBase[] own = target switch
		{
			HudTarget.RunBar => [],
			HudTarget.LevelCard =>
			[
				config.LevelCardLayout, config.LevelCardOrientation, config.ShowLevelCardName,
				config.ShowLevelCardAuthor, config.ShowLevelCardAge, config.ShowLevelCardThumbnail,
				config.LevelCardMirrorHorizontal, config.LevelCardMirrorVertical
			],
			HudTarget.Medals =>
			[
				config.MedalsLayout, config.LevelCardMedals, config.MedalLabels, config.MedalColors, config.MedalTimes,
				config.MedalsMirrorHorizontal, config.MedalsMirrorVertical
			],
			_ =>
			[
				config.SplitRows, config.SplitColumns, config.SplitsMaxCheckpoints, config.SplitsMirrorHorizontal,
				config.SplitsMirrorVertical
			]
		};

		return [Shown(target), .. Window(target).Entries, .. own];
	}

	/// <summary>The window's name, for headings: "Run Bar", "Medals", "Stopwatch".</summary>
	public static string Name(HudTarget target)
	{
		return target switch
		{
			HudTarget.Stopwatch => "Stopwatch",
			HudTarget.GameLevelName => "Game Level Name",
			HudTarget.LiveRanking => "Live Ranking",
			_ => Window(target).Name
		};
	}

	/// <summary>Whether a drag can move the element: the HUD windows and the Stopwatch, not the game's level name or live ranking.</summary>
	public static bool Movable(HudTarget target)
	{
		return target is not (HudTarget.GameLevelName or HudTarget.LiveRanking);
	}

	/// <summary>The offsets a drag moves: the Stopwatch's, or the HUD window's.</summary>
	public static (ConfigEntry<int> X, ConfigEntry<int> Y) Offsets(HudTarget target)
	{
		PluginConfig config = Plugin.Instance.MyConfig;

		if (target == HudTarget.Stopwatch)
		{
			return (config.StopwatchOffsetX, config.StopwatchOffsetY);
		}

		HudWindow window = Window(target);

		return (window.OffsetX, window.OffsetY);
	}

	public static HudWindow Window(HudTarget target)
	{
		PluginConfig config = Plugin.Instance.MyConfig;

		return target switch
		{
			HudTarget.RunBar => config.RunBarWindow,
			HudTarget.LevelCard => config.LevelCardWindow,
			HudTarget.Medals => config.MedalsWindow,
			_ => config.SplitsWindow
		};
	}

	/// <summary>Whether the window shows at all: its switch, or for the live ranking anything but Turn Off.</summary>
	public static bool IsOn(HudTarget target)
	{
		if (target == HudTarget.LiveRanking)
		{
			return Plugin.Instance.MyConfig.LiveRanking.Value != LiveRankingMode.TurnOff;
		}

		return Shown(target).Value;
	}

	/// <summary>The switch that shows the window at all.</summary>
	private static ConfigEntry<bool> Shown(HudTarget target)
	{
		PluginConfig config = Plugin.Instance.MyConfig;

		return target switch
		{
			HudTarget.RunBar => config.ShowRunBar,
			HudTarget.LevelCard => config.ShowLevelCard,
			HudTarget.Medals => config.ShowLevelCardMedals,
			HudTarget.Stopwatch => config.ShowStopwatch,
			HudTarget.GameLevelName => config.ShowGameLevelName,
			_ => config.Splits
		};
	}

	/// <summary>The little screen of places; the Run Bar shows itself made up while the pointer is on it and no hunt runs.</summary>
	private static void DrawPlace(ImGui gui, HudTarget target, HudWindow window)
	{
		if (target == HudTarget.RunBar)
		{
			HudPicker.Draw(gui, window, () => Plugin.Instance.Services.RunOverlay.Preview());
			return;
		}

		HudPicker.Draw(gui, window, () => { });
	}

	/// <summary>The window's own theme, while it overrides.</summary>
	private static void DrawTheme(ImGui gui, HudWindow window)
	{
		if (!window.ThemeOverride.Value)
		{
			return;
		}

		Choice(gui, "Theme", window.Theme, _themes, HudTheme.Name);
		DrawThemeWarning(gui, window.Theme.Value);
	}

	/// <summary>A warning under a theme picked that is not a dark one, which ATH has mostly been tested on.</summary>
	private static void DrawThemeWarning(ImGui gui, ZeepStyle style)
	{
		if (style is ZeepStyle.Dark or ZeepStyle.DarkTouch or ZeepStyle.Orange)
		{
			return;
		}

		UiText.Paragraph(gui, _lightThemeWarning, Color.Style.Status.Warning);
	}

	/// <summary>What the little screen of places sets: the layout, the place, and the priority where there is one.</summary>
	private static ConfigEntryBase[] PlaceEntries(HudWindow window)
	{
		if (window.Priority == null)
		{
			return [window.Layout, window.Vertical, window.Horizontal];
		}

		return [window.Layout, window.Vertical, window.Horizontal, window.Priority];
	}

	private static void DrawLevelCard(ImGui gui, PluginConfig config)
	{
		Group(gui, "Content");
		Choice(gui, "Layout", config.LevelCardLayout, _cardLayouts, layout => layout.ToString());
		Choice(gui, "Orientation", config.LevelCardOrientation, _orientations, orientation => orientation.ToString());
		Check(gui, "Name", config.ShowLevelCardName);
		Check(gui, "Author", config.ShowLevelCardAuthor);
		Check(gui, "Age", config.ShowLevelCardAge);
		Check(gui, "Thumbnail", config.ShowLevelCardThumbnail);
		DrawMirror(gui, config.LevelCardMirrorHorizontal, config.LevelCardMirrorVertical);
	}

	/// <summary>What ATH does to the game's live ranking, and how its medals are named.</summary>
	private static void DrawLiveRanking(ImGui gui)
	{
		PluginConfig config = Plugin.Instance.MyConfig;

		Group(gui, "Content");
		Choice(gui, "Medals", config.LiveRanking, _rankingModes, RankingModeName);
		Check(gui, "Short Medal Names", config.ShortRankingMedalNames);
	}

	private static void DrawMedals(ImGui gui, PluginConfig config)
	{
		Group(gui, "Content");
		Choice(gui, "Layout", config.MedalsLayout, _medalsLayouts, layout => layout.ToString());
		Choice(gui, "List", config.LevelCardMedals, _medalModes, MedalModeName);
		Choice(gui, "Labels", config.MedalLabels, _medalLabels, LabelModeName);
		Choice(gui, "Colors", config.MedalColors, _medalColors, mode => mode.ToString());
		Choice(gui, "Times", config.MedalTimes, _medalTimes, TimeModeName);
		DrawMirror(gui, config.MedalsMirrorHorizontal, config.MedalsMirrorVertical);
	}

	private static void DrawSplits(ImGui gui, PluginConfig config)
	{
		Group(gui, "Content");
		Choice(gui, "Rows", config.SplitRows, _splitRows, mode => mode.ToString());
		Choice(gui, "Numbers", config.SplitColumns, _splitColumns, mode => mode.ToString());
		UiFields.Resettable(gui, [config.SplitsMaxCheckpoints],
			() => UiFields.Slider(gui, "Max Checkpoints", config.SplitsMaxCheckpoints, 1,
				PluginConfig.MinSplitsCheckpoints, PluginConfig.MaxSplitsCheckpoints, ""));
		DrawMirror(gui, config.SplitsMirrorHorizontal, config.SplitsMirrorVertical);
	}

	private static void DrawMirror(ImGui gui, ConfigEntry<MirrorMode> horizontal, ConfigEntry<MirrorMode> vertical)
	{
		Group(gui, "Mirror");
		Choice(gui, "Horizontal", horizontal, _mirrorModes, mode => mode.ToString());
		Choice(gui, "Vertical", vertical, _mirrorModes, mode => mode.ToString());
	}

	/// <summary>A checkbox for <paramref name="entry" />, with its reset button.</summary>
	private static void Check(ImGui gui, string label, ConfigEntry<bool> entry)
	{
		UiFields.Resettable(gui, [entry], () => UiFields.Toggle(gui, label, entry));
	}

	/// <summary>The choices for <paramref name="entry" /> side by side, or a dropdown for many, with its reset button.</summary>
	private static void Choice<T>(ImGui gui, string label, ConfigEntry<T> entry, T[] options, Func<T, string> name)
	{
		UiFields.Resettable(gui, [entry], () => entry.Value = Chosen(gui, label, entry, options, name));
	}

	private static T Chosen<T>(ImGui gui, string label, ConfigEntry<T> entry, T[] options, Func<T, string> name)
	{
		string description = entry.Description.Description;

		if (options.Length > _maxSideBySide)
		{
			return UiFields.Dropdown(gui, label, entry.Value, options, name, description);
		}

		return UiFields.Choice(gui, label, entry.Value, options, name, description);
	}

	/// <summary>A small heading over the rows of one group: Place, Size, Content, Mirror.</summary>
	private static void Group(ImGui gui, string title)
	{
		gui.AddSpacing();
		UiWidgets.Heading(gui, UiMetrics.Row(gui, _groupRows), title);
	}

	private static string MedalModeName(MedalListMode mode)
	{
		return mode switch
		{
			MedalListMode.FromMinimum => "Minimum",
			_ => mode.ToString()
		};
	}

	private static string RankingModeName(LiveRankingMode mode)
	{
		return mode switch
		{
			LiveRankingMode.DoNothing => "Do Nothing",
			LiveRankingMode.TurnOff => "Turn Off",
			LiveRankingMode.FromMinimum => "Minimum",
			_ => mode.ToString()
		};
	}

	private static string LabelModeName(MedalLabelMode mode)
	{
		return mode switch
		{
			MedalLabelMode.IconAndName => "Icon + Name",
			MedalLabelMode.IconAndAbbreviation => "Icon + Abbreviation",
			_ => mode.ToString()
		};
	}

	private static string TimeModeName(MedalTimeMode mode)
	{
		return mode switch
		{
			MedalTimeMode.TimeAndDelta => "Time + Delta",
			_ => mode.ToString()
		};
	}
}
