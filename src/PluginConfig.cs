using System.Collections.Generic;
using System.Linq;
using AuthorTimeHunting.LevelCard;
using AuthorTimeHunting.QuickEdit;
using AuthorTimeHunting.Ranking;
using AuthorTimeHunting.RunBar;
using AuthorTimeHunting.Sound;
using BepInEx.Configuration;
using UnityEngine;

namespace AuthorTimeHunting;

/// <summary>
///     The plugin's BepInEx config entries. One whose description starts with [hidden] is kept out of ZeepSDK's mod
///     settings: the mod sets it itself, or it waits for a feature to come back.
/// </summary>
public class PluginConfig
{
	/// <summary>How small and how big a HUD element's Scale and Font can be set, in percent.</summary>
	public const int MinSizePercent = 50;

	public const int MaxSizePercent = 200;

	/// <summary>The shortest countdown Autostart takes, so the Start Window can still be read.</summary>
	public const int MinAutostartSeconds = 5;

	public const int MaxAutostartSeconds = 600;

	/// <summary>How far a HUD window or the Stopwatch may move from its place, in pixels, either way.</summary>
	public const int MaxOffset = 6000;

	/// <summary>The fewest and the most checkpoints the splits show at once.</summary>
	public const int MinSplitsCheckpoints = 1;

	public const int MaxSplitsCheckpoints = 20;

	private readonly Dictionary<AthSound, SoundSetting> _sounds;

