using System;
using System.Linq;
using AuthorTimeHunting.Duel;
using AuthorTimeHunting.GameUi;
using AuthorTimeHunting.LevelCard;
using AuthorTimeHunting.Ranking;
using AuthorTimeHunting.RunBar;
using AuthorTimeHunting.Sound;
using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.Util;
using BepInEx.Configuration;
using Imui.Controls;
using Imui.Core;
using UnityEngine;

namespace AuthorTimeHunting.QuickEdit;

/// <summary>
///     The settings the HUD Editor shows: the general ones, which are those of all of ATH, and one HUD window's own - its
///     switch, its place, how big and solid it is, and what it shows, and behind More its offsets, its font and how far it is
///     stretched. The Stopwatch and the Game Level Name have some too.
/// </summary>
public static class HudWindowEditor
{
	private const int _minPercent = PluginConfig.MinSizePercent;

	private const int _maxPercent = PluginConfig.MaxSizePercent;

	private const string _lightThemeWarning = "ATH is mostly tested on dark themes.";

	private const string _teamPanelHint = "Shows in multiplayer hunts. It starts at the middle left, so move the HUD " +
	                                      "Editor aside to see it.";

	private const string _duelProgressHint =
		"Shows in duels. It starts at the middle left, so move the HUD Editor aside " + "to see it.";

	/// <summary>How tall a group's heading is, in rows.</summary>
	private const float _groupRows = 1f;

	private static readonly DrivingMode[] _drivingModes = [DrivingMode.DoNothing, DrivingMode.Compact, DrivingMode.Hide];

	private static readonly CardOrientation[] _orientations =
	[
		CardOrientation.Auto, CardOrientation.Horizontal, CardOrientation.Vertical, CardOrientation.UnderHuntBar,
	];

	private static readonly FinishFormat[] _finishFormats =
	[
		FinishFormat.TimesAndGaps, FinishFormat.ShortGaps, FinishFormat.SpacedGaps,
	];

	private static readonly DuelLayout[] _duelLayouts = [DuelLayout.Vertical, DuelLayout.Horizontal];

	private static readonly MedalListMode[] _medalModes =
	[
		MedalListMode.FromMinimum, MedalListMode.Relevant, MedalListMode.Next, MedalListMode.Adjacent, MedalListMode.All,
		MedalListMode.None,
	];

	private static readonly LiveRankingMode[] _rankingModes =
	[
		LiveRankingMode.DoNothing, LiveRankingMode.TurnOff, LiveRankingMode.FromMinimum, LiveRankingMode.Relevant,
		LiveRankingMode.Next, LiveRankingMode.Adjacent, LiveRankingMode.All,
	];

	private static readonly MedalLabelMode[] _medalLabels =
	[
		MedalLabelMode.IconAndName, MedalLabelMode.IconAndAbbreviation, MedalLabelMode.Icon, MedalLabelMode.Abbreviation,
		MedalLabelMode.Name,
	];

	private static readonly MedalColorMode[] _medalColors = [MedalColorMode.Color, MedalColorMode.Shades];

	private static readonly MedalTimeMode[] _medalTimes =
	[
		MedalTimeMode.TimeAndDelta, MedalTimeMode.Time, MedalTimeMode.Delta, MedalTimeMode.None,
	];

	private static readonly ZeepStyle[] _themes =
	[
		ZeepStyle.Light, ZeepStyle.LightTough, ZeepStyle.Dark, ZeepStyle.DarkTouch, ZeepStyle.Dear, ZeepStyle.Orange,
		ZeepStyle.Terminal, ZeepStyle.Wire,
	];

	private static readonly ZeepStyle?[] _themeOverrides = [null, .. _themes.Select(theme => (ZeepStyle?)theme)];

	private static readonly MirrorMode[] _mirrorModes = [MirrorMode.Auto, MirrorMode.On, MirrorMode.Off];

	private static readonly SplitRowMode[] _splitRows =
	[
		SplitRowMode.All, SplitRowMode.Adjacent, SplitRowMode.Driven, SplitRowMode.Last, SplitRowMode.None,
	];

	private static readonly SplitColumnMode[] _splitColumns =
	[
		SplitColumnMode.Full, SplitColumnMode.Time, SplitColumnMode.Delta, SplitColumnMode.Speed, SplitColumnMode.Compact,
	];