	public PluginConfig(ConfigFile config)
	{
		Enabled = config.Bind("General", "Enabled", true,
			"Turned off, ATH leaves the game alone: no button, no menu, no hooks, until it is turned on again.");

		QuickReset = config.Bind("General", "Quick Reset", true,
			"After an author time, respawning plays the next level - unless you pick Grind This Level in the race "
			+ "results. Turned off, a respawn only respawns and ATH Skip in the pause menu moves on.");

		ShowTutorial = config.Bind("General", "Show Tutorial", true,
			"The Start Window opens on the first page of the tutorial. Off, it opens on its overview.");

		Autostart = config.Bind("General", "Autostart", false,
			"The Start Window counts down in its Start button and starts the hunt by itself when it reaches zero. "
			+ "With Show Tutorial on, each page of the tutorial counts down in its Next button first and turns by "
			+ "itself. Pressing a button still goes on at once, and Back stops the countdown.");

		AutostartSeconds = config.Bind("General", "Autostart Countdown", 30,
			new ConfigDescription("How many seconds the Start Window counts down before Autostart starts the hunt, "
			                      + "and each page of the tutorial before it turns.",
				new AcceptableValueRange<int>(MinAutostartSeconds, MaxAutostartSeconds)));

		RecapSkip = config.Bind("General", "Enable Button to Skip to Recap", false,
			"While the recap turns over the trophies, a button and B skip straight to the overview, and Escape closes "
			+ "the recap at any time. Off, every tier is revealed, and the recap cannot be closed for its first "
			+ "seconds.");

		RecapNextTier = config.Bind("General", "Enable Next Tier Button", false,
			"While the recap turns over the trophies, a button brings the next tier on at once. Off, each tier "
			+ "takes its time.");

		HudEditorKey = config.Bind("General", "HUD Editor Key", KeyCode.KeypadPlus,
			"The key that opens the HUD Editor while you are on a level, and closes it again like its X. None: no key.");

		Sounds = config.Bind("Sound", "Sounds", true,
			"ATH plays its sounds. Off, it plays none at all.");

		SoundVolume = config.Bind("Sound", "Volume", 100,
			new ConfigDescription("The master volume of every ATH sound, in percent. ATH's own tones also follow "
			                      + "the game's master and gameplay volume.", new AcceptableValueRange<int>(0, 100)));

		SoundSettings = SoundCatalog(config);
		_sounds = SoundSettings.ToDictionary(setting => setting.Sound);

		CasualPlaylist = config.Bind("General", "Casual Playlist", "",
			"[hidden] The saved playlist a Casual hunt drives, by its file name. Picked on the ATH Menu's Play page.");

		OverhaulWelcomeShown = config.Bind("General", "Overhaul Welcome Shown", false,
			"[hidden] Whether the window that welcomes you to 3.0 was closed once.");

		SavePlaylistOnRunEnd = config.Bind("General", "Save Playlist on Run End", false,
			"[hidden] When a run ends, its levels are saved as a playlist of their own, to drive them again.");

		StartLights = config.Bind("Stopwatch", "Start Lights", true,
			"[hidden] Replaces the running time with three lights during the start countdown.");

		StartLightPitch = config.Bind("Stopwatch", "Start Light Pitch", -12,
			new ConfigDescription("[hidden] Moves the start lights' beep up or down, in semitones.",
				new AcceptableValueRange<int>(-12, 12)));

		StartLightGoStep = config.Bind("Stopwatch", "Start Light Go Step", 7,
			new ConfigDescription("[hidden] How far above the red and amber beep the green beep is, in semitones. "
			                      + "7 is a fifth, 12 an octave.", new AcceptableValueRange<int>(0, 24)));

		Splits = config.Bind("Checkpoint Splits", "Checkpoint Splits", true,
			"The Splits card during a hunt: every checkpoint of the level with the gap to your best run on it, "
			+ "instead of the one-second popup the game shows. The ATH dropdown in the menu bar switches it too.");

		SplitRows = config.Bind("Checkpoint Splits", "Split Rows", SplitRowMode.All,
			"Which checkpoints the splits list. All: every one, Max Checkpoints Shown at a time around the car, and the finish. "
			+ "Adjacent: only the one driven last, the one you drive at and the next. Driven: only the ones this "
			+ "attempt has driven. Last: only the one driven last, big. None: no checkpoints. Quick Edit "
			+ "switches it too.");

		SplitsMaxCheckpoints = config.Bind("Checkpoint Splits", "Max Checkpoints Shown", 5,
			new ConfigDescription("Max number of checkpoints shown at the same time. A level with more shows the "
			                      + "ones around the car. Quick Edit sets it too.",
				new AcceptableValueRange<int>(MinSplitsCheckpoints, MaxSplitsCheckpoints)));

		SplitColumns = config.Bind("Checkpoint Splits", "Split Columns", SplitColumnMode.Full,
			"Which numbers the splits show. Full: the time over the one to beat, the difference, the speed over the "
			+ "one to beat. Time: no speed. Delta: only the difference. Speed: the speed and how far off it is, no "
			+ "times. Compact: the time over its difference and the speed over its difference. Quick Edit "
			+ "switches it too.");

		RunBarLayout = config.Bind("HUD", "Run Bar Layout", RunBar.HudLayout.Horizontal,
			"The Run Bar's shape: a bar along the top or bottom edge, a column down the left or right side, or an L "
			+ "around a corner.");

		RunBarVertical = config.Bind("HUD", "Run Bar Vertical", HudVertical.Top,
			"Where the Run Bar sits between the top and the bottom. Middle is only for the Vertical layout - the "
			+ "others take Top instead. At the bottom, the Run Controls slide out above it.");

		RunBarHorizontal = config.Bind("HUD", "Run Bar Horizontal", HudHorizontal.Center,
			"Where the Run Bar sits between the left and the right. Center is only for the Horizontal layout - the "
			+ "others take Right instead.");

		RunBarOffsetX = config.Bind("HUD", "Run Bar Offset X", 0,
			new ConfigDescription("Moves the Run Bar from its place, in pixels. More is further right.",
				new AcceptableValueRange<int>(-MaxOffset, MaxOffset)));

		RunBarOffsetY = config.Bind("HUD", "Run Bar Offset Y", 0,
			new ConfigDescription("Moves the Run Bar from its place, in pixels. More is further down.",
				new AcceptableValueRange<int>(-MaxOffset, MaxOffset)));

		RunBarOpacity = config.Bind("HUD", "Run Bar Opacity", 82,
			new ConfigDescription("How solid the Run Bar's background is, in percent: 100 hides the race behind it, "
			                      + "0 leaves only the text.", new AcceptableValueRange<int>(0, 100)));

		LevelCardMedals = config.Bind("HUD", "Level Card Medals", MedalListMode.FromMinimum,
			"Which medals the Medals card lists. From Minimum: from the medal a free skip needs up, the ones the hunt "
			+ "does not need grayed out. Relevant: only from the free skip's medal to the target. Next: only the next "
			+ "medal your best run has not beaten. Adjacent: only the medals right around your best run, the next "
			+ "one and the one it has. All: every medal. "
			+ "None: only your time. Quick Edit switches it too.");

		ShowLevelCardName = config.Bind("HUD", "Show Level Card Name", true,
			"The level's name on the Level Card. Quick Edit switches it too.");
		ShowLevelCardAuthor = config.Bind("HUD", "Show Level Card Author", true,
			"Who made the level, on the Level Card. Quick Edit switches it too.");
		ShowLevelCardAge = config.Bind("HUD", "Show Level Card Age", true,
			"The day the level went up and how long ago that is, on the Level Card. Quick Edit switches it too.");
		ShowLevelCardThumbnail = config.Bind("HUD", "Show Level Card Thumbnail", true,
			"The level's picture on the Level Card. Quick Edit switches it too.");

		LevelCardOrientation = config.Bind("HUD", "Level Card Orientation", CardOrientation.Auto,
			"How the Level Card lays out. Horizontal: the picture beside the words. Vertical: the picture above them. "
			+ "Auto: Vertical while the card stands in a column down the side, Horizontal anywhere else. Quick Edit "
			+ "switches it too.");

		MedalLabels = config.Bind("HUD", "Medal Labels", MedalLabelMode.Icon,
			"What stands before a medal's time on the Medals card: its picture, its name (Author Time), its short name "
			+ "(AT), or the picture with one of them. Quick Edit switches it too.");

		MedalColors = config.Bind("HUD", "Medal Colors", MedalColorMode.Color,
			"How the Medals card colors a medal's name and time. Color: in the medal's own color. Shades: white for "
			+ "the medals the hunt needs, gray for the rest. Quick Edit switches it too.");

		MedalTimes = config.Bind("HUD", "Medal Times", MedalTimeMode.TimeAndDelta,
			"Which numbers the Medals card shows: the medal's time and how far your best run is from it, only one of "
			+ "the two, or none. Quick Edit switches it too.");

		RunBarScale = SizeSetting(config, "Run Bar Scale", "How big the whole Run Bar is, its text included");
		RunBarFont = SizeSetting(config, "Run Bar Font", "How big the Run Bar's text is, the bar keeping its size");
		RunBarWindow = new HudWindow("Run Bar", RunBarLayout, RunBarVertical, RunBarHorizontal, RunBarOffsetX, RunBarOffsetY,
			RunBarScale, RunBarFont, RunBarOpacity, null, BindThemeOverride(config, "Run Bar"),
			BindTheme(config, "Run Bar"));
		HudThemeOverride = config.Bind("HUD", "Override ZeepSDK Theme", true,
			"Draws the Run Bar, the Level Card, the Medals and the Splits in HUD Theme instead of ZeepSDK's theme. Each "
			+ "of them can still override it with a theme of its own.");
		HudTheme = config.Bind("HUD", "HUD Theme", ZeepStyle.Orange,
			"The theme the HUD is drawn in while Override ZeepSDK Theme is on.");
		LevelCardWindow = BindWindow(config, "Level Card");
		MedalsWindow = BindWindow(config, "Medals");
		SplitsWindow = BindWindow(config, "Splits");
		LevelCardMirrorHorizontal = BindMirror(config, "Level Card", "Horizontal",
			"the picture at the left and the words at the right");
		LevelCardMirrorVertical = BindMirror(config, "Level Card", "Vertical",
			"in the Vertical orientation, the picture under the words");
		MedalsMirrorHorizontal = BindMirror(config, "Medals", "Horizontal", "the medal at the right, the numbers before it");
		MedalsMirrorVertical =
			BindMirror(config, "Medals", "Vertical", "the slowest medal at the top, the fastest at the bottom");
		SplitsMirrorHorizontal = BindMirror(config, "Splits", "Horizontal", "the checkpoint's number in the rightmost column");
		SplitsMirrorVertical =
			BindMirror(config, "Splits", "Vertical", "the finish at the top, the first checkpoint at the bottom");
		StopwatchScale = SizeSetting(config, "Stopwatch Scale", "How big the Stopwatch in the middle is");
		StopwatchFont = SizeSetting(config, "Stopwatch Font", "How big the Stopwatch's text is");

		StopwatchOffsetX = config.Bind("Stopwatch", "Stopwatch Offset X", 0,
			new ConfigDescription("Moves the Stopwatch from its place, in pixels. More is further right.",
				new AcceptableValueRange<int>(-MaxOffset, MaxOffset)));

		StopwatchOffsetY = config.Bind("Stopwatch", "Stopwatch Offset Y", 0,
			new ConfigDescription("Moves the Stopwatch from its place, in pixels. More is further down.",
				new AcceptableValueRange<int>(-MaxOffset, MaxOffset)));

		ShowStopwatch = config.Bind("Stopwatch", "Show Stopwatch", true,
			"ATH's Stopwatch in the middle during a hunt: the time with the medals to beat under it. Off, the game "
			+ "shows its own race timer.");

		ShowRunBar = config.Bind("HUD", "Show Run Bar", true,
			"The Run Bar during a hunt: the clock, the score and the buttons. The ATH dropdown in the menu bar "
			+ "switches it too.");

		ShowLevelCard = config.Bind("HUD", "Show Level Card", true,
			"The Level Card during a hunt: the level, who made it, your attempts and the time spent on it. The ATH "
			+ "dropdown in the menu bar switches it too.");

		ShowLevelCardMedals = config.Bind("HUD", "Show Level Card Medals", true,
			"The Medals card during a hunt: the level's medals and your best run among them. Off, the game's live "
			+ "ranking can still show them, as Live Ranking says. The ATH dropdown in the menu bar switches it too.");

		ShowGameLevelName = config.Bind("HUD", "Show Game Level Name", false,
			"The game's own line with the level's name and author over its leaderboard, during a hunt. Off, the Level "
			+ "Card says it alone. Takes effect on the next level, and at once in the HUD Editor.");

		LiveRanking = config.Bind("HUD", "Live Ranking", LiveRankingMode.FromMinimum,
			"What ATH does to the game's live ranking during a hunt. Do Nothing: the game's ranking as it is. Turn "
			+ "Off: no ranking. The others merge the level's medals in among the players, picked like the Medals "
			+ "card's List. Quick Edit sets it too.");

		ShortRankingMedalNames = config.Bind("HUD", "Short Medal Names in Ranking", false,
			"The medals in the game's live ranking by two letters - AT, EX, WR - instead of their full names.");

		LevelCardLayout = config.Bind("HUD", "Level Card Layout", LevelCard.LevelCardLayout.Auto,
			"How much the Level Card shows. Full: the level's picture. Compact: the picture tucked away. Auto: Full "
			+ "while you stand, after a respawn too, and Compact once you have been driving for a moment. Quick Edit "
			+ "switches it too.");

		MedalsLayout = config.Bind("HUD", "Medals Layout", LevelCard.LevelCardLayout.Full,
			"How much the Medals show. Full: how far your best run is from each medal. Compact: that left out while "
			+ "the times show. Quick Edit switches it too.");

		// The Medals have no Auto any more: one saved with it shows Full.
		if (MedalsLayout.Value == LevelCard.LevelCardLayout.Auto)
		{
			MedalsLayout.Value = LevelCard.LevelCardLayout.Full;
		}

		CountManualLevels = config.Bind("Community", "Count Manual Levels", true,
			"A level the host adds to the playlist and skips to by hand joins the Community Medal Hunt like a random "
			+ "level. Off: the hunt moves the lobby on to its own next level.");

		HideServerMessage = config.Bind("Community", "Hide Server Message", true,
			"Hides a Community Medal Hunt's server message while ATH draws the hunt itself.");

		LiveTimes = config.Bind("Community", "Live Times", false,
			"[hidden] The Team Panel shows the running time of every player driving right now.");

		LobbyName = config.Bind("Community", "Lobby Name", "ATH Community Medal Hunt",
			"The name of the lobby a Community Medal Hunt opens. A hunt in a lobby you already host keeps its name.");

		DebugWhispers = config.Bind("Community", "Debug Whispers", false,
			"The host gets a copy of every private message the hunt sends to a player, marked [Debug].");

		DebugLogs = config.Bind("Developer", "Debug Logs", false,
			"Writes everything ATH does into the BepInEx log, not only its warnings and errors. Turn it on when "
			+ "something goes wrong and send the log along with what happened.");

		GraphQlUrl = config.Bind("Backend", "GraphQL URL", "https://graphql.zeepki.st/",
			"Where ATH asks GTR for levels and records. Only change it if you know what you are doing.");

		GtrUrl = config.Bind("Backend", "GTR URL", "https://backend.zeepki.st/",
			"Where the GTR mod uploads records. ATH only checks it is up, since a hunt is worth little if the times are "
			+ "not being recorded. Only change it if you know what you are doing.");
	}

	public ConfigEntry<bool> Enabled { get; }

	public ConfigEntry<bool> QuickReset { get; }

	public ConfigEntry<bool> ShowTutorial { get; }

	public ConfigEntry<bool> Sounds { get; }

	public ConfigEntry<int> SoundVolume { get; }

	/// <summary>Every sound's own settings, in the order the settings show them.</summary>
	public IReadOnlyList<SoundSetting> SoundSettings { get; }

	public ConfigEntry<bool> Autostart { get; }

	public ConfigEntry<int> AutostartSeconds { get; }

	public ConfigEntry<bool> RecapSkip { get; }

	public ConfigEntry<bool> RecapNextTier { get; }

	public ConfigEntry<KeyCode> HudEditorKey { get; }

	public ConfigEntry<string> CasualPlaylist { get; }

	public ConfigEntry<bool> OverhaulWelcomeShown { get; }

	public ConfigEntry<bool> SavePlaylistOnRunEnd { get; }

	public ConfigEntry<bool> DebugLogs { get; }

	public ConfigEntry<string> GraphQlUrl { get; }

	public ConfigEntry<string> GtrUrl { get; }

	public ConfigEntry<bool> StartLights { get; }

	public ConfigEntry<int> StartLightPitch { get; }

	public ConfigEntry<int> StartLightGoStep { get; }