	/// <summary>Every setting of every element and <see cref="DrawGeneral" />'s, for Reset All HUD.</summary>
	public static ConfigEntryBase[] AllEntries()
	{
		PluginConfig config = Plugin.Instance.MyConfig;
		ConfigEntryBase[] windows = Enum.GetValues(typeof(HudTarget)).Cast<HudTarget>().SelectMany(Entries).ToArray();

		return [config.ThemeOverride, config.Theme, .. windows];
	}

	/// <summary>The window's own settings.</summary>
	public static void Draw(ImGui gui, HudTarget target)
	{
		switch (target)
		{
			case HudTarget.Stopwatch:
				DrawStopwatch(gui);
				return;
			case HudTarget.StartBanner:
				DrawStartBanner(gui);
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
		DrawPlace(gui, target, window);
		DrawScale(gui, target);
		UiFields.Resettable(gui, [window.Opacity], () => UiFields.Slider(gui, "Opacity", window.Opacity, 5, 0, 100, "%"));
		DrawWhileDriving(gui, window.WhileDriving);

		switch (target)
		{
			case HudTarget.RunBar:
				Group(gui, "Content");
				Check(gui, "Rule Code", config.ShowRunBarCode);
				DrawBarMirror(gui, config);
				break;
			case HudTarget.LevelCard:
				DrawLevelCard(gui, config);
				break;
			case HudTarget.Medals:
				DrawMedals(gui, config);
				break;
			case HudTarget.Splits:
				DrawSplits(gui, config);
				break;
			case HudTarget.TeamPanel:
				UiText.Paragraph(gui, _teamPanelHint, Color.Style.Text.Muted);
				break;
			case HudTarget.DuelProgress:
				Group(gui, "Content");
				Choice(gui, "Layout", config.DuelProgressLayout, _duelLayouts, layout => layout.ToString());
				UiText.Paragraph(gui, _duelProgressHint, Color.Style.Text.Muted);
				break;
			case HudTarget.FinishPanel:
				Group(gui, "Content");
				Choice(gui, "Times", config.FinishFormat, _finishFormats, NameOf);
				Check(gui, "Your Best Time", config.ShowFinishBest);
				break;
		}
	}

	/// <summary>The settings that belong to no window but to all of ATH: its theme.</summary>
	public static void DrawGeneral(ImGui gui)
	{
		Group(gui, "General Settings");
		DrawThemeOverride(gui);
	}

	/// <summary>The settings behind More of an element that can be moved: its offsets, its font and how far it is stretched.</summary>
	public static void DrawMore(ImGui gui, HudTarget target)
	{
		PluginConfig config = Plugin.Instance.MyConfig;

		DrawOffsets(gui, target);

		if (target == HudTarget.Stopwatch)
		{
			DrawFont(gui, config.StopwatchFont);
			DrawStretch(gui, config.StopwatchWidth, config.StopwatchHeight);
			return;
		}

		DrawFont(gui, Window(target).Font);
		DrawStretch(gui, Window(target).Width, Window(target).Height);
	}

	/// <summary>ATH's theme over ZeepSDK's, in one dropdown whose first option, Off, keeps ZeepSDK's.</summary>
	public static void DrawThemeOverride(ImGui gui)
	{
		PluginConfig config = Plugin.Instance.MyConfig;

		UiFields.Resettable(gui, [config.ThemeOverride, config.Theme], () => PickThemeOverride(gui, config));

		if (!config.ThemeOverride.Value)
		{
			return;
		}

		DrawThemeWarning(gui, config.Theme.Value);
	}

	/// <summary>Every setting <see cref="Draw" /> and <see cref="DrawMore" /> show for the window, for a button that puts them back.</summary>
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
				config.StopwatchFont, config.StopwatchWidth, config.StopwatchHeight,
			];
		}

		if (target == HudTarget.StartBanner)
		{
			SoundSetting beep = config.Sound(AthSound.StartLights);

			return [config.StartAttempt, config.StartLevel, config.StartLights, beep.Enabled, beep.Volume];
		}

		ConfigEntryBase[] own = target switch
		{
			HudTarget.RunBar => [config.ShowRunBarCode, config.RunBarMirrorHorizontal, config.RunBarMirrorVertical],
			HudTarget.FinishPanel => [config.FinishFormat, config.ShowFinishBest],
			HudTarget.LevelCard =>
			[
				config.LevelCardOrientation, config.ShowLevelCardName, config.ShowLevelCardAuthor, config.ShowLevelCardAge,
				config.ShowLevelCardThumbnail, config.ShowLevelCardAttempts, config.LevelCardMirrorHorizontal,
				config.LevelCardMirrorVertical,
			],
			HudTarget.Medals =>
			[
				config.LevelCardMedals, config.MedalLabels, config.MedalColors, config.MedalTimes,
				config.MedalsMirrorHorizontal, config.MedalsMirrorVertical,
			],
			HudTarget.TeamPanel => [],
			HudTarget.DuelProgress => [config.DuelProgressLayout],
			_ =>
			[
				config.SplitRows, config.SplitColumns, config.SplitsMaxCheckpoints, config.SplitsMirrorHorizontal,
				config.SplitsMirrorVertical,
			],
		};

		return [Shown(target), .. Window(target).Entries, .. own];
	}

	/// <summary>Whether the element has places to be dropped on. The Stopwatch and the Finish Panel only have their offsets.</summary>
	public static bool HasPlaces(HudTarget target)
	{
		return Movable(target) && target is not (HudTarget.Stopwatch or HudTarget.FinishPanel);
	}

	/// <summary>Whether the element is a text of the game and not one of ATH's own.</summary>
	public static bool IsGames(HudTarget target)
	{
		return target is HudTarget.Stopwatch or HudTarget.StartBanner or HudTarget.GameLevelName or HudTarget.LiveRanking;
	}

	/// <summary>Whether the window shows at all: its switch, either one of two, or for the live ranking anything but Turn Off.</summary>
	public static bool IsOn(HudTarget target)
	{
		if (target == HudTarget.LiveRanking)
		{
			return Plugin.Instance.MyConfig.LiveRanking.Value != LiveRankingMode.TurnOff;
		}

		if (target == HudTarget.StartBanner)
		{
			return Plugin.Instance.MyConfig.StartAttempt.Value || Plugin.Instance.MyConfig.StartLights.Value;
		}

		return Shown(target).Value;
	}

	/// <summary>
	///     Whether a drag can move the element: the HUD windows and the Stopwatch, not the start lights or the
	///     game's level name and live ranking.
	/// </summary>
	public static bool Movable(HudTarget target)
	{
		return target is not (HudTarget.StartBanner or HudTarget.GameLevelName or HudTarget.LiveRanking);
	}

	/// <summary>The window's name, for headings: "Hunt Bar", "Medals", "Stopwatch".</summary>
	public static string Name(HudTarget target)
	{
		return target switch
		{
			HudTarget.Stopwatch => "Stopwatch",
			HudTarget.StartBanner => "Attempt & Lights",
			HudTarget.GameLevelName => "Game Level Name",
			HudTarget.LiveRanking => "Live Ranking",
			_ => Window(target).Name,
		};
	}

	/// <summary>The offsets a drag moves: the Stopwatch's or the HUD window's.</summary>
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

	/// <summary>Puts the settings back to their defaults.</summary>
	public static void Reset(ConfigEntryBase[] entries)
	{
		foreach (ConfigEntryBase entry in entries)
		{
			entry.BoxedValue = entry.DefaultValue;
		}
	}

	/// <summary>How big the element is, or null for one whose size cannot be set.</summary>
	public static ConfigEntry<int> Scale(HudTarget target)
	{
		PluginConfig config = Plugin.Instance.MyConfig;

		return target switch
		{
			HudTarget.StartBanner or HudTarget.GameLevelName or HudTarget.LiveRanking => null,
			HudTarget.Stopwatch => config.StopwatchScale,
			_ => Window(target).Scale,
		};
	}

	/// <summary>The switch that shows the window at all.</summary>
	public static ConfigEntry<bool> Shown(HudTarget target)
	{
		PluginConfig config = Plugin.Instance.MyConfig;

		return target switch
		{
			HudTarget.RunBar => config.ShowRunBar,
			HudTarget.LevelCard => config.ShowLevelCard,
			HudTarget.Medals => config.ShowLevelCardMedals,
			HudTarget.TeamPanel => config.ShowTeamPanel,
			HudTarget.DuelProgress => config.ShowDuelProgress,
			HudTarget.FinishPanel => config.ShowFinishPanel,
			HudTarget.Stopwatch => config.ShowStopwatch,
			HudTarget.GameLevelName => config.ShowGameLevelName,
			_ => config.Splits,
		};
	}

	public static HudWindow Window(HudTarget target)
	{
		PluginConfig config = Plugin.Instance.MyConfig;

		return target switch
		{
			HudTarget.RunBar => config.RunBarWindow,
			HudTarget.LevelCard => config.LevelCardWindow,
			HudTarget.Medals => config.MedalsWindow,
			HudTarget.TeamPanel => config.TeamPanelWindow,
			HudTarget.DuelProgress => config.DuelProgressWindow,
			HudTarget.FinishPanel => config.FinishPanelWindow,
			_ => config.SplitsWindow,
		};
	}

	/// <summary>A checkbox for <paramref name="entry" />, with its reset button.</summary>
	private static void Check(ImGui gui, string label, ConfigEntry<bool> entry)
	{
		UiFields.Resettable(gui, [entry], () => UiFields.Toggle(gui, label, entry));
	}

	/// <summary>The choices for <paramref name="entry" /> with its reset button.</summary>
	private static void Choice<T>(ImGui gui, string label, ConfigEntry<T> entry, T[] options, Func<T, string> name)
	{
		UiFields.Resettable(
			gui,
			[entry],
			() => entry.Value = UiFields.Choice(gui, label, entry.Value, options, name, entry.Description.Description)
		);
	}

	private static string ColorModeName(MedalColorMode mode)
	{
		return mode == MedalColorMode.Color ? "Medal Colors" : "White and Gray";
	}

	/// <summary>Only what its layout can flip: the Corner has nothing to, as its clock belongs in the corner.</summary>
	private static void DrawBarMirror(ImGui gui, PluginConfig config)
	{
		switch (config.RunBarLayout.Value)
		{
			case HudLayout.Horizontal:
				Group(gui, "Flip");
				Choice(gui, "Left and Right", config.RunBarMirrorHorizontal, _mirrorModes, mode => mode.ToString());
				break;
			case HudLayout.Vertical:
				Group(gui, "Flip");
				Choice(gui, "Top and Bottom", config.RunBarMirrorVertical, _mirrorModes, mode => mode.ToString());
				break;
		}
	}

	private static void DrawFont(ImGui gui, ConfigEntry<int> font)
	{
		if (font == null)
		{
			return;
		}

		UiFields.Resettable(gui, [font], () => UiFields.Slider(gui, "Font", font, 5, _minPercent, _maxPercent, "%"));
	}

	private static void DrawLevelCard(ImGui gui, PluginConfig config)
	{
		Group(gui, "Content");
		Choice(gui, "Orientation", config.LevelCardOrientation, _orientations, NameOf);
		Check(gui, "Name", config.ShowLevelCardName);
		Check(gui, "Author", config.ShowLevelCardAuthor);
		Check(gui, "Age", config.ShowLevelCardAge);
		Check(gui, "Thumbnail", config.ShowLevelCardThumbnail);
		Check(gui, "Last Attempts", config.ShowLevelCardAttempts);
		DrawMirror(gui, config.LevelCardMirrorHorizontal, config.LevelCardMirrorVertical);
	}

	/// <summary>What ATH does to the game's live ranking, and how its medals are named.</summary>
	private static void DrawLiveRanking(ImGui gui)
	{
		PluginConfig config = Plugin.Instance.MyConfig;

		Group(gui, "Content");
		Choice(gui, "Ranking Shows", config.LiveRanking, _rankingModes, RankingModeName);
		Check(gui, "Short Names (AT, WR)", config.ShortRankingMedalNames);
	}

	private static void DrawMedals(ImGui gui, PluginConfig config)
	{
		Group(gui, "Content");
		Choice(gui, "Medals", config.LevelCardMedals, _medalModes, MedalModeName);
		Choice(gui, "Medal Name", config.MedalLabels, _medalLabels, LabelModeName);
		Choice(gui, "Numbers", config.MedalTimes, _medalTimes, TimeModeName);
		Choice(gui, "Colors", config.MedalColors, _medalColors, ColorModeName);
		DrawMirror(gui, config.MedalsMirrorHorizontal, config.MedalsMirrorVertical);
	}

	private static void DrawMirror(ImGui gui, ConfigEntry<MirrorMode> horizontal, ConfigEntry<MirrorMode> vertical)
	{
		Group(gui, "Flip");
		Choice(gui, "Left and Right", horizontal, _mirrorModes, mode => mode.ToString());
		Choice(gui, "Top and Bottom", vertical, _mirrorModes, mode => mode.ToString());
	}

	private static void DrawOffsets(ImGui gui, HudTarget target)
	{
		(ConfigEntry<int> x, ConfigEntry<int> y) = Offsets(target);

		UiFields.Resettable(
			gui,
			[x],
			() => UiFields.Drag(gui, "Offset X", x, 5, -PluginConfig.MaxOffset, PluginConfig.MaxOffset)
		);
		UiFields.Resettable(
			gui,
			[y],
			() => UiFields.Drag(gui, "Offset Y", y, 5, -PluginConfig.MaxOffset, PluginConfig.MaxOffset)
		);
	}

	/// <summary>The little screen of places, for an element that has some.</summary>
	private static void DrawPlace(ImGui gui, HudTarget target, HudWindow window)
	{
		if (!HasPlaces(target))
		{
			return;
		}

		Group(gui, "Place");
		UiFields.Resettable(gui, PlaceEntries(window), () => PickPlace(gui, target, window));
	}

	private static void DrawScale(ImGui gui, HudTarget target)
	{
		ConfigEntry<int> scale = Scale(target);

		Group(gui, "Size");
		UiFields.Resettable(gui, [scale], () => UiFields.Slider(gui, "Scale", scale, 5, _minPercent, _maxPercent, "%"));
	}

	private static void DrawSplits(ImGui gui, PluginConfig config)
	{
		Group(gui, "Content");
		Choice(gui, "Rows", config.SplitRows, _splitRows, mode => mode.ToString());
		Choice(gui, "Numbers", config.SplitColumns, _splitColumns, mode => mode.ToString());
		UiFields.Resettable(
			gui,
			[config.SplitsMaxCheckpoints],
			() => UiFields.Slider(
				gui,
				"Max Checkpoints",
				config.SplitsMaxCheckpoints,
				1,
				PluginConfig.MinSplitsCheckpoints,
				PluginConfig.MaxSplitsCheckpoints,
				""
			)
		);
		DrawMirror(gui, config.SplitsMirrorHorizontal, config.SplitsMirrorVertical);
	}

	/// <summary>The attempt, the start lights and their beep, each with its switch. Without the lights there is no beep.</summary>
	private static void DrawStartBanner(ImGui gui)
	{
		PluginConfig config = Plugin.Instance.MyConfig;

		Check(gui, "Attempt Counter", config.StartAttempt);
		Check(gui, "Level and Time", config.StartLevel);
		Check(gui, "Start Lights", config.StartLights);
		SoundControls.DrawOne(gui, config.Sound(AthSound.StartLights), config.StartLights.Value);
	}

	/// <summary>The Stopwatch in the middle, which is the game's race timer: its switch and its size.</summary>
	private static void DrawStopwatch(ImGui gui)
	{
		PluginConfig config = Plugin.Instance.MyConfig;

		Check(gui, "Show", config.ShowStopwatch);
		DrawScale(gui, HudTarget.Stopwatch);
	}

	/// <summary>The size along one axis only. Nothing for the Hunt Bar, which has neither.</summary>
	private static void DrawStretch(ImGui gui, ConfigEntry<int> width, ConfigEntry<int> height)
	{
		if (width == null || height == null)
		{
			return;
		}

		UiFields.Resettable(
			gui,
			[width],
			() => UiFields.Slider(gui, "Width", width, 5, PluginConfig.MinStretchPercent, _maxPercent, "%")
		);
		UiFields.Resettable(
			gui,
			[height],
			() => UiFields.Slider(gui, "Height", height, 5, PluginConfig.MinStretchPercent, _maxPercent, "%")
		);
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

	/// <summary>Once changed, the HUD shows for a moment what it does.</summary>
	private static void DrawWhileDriving(ImGui gui, ConfigEntry<DrivingMode> mode)
	{
		if (mode == null)
		{
			return;
		}

		DrivingMode before = mode.Value;

		Choice(gui, "While Driving", mode, _drivingModes, NameOf);

		if (mode.Value == before || mode.Value == DrivingMode.DoNothing)
		{
			return;
		}

		Plugin.Instance.Services.HudElements.PreviewDriving();
	}

	/// <summary>A small heading over the rows of one group: Place, Size, Content, Mirror.</summary>
	private static void Group(ImGui gui, string title)
	{
		gui.AddSpacing(UiMetrics.Gap(gui));
		UiWidgets.Heading(gui, UiMetrics.Row(gui, _groupRows), title);
	}

	private static string LabelModeName(MedalLabelMode mode)
	{
		return mode switch
		{
			MedalLabelMode.IconAndName => "Icon and Full Name",
			MedalLabelMode.IconAndAbbreviation => "Icon and Short Name",
			MedalLabelMode.Icon => "Icon",
			MedalLabelMode.Abbreviation => "Short Name",
			_ => "Full Name",
		};
	}

	private static string MedalModeName(MedalListMode mode)
	{
		return mode switch
		{
			MedalListMode.FromMinimum => "Consolation and Up",
			MedalListMode.Relevant => "Consolation to Target",
			MedalListMode.Next => "Next One",
			MedalListMode.Adjacent => "Yours and Next One",
			MedalListMode.All => "All",
			_ => "Only Your Time",
		};
	}

	private static string NameOf(DrivingMode mode)
	{
		return mode == DrivingMode.DoNothing ? "Do Nothing" : mode.ToString();
	}

	private static string NameOf(CardOrientation orientation)
	{
		return orientation == CardOrientation.UnderHuntBar ? "Under Hunt Bar" : orientation.ToString();
	}

	/// <summary>The format by what it looks like.</summary>
	private static string NameOf(FinishFormat format)
	{
		return format switch
		{
			FinishFormat.ShortGaps => "+01.234",
			FinishFormat.SpacedGaps => "+ 1.234",
			_ => "00:42.345 (+1.234)",
		};
	}

	/// <summary>The Hunt Bar shows itself made up while the pointer is on the little screen and no hunt runs.</summary>
	private static void PickPlace(ImGui gui, HudTarget target, HudWindow window)
	{
		if (target == HudTarget.RunBar)
		{
			HudPicker.Draw(gui, window, () => Plugin.Instance.Services.RunOverlay.Preview());
			return;
		}

		HudPicker.Draw(
			gui,
			window,
			() =>
			{
			}
		);
	}

	private static void PickThemeOverride(ImGui gui, PluginConfig config)
	{
		ZeepStyle? current = config.ThemeOverride.Value ? config.Theme.Value : null;
		ZeepStyle? picked = UiFields.Dropdown(
			gui,
			"Theme Override",
			current,
			_themeOverrides,
			theme => theme == null ? "Off" : HudTheme.Name(theme.Value),
			config.ThemeOverride.Description.Description
		);

		config.ThemeOverride.Value = picked != null;

		if (picked == null)
		{
			return;
		}

		config.Theme.Value = picked.Value;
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

	private static string RankingModeName(LiveRankingMode mode)
	{
		return mode switch
		{
			LiveRankingMode.DoNothing => "Players Only",
			LiveRankingMode.TurnOff => "Nothing (Hidden)",
			LiveRankingMode.FromMinimum => "Consolation and Up",
			LiveRankingMode.Relevant => "Consolation to Target",
			LiveRankingMode.Next => "Next Medal",
			LiveRankingMode.Adjacent => "Yours and Next Medal",
			_ => "All Medals",
		};
	}

	private static string TimeModeName(MedalTimeMode mode)
	{
		return mode switch
		{
			MedalTimeMode.TimeAndDelta => "Time and Gap",
			MedalTimeMode.Time => "Time",
			MedalTimeMode.Delta => "Gap",
			_ => "None",
		};
	}
}