	public ConfigEntry<bool> Splits { get; }

	public ConfigEntry<SplitRowMode> SplitRows { get; }

	public ConfigEntry<SplitColumnMode> SplitColumns { get; }

	public ConfigEntry<int> SplitsMaxCheckpoints { get; }

	public ConfigEntry<LiveRankingMode> LiveRanking { get; }

	public ConfigEntry<HudLayout> RunBarLayout { get; }

	public ConfigEntry<HudVertical> RunBarVertical { get; }

	public ConfigEntry<HudHorizontal> RunBarHorizontal { get; }

	public ConfigEntry<int> RunBarOffsetX { get; }

	public ConfigEntry<int> RunBarOffsetY { get; }

	public ConfigEntry<int> RunBarOpacity { get; }

	public ConfigEntry<MedalListMode> LevelCardMedals { get; }

	public ConfigEntry<bool> ShowLevelCardName { get; }

	public ConfigEntry<bool> ShowLevelCardAuthor { get; }

	public ConfigEntry<bool> ShowLevelCardAge { get; }

	public ConfigEntry<bool> ShowLevelCardThumbnail { get; }

	public ConfigEntry<CardOrientation> LevelCardOrientation { get; }

	public ConfigEntry<MedalLabelMode> MedalLabels { get; }

	public ConfigEntry<MedalColorMode> MedalColors { get; }

	public ConfigEntry<MedalTimeMode> MedalTimes { get; }


	public ConfigEntry<LevelCardLayout> LevelCardLayout { get; }

	public ConfigEntry<LevelCardLayout> MedalsLayout { get; }

	public ConfigEntry<MirrorMode> LevelCardMirrorHorizontal { get; }

	public ConfigEntry<MirrorMode> LevelCardMirrorVertical { get; }

	public ConfigEntry<MirrorMode> MedalsMirrorHorizontal { get; }

	public ConfigEntry<MirrorMode> MedalsMirrorVertical { get; }

	public ConfigEntry<MirrorMode> SplitsMirrorHorizontal { get; }

	public ConfigEntry<MirrorMode> SplitsMirrorVertical { get; }

	public ConfigEntry<int> RunBarScale { get; }

	public ConfigEntry<int> RunBarFont { get; }

	public ConfigEntry<bool> HudThemeOverride { get; }

	public ConfigEntry<ZeepStyle> HudTheme { get; }

	public HudWindow RunBarWindow { get; }

	public HudWindow LevelCardWindow { get; }

	public HudWindow MedalsWindow { get; }

	public HudWindow SplitsWindow { get; }

	public ConfigEntry<int> StopwatchScale { get; }

	public ConfigEntry<int> StopwatchFont { get; }

	public ConfigEntry<int> StopwatchOffsetX { get; }

	public ConfigEntry<int> StopwatchOffsetY { get; }

	public ConfigEntry<bool> ShowStopwatch { get; }

	public ConfigEntry<bool> ShowRunBar { get; }

	public ConfigEntry<bool> ShowLevelCard { get; }

	public ConfigEntry<bool> ShowLevelCardMedals { get; }

	public ConfigEntry<bool> ShortRankingMedalNames { get; }

	public ConfigEntry<bool> ShowGameLevelName { get; }

	public ConfigEntry<bool> CountManualLevels { get; }

	public ConfigEntry<bool> HideServerMessage { get; }

	public ConfigEntry<bool> LiveTimes { get; }

	public ConfigEntry<string> LobbyName { get; }

	public ConfigEntry<bool> DebugWhispers { get; }

	public SoundSetting Sound(AthSound sound)
	{
		return _sounds[sound];
	}

	/// <summary>A HUD element's Scale or Font, in percent of its own size.</summary>
	/// <summary>
	///     A Level Card window's settings, under its name: its place, top right like the game's level name, its
	///     offsets, its Scale and Font and its Opacity.
	/// </summary>
	private static HudWindow BindWindow(ConfigFile config, string name)
	{
		ConfigEntry<HudLayout> layout = config.Bind("HUD", $"{name} Place", HudLayout.Corner,
			$"Which way the {name} lines up. Corner: in the corner, windows there one under the other. Horizontal: "
			+ "along the top or bottom edge, beside what is in the corner. Vertical: down the side, past what is in the "
			+ "corner. Quick Edit picks it.");
		ConfigEntry<int> priority = config.Bind("HUD", $"{name} Priority", 3,
			new ConfigDescription($"Where the {name} goes among the windows in the same place: 1 first, 5 last. Equal "
			                      + "ones go in the order Level Card, Medals, Splits. A right click on the place in "
			                      + "Quick Edit steps it.",
				new AcceptableValueRange<int>(HudWindow.TopPriority, HudWindow.LowestPriority)));
		ConfigEntry<HudVertical> vertical = config.Bind("HUD", $"{name} Vertical", HudVertical.Top,
			$"Where the {name} sits between the top and the bottom. Quick Edit picks it.");
		ConfigEntry<HudHorizontal> horizontal = config.Bind("HUD", $"{name} Horizontal", HudHorizontal.Right,
			$"Where the {name} sits between the left and the right. Quick Edit picks it.");
		ConfigEntry<int> offsetX = config.Bind("HUD", $"{name} Offset X", 0,
			new ConfigDescription($"Moves the {name} from its place, in pixels. More is further right.",
				new AcceptableValueRange<int>(-MaxOffset, MaxOffset)));
		ConfigEntry<int> offsetY = config.Bind("HUD", $"{name} Offset Y", 0,
			new ConfigDescription($"Moves the {name} from its place, in pixels. More is further down.",
				new AcceptableValueRange<int>(-MaxOffset, MaxOffset)));
		ConfigEntry<int> opacity = config.Bind("HUD", $"{name} Opacity", 82,
			new ConfigDescription($"How solid the {name}'s background is, in percent: 100 hides the race behind it, "
			                      + "0 leaves only the text.", new AcceptableValueRange<int>(0, 100)));

		return new HudWindow(name, layout, vertical, horizontal, offsetX, offsetY,
			SizeSetting(config, $"{name} Scale", $"How big the whole {name} is, its text included"),
			SizeSetting(config, $"{name} Font", $"How big the {name}'s text is, its rows keeping their size"), opacity,
			priority, BindThemeOverride(config, name), BindTheme(config, name));
	}

	private static ConfigEntry<bool> BindThemeOverride(ConfigFile config, string name)
	{
		return config.Bind("HUD", $"{name} Theme Override", false,
			$"Draws the {name} in a theme of its own instead of the HUD's or ZeepSDK's. Quick Edit switches it too.");
	}

	private static ConfigEntry<ZeepStyle> BindTheme(ConfigFile config, string name)
	{
		return config.Bind("HUD", $"{name} Theme", ZeepStyle.Dark,
			$"The theme the {name} is drawn in while it overrides. Quick Edit picks it too.");
	}

	/// <summary>Whether a window reads as its mirror image along one axis; Auto follows its place.</summary>
	private static ConfigEntry<MirrorMode> BindMirror(ConfigFile config, string name, string axis, string mirrored)
	{
		string auto = axis == "Horizontal" ? "on the left side of the screen" : "at the bottom of the screen";

		return config.Bind("HUD", $"{name} Mirror {axis}", MirrorMode.Auto,
			$"The {name} as its mirror image: {mirrored}. Auto: mirrored while it stands {auto}. Quick Edit switches it "
			+ "too.");
	}

	private static ConfigEntry<int> SizeSetting(ConfigFile config, string key, string what)
	{
		return config.Bind("HUD", key, 100,
			new ConfigDescription($"{what}, in percent. The HUD Editor shows it live.",
				new AcceptableValueRange<int>(MinSizePercent, MaxSizePercent)));
	}

	/// <summary>Every sound, grouped by what it has to say, the way docs/SOUNDS.md lists them.</summary>
	private static List<SoundSetting> SoundCatalog(ConfigFile config)
	{
		return
		[
			new SoundSetting(config, AthSound.CriticalSkip, "ALARMING", "Critical Skip",
				"A skip while the next penalty ends the run, so the run is lost: a sad trombone."),
			new SoundSetting(config, AthSound.LastTenSeconds, "ALARMING", "Last 10 Seconds",
				"Each of the run clock's last ten seconds, in a Community Hunt too: the countdown beep."),
			new SoundSetting(config, AthSound.LastMinute, "ALARMING", "Last Minute",
				"The run clock's last minute: an analog clock ticking every quarter second, louder on each whole "
				+ "second, very quiet at first and louder the closer it gets to zero."),
			new SoundSetting(config, AthSound.MedalAlert, "ALARMING", "Medal Alert",
				"The medal you chase is about to be gone on this attempt: four quick high pips."),
			new SoundSetting(config, AthSound.MedalMissed, "ALARMING", "Medal Missed",
				"The medal is gone on this attempt: two longer pips stepping down."),
			new SoundSetting(config, AthSound.TimeRunningLow, "WARNING", "Time Running Low",
				"The next penalty skip would end the run: three urgent notes down."),
			new SoundSetting(config, AthSound.MedalTight, "WARNING", "Medal Tight",
				"The medal is getting tight on this attempt: two short pips, like a radar beeper."),
			new SoundSetting(config, AthSound.PenaltySkip, "WARNING", "Penalty Skip",
				"A skip that costs time: the game's own crash \"Blargh\"."),
			new SoundSetting(config, AthSound.FreeSkip, "SUCCESS", "Free Skip",
				"A skip that costs nothing - on the skip medal, with a free skip, or with no clock: three quick light "
				+ "notes up."),
			new SoundSetting(config, AthSound.TargetSkip, "SUCCESS", "Target Skip",
				"Moving on from a level whose target you took, by Skip or by Quick Reset: a quick bright run up to the "
				+ "octave."),
			new SoundSetting(config, AthSound.HalfTime, "INFO", "Half Time",
				"The run clock drops to half its start time, once per run: two calm notes up."),
			new SoundSetting(config, AthSound.LowTime, "INFO", "Low Time",
				"The clock turns yellow, one more penalty and the next one ends the run: two soft notes down."),
			new SoundSetting(config, AthSound.Overtime, "INFO", "Overtime",
				"The clock runs out mid-attempt and overtime starts: the green start beep held long, with an air horn."),
			new SoundSetting(config, AthSound.GoldCollected, "SUCCESS", "Gold Collected",
				"A new gold medal: a short rolled chord."),
			new SoundSetting(config, AthSound.AuthorCollected, "SUCCESS", "Author Time Collected",
				"The author time, the goal reached: a chord rolled up an octave."),
			new SoundSetting(config, AthSound.SummaryChime, "SUCCESS", "Summary Chime",
				"A medal counted in on the Level Summary: two high bell notes."),
			new SoundSetting(config, AthSound.RecapAward, "SUCCESS", "Recap Award",
				"Each trophy as it comes in the recap: a cling, a step higher every time."),
			new SoundSetting(config, AthSound.CommonReveal, "SUCCESS", "Common Reveal",
				"The Common trophies come up in the recap: two soft bell notes."),
			new SoundSetting(config, AthSound.UncommonReveal, "SUCCESS", "Uncommon Reveal",
				"The Uncommon trophies come up in the recap: three quick bright notes up."),
			new SoundSetting(config, AthSound.RareReveal, "SUCCESS", "Rare Reveal",
				"The Rare trophies come up in the recap: a sparkling run of bells up two octaves."),
			new SoundSetting(config, AthSound.EpicReveal, "SUCCESS", "Epic Reveal",
				"The Epic trophies come up in the recap: three big chords climbing to the top, with a sparkle."),
			new SoundSetting(config, AthSound.LegendaryReveal, "SUCCESS", "Legendary Reveal",
				"The Legendary trophies come up in the recap: a trumpet fanfare over timpani, a roll and a cymbal "
				+ "crash, the game's own kazoos quietly behind it."),
			new SoundSetting(config, AthSound.MythicReveal, "SUCCESS", "Mythic Reveal",
				"A Mythic tier comes up in the recap: the opening of Strauss' \"Also sprach Zarathustra\" - an organ, the "
				+ "trumpet climbing, chords turning major and minor, timpani left and right - for half a minute."),
			new SoundSetting(config, AthSound.StartLights, "MISC", "Start Lights",
				"The start countdown of every attempt: beep, beep, a step higher on go."),
			new SoundSetting(config, AthSound.RunOver, "MISC", "Run Over", "The whole run is over: the game's own gift jingle."),
			new SoundSetting(config, AthSound.SummaryStamp, "MISC", "Summary Stamp",
				"The stamp with how the level ended lands on the Level Summary: a short dull thud, like a drum."),
			new SoundSetting(config, AthSound.PersonalBest, "SUCCESS", "New PB",
				"The NEW PB stamp lands on the recap: the stamp's thud over a timpani, then a bell ring and a sparkle of "
				+ "high notes running up."),
			new SoundSetting(config, AthSound.SummaryTick, "MISC", "Summary Tick",
				"The clock counting on the Level Summary: quick soft ticks."),
			new SoundSetting(config, AthSound.SnipeTick, "MISC", "Snipe Tick",
				"Each of the last ten seconds of a Community Hunt's snipe window: a soft tick."),
			new SoundSetting(config, AthSound.MenuHover, "MISC", "Menu Hover",
				"The pointer or the controller reaches a button in ATH's menus: the game's own hover. The game's own "
				+ "menu sound setting turns it off too."),
			new SoundSetting(config, AthSound.MenuClick, "MISC", "Menu Click",
				"A button in ATH's menus is pressed: the game's own click. The game's own menu sound setting turns it "
				+ "off too."),
			new SoundSetting(config, AthSound.InvalidCode, "MISC", "Invalid Code",
				"Paste Code found no rule code on the clipboard: the game's own crash \"Blargh\".")
		];
	}
}
