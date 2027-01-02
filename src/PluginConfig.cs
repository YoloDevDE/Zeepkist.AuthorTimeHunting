using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using AuthorTimeHunting.Duel;
using AuthorTimeHunting.Enums;
using AuthorTimeHunting.Gamemodes;
using AuthorTimeHunting.GameUi;
using AuthorTimeHunting.LevelCard;
using AuthorTimeHunting.QuickEdit;
using AuthorTimeHunting.Ranking;
using AuthorTimeHunting.RunBar;
using AuthorTimeHunting.Sound;
using AuthorTimeHunting.Trophies;
using BepInEx.Configuration;
using UnityEngine;
using Logger = AuthorTimeHunting.Util.Logger;

namespace AuthorTimeHunting;

/// <summary>
///     The plugin's BepInEx config entries. The settings show the ones <see cref="Menu.SettingsRows" /> draws, Quick
///     Edit those of the HUD; the mod sets the rest itself, or they wait for a feature to come back.
/// </summary>
public class PluginConfig
{
	/// <summary>How small and how big a HUD element's Scale and Font can be set, in percent.</summary>
	public const int MinSizePercent = 50;

	public const int MaxSizePercent = 200;

	/// <summary>How narrow or flat a window can get, in percent: any less and its rows run into each other.</summary>
	public const int MinStretchPercent = 70;

	/// <summary>The shortest countdown Autostart takes, so the Start Window can still be read.</summary>
	public const int MinAutostartSeconds = 5;

	public const int MaxAutostartSeconds = 600;

	/// <summary>How much of the lobby a vote skip can ask for, in percent, and from how many players a lobby can be a big one.</summary>
	public const int MinVotePercent = 5;

	public const int MaxVotePercent = 100;

	public const int MinBigLobby = 2;

	public const int MaxBigLobby = 64;

	/// <summary>How far a HUD window or the Stopwatch may move from its place, in pixels, either way.</summary>
	public const int MaxOffset = 6000;

	/// <summary>The fewest and the most checkpoints the splits show at once.</summary>
	public const int MinSplitsCheckpoints = 1;

	public const int MaxSplitsCheckpoints = 20;

	/// <summary>How solid a HUD window's background is before the player changes it, in percent.</summary>
	private const int _windowOpacity = 82;

	/// <summary>Values the Level Card Layout and the Medals Layout had.</summary>
	private const string _autoLayout = "Auto";

	private const string _compactLayout = "Compact";

	/// <summary>The "Run" in a setting's name at the start of its line in the file, never one in a value or a description.</summary>
	private static readonly Regex _oldKey = new(
		@"(?<=^(?:Show )?)Run(?= Bar [^=\r\n]*=)|(?<=^Save Playlist on )Run(?= End =)|^Run(?= Over (?:Enabled|Volume) =)",
		RegexOptions.Multiline
	);

	private readonly Dictionary<AthSound, SoundSetting> _sounds;

	public PluginConfig(ConfigFile config)
	{
		// Every bind and removal would write the whole file on its own.
		config.SaveOnConfigSet = false;
		RenameOldKeys(config);

		Enabled = config.Bind(
			"General",
			"Enabled",
			true,
			"Disabled, ATH leaves the game alone: no button, no menu, no hooks, until it is enabled again in the game's " +
			"mod settings."
		);

		Autoskip = config.Bind(
			"General",
			"Autoskip",
			AutoskipMode.OnRespawn,
			"What brings the next level once you took the target. On Respawn: your next respawn - unless you pick Grind " +
			"This Level in the race results. On Success: it comes by itself, half a second after the finish. " +
			"Disabled: nothing, you skip by hand."
		);

		Autorespawn = config.Bind(
			"General",
			"Autorespawn on Medal Miss",
			false,
			"Respawns you as soon as your attempt is slower than the medal of the Consolation Skip, gold in an Author Time " +
			"Hunt, even after a crash. " +
			"Without such a medal, the target counts. If a slower medal still gives you time back, it waits for that. Under a " +
			"limit of attempts, the respawn after the last one loses the level."
		);

		ShowTutorial = config.Bind(
			"General",
			"Show Tutorial",
			true,
			"The ATH Intro Screen opens on the first page of the tutorial. Disabled, it opens on its overview. Clicking " +
			"through the whole tutorial within a few seconds disables it."
		);

		PauseMenuButton = config.Bind(
			"Pause Menu",
			"ATH Menu Button",
			PauseMenuButtonMode.OnlyOnHunt,
			"When the game's pause menu has the ATH Menu button beside it. Only as Host: in a lobby you host. Only Online: in " +
			"any online lobby. It is never there while you test a level from the editor."
		);

		PauseMenuHuntButtons = config.Bind(
			"Pause Menu",
			"Show Hunt Buttons",
			true,
			"The hunt beside the game's pause menu: Skip, Broken, Pause, Restart and End Hunt over its rules and code on the " +
			"right, Autoskip on the left. They are only there during a hunt. Disabled, the Hunt Bar still has all of them but Autoskip."
		);

		Autostart = config.Bind(
			"General",
			"Autostart",
			false,
			"The ATH Intro Screen is the window before a hunt. Auto Start: its Start button counts down and starts the " +
			"hunt by itself, and with Show Tutorial enabled each page of the tutorial turns the same way first. " +
			"Pressing a button still goes on at once, and Back stops the countdown. Manual Start: it waits for you."
		);

		AutostartSeconds = config.Bind(
			"General",
			"Autostart Countdown",
			30,
			new ConfigDescription(
				"How many seconds the ATH Intro Screen counts down on Auto Start before the hunt " +
				"starts, and each page of the tutorial before it turns.",
				new AcceptableValueRange<int>(MinAutostartSeconds, MaxAutostartSeconds)
			)
		);

		ShowPlayMenuButton = config.Bind(
			"General",
			"Show ATH Button on Play Game",
			true,
			"The purple Author Time Hunting button beside Zeepkist Online on the game's Play Game screen. Disabled, the ATH Menu " +
			"still opens with its key, the menu bar and the pause menu."
		);

		TrophyAnimation = config.Bind(
			"General",
			"Trophy Animation",
			Trophies.TrophyAnimation.Always,
			"When the recap turns over your trophies one by one before it shows the rest. Always: all of them, every time. When " +
			"One Is New: all of them, if you earned one for the first time. Only New Ones: just those. New or Epic+: the new " +
			"ones and everything from Epic up. Only Epic+: everything from Epic up. Never: straight to the recap. Replay Recap " +
			"and the History always show all of them."
		);

		RecapSkip = config.Bind(
			"General",
			"Enable Button to Skip to Recap",
			false,
			"While the recap turns over the trophies, a button and B skip straight to the overview. Disabled, every " +
			"tier is revealed, and only Escape closes the recap in its first seconds."
		);

		RecapNextTier = config.Bind(
			"General",
			"Enable Next Tier Button",
			false,
			"While the recap turns over the trophies, a button brings the next tier on at once. Disabled, each tier " +
			"takes its time."
		);

		AthMenuKey = config.Bind(
			"Hotkeys",
			"ATH Menu Key",
			KeyCode.KeypadMultiply,
			"The key that opens and closes the ATH Menu. Click it and press a key; Backspace takes none."
		);

		HudEditorKey = config.Bind(
			"General",
			"HUD Editor Key",
			KeyCode.KeypadPlus,
			"The key that opens the HUD Editor while you are on a level, and closes it again like its X. Click it and " +
			"press a key; Backspace takes none."
		);

		HideUiKey = config.Bind(
			"Hotkeys",
			"Hide ATH UI Key",
			KeyCode.None,
			"The key that takes everything ATH shows off the screen, and brings it back. The hunt goes on meanwhile. None by " +
			"default. Click it and press a key; Backspace takes none."
		);

		PauseKey = config.Bind(
			"Hotkeys",
			"Pause / Resume Key",
			KeyCode.None,
			"The key that pauses the hunt and lets it run again, like the Pause button. None by default. Click it and press a " +
			"key; Backspace takes none."
		);

		SkipKey = config.Bind(
			"Hotkeys",
			"Skip Key",
			KeyCode.None,
			"The key that skips the level at the price the Hunt Bar shows, or votes to skip in someone else's " +
			"multiplayer hunt. None by default. Click it and press a key; Backspace takes none."
		);

		BrokenKey = config.Bind(
			"Hotkeys",
			"Broken Skip Key",
			KeyCode.None,
			"The key that writes the level off as broken, which costs nothing. None by default. Click it and press a " +
			"key; Backspace takes none."
		);

		RestartKey = config.Bind(
			"Hotkeys",
			"Restart Hunt Key",
			KeyCode.None,
			"The key that restarts the hunt. Hold it. None by default. Click it and press a " + "key; Backspace takes none."
		);

		StopKey = config.Bind(
			"Hotkeys",
			"Stop Hunt Key",
			KeyCode.None,
			"The key that stops the hunt. Hold it. None by default. Click it and press a " + "key; Backspace takes none."
		);

		AutoskipKey = config.Bind(
			"Hotkeys",
			"Autoskip Key",
			KeyCode.None,
			"The key that switches Autoskip to its next option during a hunt. None by default. Click it and press a " +
			"key; Backspace takes none."
		);

		AutorespawnKey = config.Bind(
			"Hotkeys",
			"Autorespawn Key",
			KeyCode.None,
			"The key that switches Autorespawn on Medal Miss on and off during a hunt. None by default. Click it and press a " +
			"key; Backspace takes none."
		);

		Sounds = config.Bind("Sound", "Sounds", true, "ATH plays its sounds. Disabled, it plays none at all.");

		SoundVolume = config.Bind(
			"Sound",
			"Volume",
			100,
			new ConfigDescription(
				"The master volume of every ATH sound, in percent. ATH's own " +
				"tones also follow the game's master and gameplay volume.",
				new AcceptableValueRange<int>(0, 100)
			)
		);

		SoundSettings = SoundCatalog(config);
		_sounds = SoundSettings.ToDictionary(setting => setting.Sound);

		CasualPlaylist = config.Bind(
			"General",
			"Casual Playlist",
			"",
			"The saved playlists a Playlist Hunt drives, by their file names with a | between them. Picked on the ATH Menu's " +
			"Play page."
		);

		OverhaulWelcomeShown = config.Bind(
			"General",
			"Overhaul Welcome Shown",
			false,
			"Whether the window that welcomes you to 3.0 was closed once."
		);

		SavePlaylistOnRunEnd = config.Bind(
			"General",
			"Save Playlist on Hunt End",
			false,
			"When a hunt ends, its levels are saved as a playlist of their own, to drive them again."
		);

		SaveSharedPictures = config.Bind(
			"General",
			"Save Shared Pictures",
			false,
			"Share puts a picture of your recap or your trophies into the clipboard, ready to paste. Enabled, each one is " +
			"also saved in your Pictures folder, under Author Time Hunting."
		);

		StartLights = config.Bind(
			"Stopwatch",
			"Start Lights",
			true,
			"Replaces the running time with three lights during the start countdown."
		);

		StartAttempt = config.Bind(
			"Stopwatch",
			"Show Attempt at Start",
			true,
			"Shows which attempt it is during the start countdown, and when it is your final one."
		);

		StartLevel = config.Bind(
			"Stopwatch",
			"Show Level at Start",
			true,
			"Under the attempt: which level of the hunt it is, and the time you have spent on it."
		);

		StartLightPitch = config.Bind(
			"Stopwatch",
			"Start Light Pitch",
			-12,
			new ConfigDescription(
				"Moves the start lights' beep up or down, in semitones.",
				new AcceptableValueRange<int>(-12, 12)
			)
		);

		StartLightGoStep = config.Bind(
			"Stopwatch",
			"Start Light Go Step",
			7,
			new ConfigDescription(
				"How far above the red and amber beep the green beep is, in semitones. " + "7 is a fifth, 12 an octave.",
				new AcceptableValueRange<int>(0, 24)
			)
		);

		Splits = config.Bind(
			"Checkpoint Splits",
			"Checkpoint Splits",
			true,
			"The Splits card during a hunt: every checkpoint of the level with the gap to your best time on it, " +
			"instead of the one-second popup the game shows. The menu bar's ATH > HUD switches it too."
		);

		SplitRows = config.Bind(
			"Checkpoint Splits",
			"Split Rows",
			SplitRowMode.All,
			"Which checkpoints the splits list. All: every one, Max Checkpoints at a time around the car, and the finish. " +
			"Adjacent: only the one driven last, the one you are heading for and the next. Driven: only the ones this " +
			"attempt has driven. Last: only the one driven last, big. None: no checkpoints."
		);

		SplitsMaxCheckpoints = config.Bind(
			"Checkpoint Splits",
			"Max Checkpoints Shown",
			5,
			new ConfigDescription(
				"The most checkpoints shown at the same time. A level with more shows the ones " + "around the car.",
				new AcceptableValueRange<int>(MinSplitsCheckpoints, MaxSplitsCheckpoints)
			)
		);

		SplitColumns = config.Bind(
			"Checkpoint Splits",
			"Split Columns",
			SplitColumnMode.Full,
			"Which numbers the splits show. Full: the time over the one to beat, the difference, the speed over the " +
			"one to beat. Time: no speed. Delta: only the difference. Speed: the speed and how far off it is, no " +
			"times. Compact: the time over its difference and the speed over its difference."
		);

		RunBarLayout = config.Bind(
			"HUD",
			"Hunt Bar Layout",
			HudLayout.Horizontal,
			"The Hunt Bar's shape: a bar along the top or bottom edge, a column down the left or right side, or an L " +
			"around a corner."
		);

		RunBarVertical = config.Bind(
			"HUD",
			"Hunt Bar Vertical",
			HudVertical.Top,
			"Where the Hunt Bar sits between the top and the bottom. Middle is only for the Vertical layout - the " +
			"others take Top instead. At the bottom, the Hunt Controls slide out above it."
		);

		RunBarHorizontal = config.Bind(
			"HUD",
			"Hunt Bar Horizontal",
			HudHorizontal.Center,
			"Where the Hunt Bar sits between the left and the right. Center is only for the Horizontal layout - the " +
			"others take Right instead."
		);

		RunBarOffsetX = config.Bind(
			"HUD",
			"Hunt Bar Offset X",
			0,
			new ConfigDescription(
				"Moves the Hunt Bar from its place, in pixels. More is further right.",
				new AcceptableValueRange<int>(-MaxOffset, MaxOffset)
			)
		);

		RunBarOffsetY = config.Bind(
			"HUD",
			"Hunt Bar Offset Y",
			0,
			new ConfigDescription(
				"Moves the Hunt Bar from its place, in pixels. More is further down.",
				new AcceptableValueRange<int>(-MaxOffset, MaxOffset)
			)
		);

		RunBarOpacity = config.Bind(
			"HUD",
			"Hunt Bar Opacity",
			82,
			new ConfigDescription(
				"How solid the Hunt Bar's background is, in percent: 100 hides the race behind it, " + "0 leaves only the text.",
				new AcceptableValueRange<int>(0, 100)
			)
		);

		LevelCardMedals = config.Bind(
			"HUD",
			"Level Card Medals",
			MedalListMode.FromMinimum,
			"Which medals you see. Consolation and Up: from the medal of the Consolation Skip up, the ones past your target in " +
			"gray. Consolation to Target: only the ones your hunt needs. Next One: the next medal you can take. Yours and Next " +
			"One: the best medal you have and the next. All: every medal. Only Your Time: no medals."
		);

		ShowLevelCardName = config.Bind("HUD", "Show Level Card Name", true, "The level's name on the Level Card.");
		ShowLevelCardAuthor = config.Bind("HUD", "Show Level Card Author", true, "Who made the level, on the Level Card.");
		ShowLevelCardAge = config.Bind(
			"HUD",
			"Show Level Card Age",
			true,
			"The day the level went up and how long ago that is, on the Level Card."
		);
		ShowLevelCardThumbnail = config.Bind("HUD", "Show Level Card Thumbnail", true, "The level's picture on the Level Card.");

		ShowLevelCardAttempts = config.Bind(
			"HUD",
			"Show Level Card Attempts",
			true,
			"Your last attempts on the level in a list, with their times. While the Level Card is compact it is tucked away."
		);

		LevelCardOrientation = config.Bind(
			"HUD",
			"Level Card Orientation",
			CardOrientation.Auto,
			"How the Level Card lays out. Horizontal: the picture beside the words. Vertical: the picture above them. " +
			"Auto: Vertical while the card stands in a column down the side, Horizontal anywhere else. UnderHuntBar: one line " +
			"as wide as a horizontal Hunt Bar, right under it."
		);

		MedalLabels = config.Bind(
			"HUD",
			"Medal Labels",
			MedalLabelMode.Icon,
			"What stands in front of each medal's time: its icon, its full name like Author Time, its short name like AT, or the " +
			"icon with one of them."
		);

		MedalColors = config.Bind(
			"HUD",
			"Medal Colors",
			MedalColorMode.Color,
			"Medal Colors: every medal in its own color. White and Gray: white for the medals your hunt needs, gray for the rest."
		);

		MedalTimes = config.Bind(
			"HUD",
			"Medal Times",
			MedalTimeMode.TimeAndDelta,
			"Time: what the medal takes. Gap: how far your best time is away from it. Show both, one or none."
		);

		RunBarScale = SizeSetting(config, "Hunt Bar Scale", "How big the whole Hunt Bar is, its text included");
		RunBarFont = SizeSetting(config, "Hunt Bar Font", "How big the Hunt Bar's text is, the bar keeping its size");
		RunBarWindow = new HudWindow("Hunt Bar")
		{
			Layout = RunBarLayout,
			Vertical = RunBarVertical,
			Horizontal = RunBarHorizontal,
			OffsetX = RunBarOffsetX,
			OffsetY = RunBarOffsetY,
			Scale = RunBarScale,
			Font = RunBarFont,
			Opacity = RunBarOpacity,
			WhileDriving = BindDriving(
				config,
				"Hunt Bar",
				DrivingMode.DoNothing,
				"the clock, the timeline and, unless it is vertical, the rule code. Messages still slide out, and moving the " +
				"mouse brings everything back"
			),
		};
		RunBarMirrorHorizontal = BindMirror(
			config,
			"Hunt Bar",
			"Horizontal",
			"in the Horizontal layout, Skip and Broken at the left and the medals at the right",
			MirrorMode.Off
		);
		RunBarMirrorVertical = BindMirror(
			config,
			"Hunt Bar",
			"Vertical",
			"in the Vertical layout, Broken and Skip over the clock and the medals under it",
			MirrorMode.Off
		);
		FinishPanelWindow = new HudWindow("Finish Panel")
		{
			OffsetX = BindOffset(config, "Finish Panel", "X", "right"),
			OffsetY = BindOffset(config, "Finish Panel", "Y", "down"),
			Scale = SizeSetting(config, "Finish Panel Scale", "How big the whole Finish Panel is, its text included"),
			Opacity = BindOpacity(config, "Finish Panel", 0),
		};
		ThemeOverride = config.Bind(
			"HUD",
			"Override ZeepSDK Theme",
			true,
			"The theme everything of ATH is drawn in: the HUD, the ATH Menu, the ATH Intro Screen and the recap. Off: the " +
			"theme you picked in ZeepSDK."
		);
		Theme = config.Bind("HUD", "HUD Theme", ZeepStyle.Orange, "The theme ATH is drawn in while Theme Override is on.");
		LevelCardWindow = BindWindow(
			config,
			"Level Card",
			HudLayout.Corner,
			HudVertical.Top,
			HudHorizontal.Right,
			BindDriving(
				config,
				"Level Card",
				DrivingMode.Compact,
				"its words, without the level's picture and your last attempts"
			)
		);
		MedalsWindow = BindWindow(
			config,
			"Medals",
			HudLayout.Corner,
			HudVertical.Top,
			HudHorizontal.Right,
			BindDriving(config, "Medals", DrivingMode.DoNothing, "the medals with their times, without the gap to them")
		);
		SplitsWindow = BindWindow(
			config,
			"Splits",
			HudLayout.Corner,
			HudVertical.Top,
			HudHorizontal.Right,
			BindDriving(config, "Splits", DrivingMode.DoNothing, "your last checkpoint and the next one")
		);
		LevelCardMirrorHorizontal = BindMirror(
			config,
			"Level Card",
			"Horizontal",
			"the picture at the left and the words at the right"
		);
		LevelCardMirrorVertical = BindMirror(
			config,
			"Level Card",
			"Vertical",
			"in the Vertical orientation, the picture under the words"
		);
		MedalsMirrorHorizontal = BindMirror(config, "Medals", "Horizontal", "the medal at the right, the numbers before it");
		MedalsMirrorVertical = BindMirror(
			config,
			"Medals",
			"Vertical",
			"the slowest medal at the top, the fastest at the bottom"
		);
		SplitsMirrorHorizontal = BindMirror(config, "Splits", "Horizontal", "the checkpoint's number in the rightmost column");
		SplitsMirrorVertical = BindMirror(
			config,
			"Splits",
			"Vertical",
			"the finish at the top, the first checkpoint at the bottom"
		);
		StopwatchScale = SizeSetting(config, "Stopwatch Scale", "How big the Stopwatch in the middle is");
		StopwatchFont = SizeSetting(config, "Stopwatch Font", "How big the Stopwatch's text is");
		StopwatchWidth = StretchSetting(config, "Stopwatch Width", "How wide the Stopwatch is, its text stretched with it");
		StopwatchHeight = StretchSetting(config, "Stopwatch Height", "How tall the Stopwatch is, its text stretched with it");

		StopwatchOffsetX = config.Bind(
			"Stopwatch",
			"Stopwatch Offset X",
			0,
			new ConfigDescription(
				"Moves the Stopwatch from its place, in pixels. More is further right.",
				new AcceptableValueRange<int>(-MaxOffset, MaxOffset)
			)
		);

		StopwatchOffsetY = config.Bind(
			"Stopwatch",
			"Stopwatch Offset Y",
			0,
			new ConfigDescription(
				"Moves the Stopwatch from its place, in pixels. More is further down.",
				new AcceptableValueRange<int>(-MaxOffset, MaxOffset)
			)
		);

		ShowStopwatch = config.Bind(
			"Stopwatch",
			"Show Stopwatch",
			true,
			"ATH's Stopwatch in the middle during a hunt: the time with the medal still in reach under it. Off, the " +
			"game shows its own race timer. The menu bar's ATH > HUD switches it too."
		);

		ShowFinishPanel = config.Bind(
			"HUD",
			"Show Finish Panel",
			true,
			"At the finish, what the attempt brought and how far you were off the medals. Off, or while the Stopwatch is off, the game " +
			"shows its own time. The menu bar's ATH > HUD switches it too."
		);

		FinishFormat = config.Bind(
			"Stopwatch",
			"Finish Format",
			GameUi.FinishFormat.TimesAndGaps,
			"How the finish shows the medals: their time with how far you are off it in brackets, or only how far you are off, " +
			"like +01.234 or + 1.234."
		);
		ShowFinishBest = config.Bind(
			"Stopwatch",
			"Show PB at the Finish",
			false,
			"A row at the finish with your best time on the level before this attempt."
		);

		ShowRunBar = config.Bind(
			"HUD",
			"Show Hunt Bar",
			true,
			"The Hunt Bar during a hunt: the clock, the score and the buttons. The menu bar's ATH > HUD switches " + "it too."
		);

		ShowRunBarCode = config.Bind(
			"HUD",
			"Show Hunt Bar Rule Code",
			true,
			"The hunt's rule code on the Hunt Bar's tab, with a button to copy it once the Hunt Controls are out. " +
			"In the Vertical layout it stands under the clock and only comes out with them."
		);

		ShowLevelCard = config.Bind(
			"HUD",
			"Show Level Card",
			true,
			"The Level Card during a hunt: the level, who made it, your attempts and the time spent on it. The menu " +
			"bar's ATH > HUD switches it too."
		);

		ShowLevelCardMedals = config.Bind(
			"HUD",
			"Show Level Card Medals",
			true,
			"The level's medals with your best time among them, during a hunt. The live ranking can show medals too, see Live " +
			"Ranking. The menu bar's ATH > HUD switches it too."
		);

		ShowTeamPanel = config.Bind(
			"HUD",
			"Show Team Panel",
			true,
			"The Team Panel in a multiplayer hunt: the lobby's medals, every player's time and what the next level waits " +
			"for. The menu bar's ATH > HUD switches it too."
		);

		TeamPanelWindow = BindWindow(
			config,
			"Team Panel",
			HudLayout.Vertical,
			HudVertical.Middle,
			HudHorizontal.Left,
			BindDriving(config, "Team Panel", DrivingMode.DoNothing, "your own row and what the next level waits for")
		);

		ShowDuelProgress = config.Bind(
			"HUD",
			"Show Duel Progress",
			true,
			"How far everyone in a duel is and what they do right now. The menu bar's ATH > HUD switches it too."
		);

		DuelProgressLayout = config.Bind(
			"HUD",
			"Duel Progress Layout",
			DuelLayout.Vertical,
			"Vertical: the players side by side, their timelines running down. Horizontal: one under the other, their " +
			"timelines running to the right."
		);

		DuelProgressWindow = BindWindow(
			config,
			"Duel Progress",
			HudLayout.Vertical,
			HudVertical.Middle,
			HudHorizontal.Left,
			BindDriving(
				config,
				"Duel Progress",
				DrivingMode.DoNothing,
				"the names, the timelines, the medals, the lives and the clocks"
			)
		);

		ShowGameLevelName = config.Bind(
			"HUD",
			"Show Game Level Name",
			false,
			"The game's own line with the level's name and author over its leaderboard, during a hunt. Off, the Level " +
			"Card says it alone. Takes effect on the next level, and at once in multiplayer and in the HUD Editor."
		);

		LiveRanking = config.Bind(
			"HUD",
			"Live Ranking",
			LiveRankingMode.FromMinimum,
			"What the game's live ranking shows during a hunt. Players Only: the ranking as the game has it. Nothing: it is " +
			"hidden. The others put medals in between the players. Consolation and Up: from the medal of the Consolation Skip " +
			"up. Consolation to Target: only the ones your hunt needs. Next Medal: the next you can take. Yours and Next Medal: " +
			"the best you have and the next. All Medals: every one."
		);

		ShortRankingMedalNames = config.Bind(
			"HUD",
			"Short Medal Names in Ranking",
			false,
			"Medals in the live ranking have short names: AT instead of Author Time, WR instead of World Record."
		);

		HuntLobby = config.Bind(
			"Community",
			"Hunt Lobby",
			LobbyKind.Public,
			"Who can join the multiplayer gamemodes, as last picked on their cards on the Play page."
		);

		EnableVoteSkip = config.Bind(
			"Community",
			"Enable Vote Skip",
			true,
			"Runs the game's own vote skip in a multiplayer hunt you start, on and off as its rules have it. " +
			"Off: the lobby keeps the vote skip it has, and your own skip never needs a vote."
		);

		SmallLobbyVotes = config.Bind(
			"Community",
			"Votes Needed in a Small Lobby",
			100,
			new ConfigDescription(
				"How much of a small lobby has to vote to skip a level, in percent.",
				new AcceptableValueRange<int>(MinVotePercent, MaxVotePercent)
			)
		);

		BigLobbyVotes = config.Bind(
			"Community",
			"Votes Needed in a Big Lobby",
			50,
			new ConfigDescription(
				"How much of a big lobby has to vote to skip a level, in percent.",
				new AcceptableValueRange<int>(MinVotePercent, MaxVotePercent)
			)
		);

		BigLobbyPlayers = config.Bind(
			"Community",
			"Big Lobby From",
			6,
			new ConfigDescription(
				"How many players make a lobby a big one. The votes needed follow at once when someone " + "joins or leaves.",
				new AcceptableValueRange<int>(MinBigLobby, MaxBigLobby)
			)
		);

		ShowHuntChat = config.Bind(
			"Community",
			"Show Hunt Chat Messages",
			false,
			"Shows a Community Medal Hunt's chat lines about each level: its name, who took it, skips and the next map. " +
			"Off: they stay out of your chat, as ATH's own HUD shows all of it. Players without ATH always get them."
		);

		ShowDisabledSettings = config.Bind(
			"General",
			"Show Disabled Settings",
			false,
			"Some settings of a gamemode build on others, so you cannot always reach all of them: Snipe Window only counts " +
			"in a multiplayer hunt that moves on by Snipe. On: the ones out of reach show too, in gray. Off: only the " +
			"ones you can set right now."
		);

		RevealMythics = config.Bind(
			"General",
			"Reveal Mythics",
			false,
			"Mythic trophies show as ??? everywhere, so nobody watching your stream is spoiled. Enabled: the ones you have " +
			"earned show their name and how to earn them. The others stay secret, and a shared picture never names one."
		);

		LobbyName = config.Bind(
			"Community",
			"Lobby Name",
			"ATH Community Medal Hunt",
			"The name of the lobby a Community Medal Hunt opens, with the rule code behind it. A hunt in a lobby you " +
			"already host keeps its name."
		);

		DebugWhispers = config.Bind(
			"Community",
			"Debug Whispers",
			false,
			"The host gets a copy of every private message the hunt sends to a player, marked [Debug]."
		);

		LogLevel = config.Bind(
			"Developer",
			"Log Level",
			AthLogLevel.Info,
			"How much ATH writes into the BepInEx log: the level you pick and everything worse. Info is what ATH does. " +
			"Debug adds the small details, like every key pressed: in Player.log always, in LogOutput.log only if BepInEx.cfg " +
			"allows Debug there. Fatal is only what ends a hunt."
		);

		GraphQlUrl = config.Bind(
			"Backend",
			"GraphQL URL",
			"https://graphql.zeepki.st/",
			"Where ATH asks GTR for levels and records. Only change it if you know what you are doing."
		);

		GtrUrl = config.Bind(
			"Backend",
			"GTR URL",
			"https://backend.zeepki.st/",
			"Where the GTR mod uploads records. ATH only checks it is up, since a hunt is worth little if the times are " +
			"not being recorded. Only change it if you know what you are doing."
		);

		TakeOverOldSettings(config);
		config.Save();
		config.SaveOnConfigSet = true;
		config.SettingChanged += OnSettingChanged;
		LogChanged(config);
	}

	public ConfigEntry<bool> Enabled { get; }

	public ConfigEntry<AutoskipMode> Autoskip { get; }

	public ConfigEntry<bool> Autorespawn { get; }

	public ConfigEntry<bool> ShowTutorial { get; }

	public ConfigEntry<PauseMenuButtonMode> PauseMenuButton { get; }

	public ConfigEntry<bool> PauseMenuHuntButtons { get; }

	/// <summary>The switch over every ATH sound.</summary>
	public ConfigEntry<bool> Sounds { get; }

	public ConfigEntry<int> SoundVolume { get; }

	/// <summary>Every sound's own settings, in the order the settings show them.</summary>
	public IReadOnlyList<SoundSetting> SoundSettings { get; }

	public ConfigEntry<bool> Autostart { get; }

	public ConfigEntry<int> AutostartSeconds { get; }

	public ConfigEntry<bool> ShowPlayMenuButton { get; }

	public ConfigEntry<TrophyAnimation> TrophyAnimation { get; }

	public ConfigEntry<bool> RecapSkip { get; }

	public ConfigEntry<bool> RecapNextTier { get; }

	public ConfigEntry<KeyCode> AthMenuKey { get; }

	public ConfigEntry<KeyCode> HudEditorKey { get; }

	public ConfigEntry<KeyCode> HideUiKey { get; }

	public ConfigEntry<KeyCode> PauseKey { get; }

	public ConfigEntry<KeyCode> SkipKey { get; }

	public ConfigEntry<KeyCode> BrokenKey { get; }

	public ConfigEntry<KeyCode> RestartKey { get; }

	public ConfigEntry<KeyCode> StopKey { get; }

	public ConfigEntry<KeyCode> AutoskipKey { get; }

	public ConfigEntry<KeyCode> AutorespawnKey { get; }

	public ConfigEntry<string> CasualPlaylist { get; }

	public ConfigEntry<bool> OverhaulWelcomeShown { get; }

	public ConfigEntry<bool> SavePlaylistOnRunEnd { get; }

	public ConfigEntry<bool> SaveSharedPictures { get; }

	public ConfigEntry<AthLogLevel> LogLevel { get; }

	public ConfigEntry<string> GraphQlUrl { get; }

	public ConfigEntry<string> GtrUrl { get; }

	public ConfigEntry<bool> StartLights { get; }

	public ConfigEntry<bool> StartAttempt { get; }

	public ConfigEntry<bool> StartLevel { get; }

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

	public ConfigEntry<bool> ShowLevelCardAttempts { get; }

	public ConfigEntry<MedalLabelMode> MedalLabels { get; }

	public ConfigEntry<MedalColorMode> MedalColors { get; }

	public ConfigEntry<MedalTimeMode> MedalTimes { get; }

	public ConfigEntry<MirrorMode> LevelCardMirrorHorizontal { get; }

	public ConfigEntry<MirrorMode> LevelCardMirrorVertical { get; }

	public ConfigEntry<MirrorMode> MedalsMirrorHorizontal { get; }

	public ConfigEntry<MirrorMode> MedalsMirrorVertical { get; }

	public ConfigEntry<MirrorMode> SplitsMirrorHorizontal { get; }

	public ConfigEntry<MirrorMode> SplitsMirrorVertical { get; }

	public ConfigEntry<int> RunBarScale { get; }

	public ConfigEntry<int> RunBarFont { get; }

	public ConfigEntry<bool> ThemeOverride { get; }

	public ConfigEntry<ZeepStyle> Theme { get; }

	public HudWindow RunBarWindow { get; }

	public HudWindow LevelCardWindow { get; }

	public HudWindow FinishPanelWindow { get; }

	public ConfigEntry<MirrorMode> RunBarMirrorHorizontal { get; }

	public ConfigEntry<MirrorMode> RunBarMirrorVertical { get; }

	public HudWindow MedalsWindow { get; }

	public HudWindow SplitsWindow { get; }

	public ConfigEntry<int> StopwatchScale { get; }

	public ConfigEntry<int> StopwatchFont { get; }

	public ConfigEntry<int> StopwatchWidth { get; }

	public ConfigEntry<int> StopwatchHeight { get; }

	public ConfigEntry<int> StopwatchOffsetX { get; }

	public ConfigEntry<int> StopwatchOffsetY { get; }

	public ConfigEntry<bool> ShowStopwatch { get; }

	public ConfigEntry<bool> ShowFinishPanel { get; }

	public ConfigEntry<FinishFormat> FinishFormat { get; }

	public ConfigEntry<bool> ShowFinishBest { get; }

	public ConfigEntry<bool> ShowRunBar { get; }

	public ConfigEntry<bool> ShowRunBarCode { get; }

	public ConfigEntry<bool> ShowLevelCard { get; }

	public ConfigEntry<bool> ShowLevelCardMedals { get; }

	public ConfigEntry<bool> ShortRankingMedalNames { get; }

	public ConfigEntry<bool> ShowTeamPanel { get; }

	public HudWindow TeamPanelWindow { get; }

	public ConfigEntry<bool> ShowDuelProgress { get; }

	public ConfigEntry<DuelLayout> DuelProgressLayout { get; }

	public HudWindow DuelProgressWindow { get; }

	public ConfigEntry<bool> ShowGameLevelName { get; }

	public ConfigEntry<LobbyKind> HuntLobby { get; }

	public ConfigEntry<bool> EnableVoteSkip { get; }

	public ConfigEntry<int> SmallLobbyVotes { get; }

	public ConfigEntry<int> BigLobbyVotes { get; }

	public ConfigEntry<int> BigLobbyPlayers { get; }

	public ConfigEntry<bool> ShowHuntChat { get; }

	public ConfigEntry<bool> ShowDisabledSettings { get; }

	public ConfigEntry<bool> RevealMythics { get; }

	public ConfigEntry<string> LobbyName { get; }

	public ConfigEntry<bool> DebugWhispers { get; }

	/// <summary>Goes on to Autoskip's next option, and from the last one back to the first.</summary>
	public void NextAutoskip()
	{
		Autoskip.Value = Autoskip.Value switch
		{
			AutoskipMode.OnRespawn => AutoskipMode.OnSuccess,
			AutoskipMode.OnSuccess => AutoskipMode.Disabled,
			_ => AutoskipMode.OnRespawn,
		};
	}

	public SoundSetting Sound(AthSound sound)
	{
		return _sounds[sound];
	}

	/// <summary><paramref name="left" /> is what the element still shows while it is compact.</summary>
	private static ConfigEntry<DrivingMode> BindDriving(ConfigFile config, string name, DrivingMode mode, string left)
	{
		return config.Bind(
			"HUD",
			$"{name} While Driving",
			mode,
			$"What the {name} does while you drive. Compact: it is only {left}. Hide: it is gone. Everything comes back when you " +
			"respawn or reach the finish."
		);
	}

	/// <summary>Whether a window reads as its mirror image along one axis; Auto follows its place.</summary>
	private static ConfigEntry<MirrorMode> BindMirror(
		ConfigFile config,
		string name,
		string axis,
		string mirrored,
		MirrorMode mode = MirrorMode.Auto
	)
	{
		string auto = axis == "Horizontal" ? "on the left side of the screen" : "at the bottom of the screen";

		return config.Bind(
			"HUD",
			$"{name} Mirror {axis}",
			mode,
			$"The {name} as its mirror image: {mirrored}. Auto: mirrored while it stands {auto}."
		);
	}

	private static ConfigEntry<int> BindOffset(ConfigFile config, string name, string axis, string more)
	{
		return config.Bind(
			"HUD",
			$"{name} Offset {axis}",
			0,
			new ConfigDescription(
				$"Moves the {name} from its place, in pixels. More is further {more}.",
				new AcceptableValueRange<int>(-MaxOffset, MaxOffset)
			)
		);
	}

	private static ConfigEntry<int> BindOpacity(ConfigFile config, string name, int percent)
	{
		return config.Bind(
			"HUD",
			$"{name} Opacity",
			percent,
			new ConfigDescription(
				$"How solid the {name}'s background is, in percent: 100 hides the race behind it, 0 leaves only the text.",
				new AcceptableValueRange<int>(0, 100)
			)
		);
	}

	/// <summary>
	///     A HUD element's settings, under its name: its place, by default <paramref name="shape" />, <paramref name="row" /> and
	///     <paramref name="column" />, its offsets, its Scale and Font, its Width and Height and its Opacity.
	/// </summary>
	private static HudWindow BindWindow(
		ConfigFile config,
		string name,
		HudLayout shape,
		HudVertical row,
		HudHorizontal column,
		ConfigEntry<DrivingMode> driving
	)
	{
		ConfigEntry<HudLayout> layout = config.Bind(
			"HUD",
			$"{name} Place",
			shape,
			$"Which way the {name} lines up. Corner: in the corner, windows there one under the other. Horizontal: " +
			"along the top or bottom edge, beside what is in the corner. Vertical: down the side, past what is in the " +
			"corner."
		);
		ConfigEntry<int> priority = config.Bind(
			"HUD",
			$"{name} Priority",
			3,
			new ConfigDescription(
				$"Where the {name} goes among the windows in the same place: 1 first, 5 last. Equal " +
				"ones go in the order Level Card, Medals, Splits, Team Panel, Duel Progress. A " +
				"right click on the place steps it.",
				new AcceptableValueRange<int>(HudWindow.TopPriority, HudWindow.LowestPriority)
			)
		);
		ConfigEntry<HudVertical> vertical = config.Bind(
			"HUD",
			$"{name} Vertical",
			row,
			$"Where the {name} sits between the top and the bottom."
		);
		ConfigEntry<HudHorizontal> horizontal = config.Bind(
			"HUD",
			$"{name} Horizontal",
			column,
			$"Where the {name} sits between the left and the right."
		);

		return new HudWindow(name)
		{
			Layout = layout,
			Vertical = vertical,
			Horizontal = horizontal,
			OffsetX = BindOffset(config, name, "X", "right"),
			OffsetY = BindOffset(config, name, "Y", "down"),
			Scale = SizeSetting(config, $"{name} Scale", $"How big the whole {name} is, its text included"),
			Font = SizeSetting(config, $"{name} Font", $"How big the {name}'s text is, its rows keeping their size"),
			Opacity = BindOpacity(config, name, _windowOpacity),
			WhileDriving = driving,
			Priority = priority,
			Width = StretchSetting(config, $"{name} Width", $"How wide the {name} is, its text keeping its size"),
			Height = StretchSetting(config, $"{name} Height", $"How tall the {name} is, its text keeping its size"),
		};
	}

	/// <summary>The settings that are not at their default, for whoever reads the log.</summary>
	private static void LogChanged(ConfigFile config)
	{
		List<string> changed = config.Select(entry => entry.Value)
			.Where(setting => !Equals(setting.BoxedValue, setting.DefaultValue))
			.Select(Named)
			.ToList();

		Logger.LogInfo($"PluginConfig: {changed.Count} changed settings: {string.Join(", ", changed)}.");
	}

	private static string Named(ConfigEntryBase setting)
	{
		return $"{setting.Definition.Section}/{setting.Definition.Key} = {setting.BoxedValue}";
	}

	/// <summary>A slider changes its setting with every step, so this is a small detail.</summary>
	private static void OnSettingChanged(object sender, SettingChangedEventArgs change)
	{
		Logger.LogDebug($"PluginConfig: {Named(change.ChangedSetting)}.");
	}

	/// <summary>A setting saved while the hunt was still called a run keeps its value under its new name.</summary>
	private static void RenameOldKeys(ConfigFile config)
	{
		if (!File.Exists(config.ConfigFilePath))
		{
			return;
		}

		string saved = File.ReadAllText(config.ConfigFilePath);
		string renamed = _oldKey.Replace(saved, "Hunt");

		if (renamed == saved)
		{
			return;
		}

		File.WriteAllText(config.ConfigFilePath, renamed);
		config.Reload();
		Logger.LogInfo("PluginConfig: Settings with Run in their name are called Hunt now, their values kept.");
	}

	/// <summary>A HUD element's Scale or Font, in percent of its own size.</summary>
	private static ConfigEntry<int> SizeSetting(ConfigFile config, string key, string what)
	{
		return config.Bind(
			"HUD",
			key,
			100,
			new ConfigDescription($"{what}, in percent.", new AcceptableValueRange<int>(MinSizePercent, MaxSizePercent))
		);
	}

	/// <summary>Every sound in the order a hunt plays them, with what it has to say and when it plays.</summary>
	private static List<SoundSetting> SoundCatalog(ConfigFile config)
	{
		return
		[
			new SoundSetting(
				config,
				AthSound.StartLights,
				"MISC",
				"START OF AN ATTEMPT",
				"Start Lights",
				"The start countdown of every attempt: beep, beep, a step higher on go."
			) { Name = "Start Beep" },
			new SoundSetting(
				config,
				AthSound.MedalTight,
				"WARNING",
				"WHILE DRIVING",
				"Medal Tight",
				"The medal is getting tight on this attempt: two short pips, like a radar beeper."
			),
			new SoundSetting(
				config,
				AthSound.MedalAlert,
				"ALARMING",
				"WHILE DRIVING",
				"Medal Alert",
				"The medal you chase is about to be gone on this attempt: four quick high pips."
			),
			new SoundSetting(
				config,
				AthSound.MedalMissed,
				"ALARMING",
				"WHILE DRIVING",
				"Medal Missed",
				"The medal is gone on this attempt: two longer pips stepping down."
			),
			new SoundSetting(
				config,
				AthSound.GoldCollected,
				"SUCCESS",
				"MEDAL TAKEN",
				"Gold Collected",
				"You take the medal of the Consolation Skip, gold in an Author Time Hunt: a short rolled chord."
			) { Name = "Consolation Medal (e.g. Gold)" },
			new SoundSetting(
				config,
				AthSound.AuthorCollected,
				"SUCCESS",
				"MEDAL TAKEN",
				"Author Time Collected",
				"You take the medal you hunt, the author time in an Author Time Hunt: a chord rolled up an octave."
			) { Name = "Target Medal (e.g. AT)" },
			new SoundSetting(
				config,
				AthSound.FreeSkip,
				"SUCCESS",
				"SKIPPING A LEVEL",
				"Free Skip",
				"A skip that costs nothing - a Consolation Skip, a free skip, or with no clock: three quick light " +
				"notes up."
			),
			new SoundSetting(
				config,
				AthSound.TargetSkip,
				"SUCCESS",
				"SKIPPING A LEVEL",
				"Target Skip",
				"Moving on from a level whose target you took, by Skip or by Autoskip: a quick bright run up to the " +
				"octave."
			),
			new SoundSetting(
				config,
				AthSound.PenaltySkip,
				"WARNING",
				"SKIPPING A LEVEL",
				"Penalty Skip",
				"A skip that costs time: the game's own crash \"Blargh\"."
			),
			new SoundSetting(
				config,
				AthSound.CriticalSkip,
				"ALARMING",
				"SKIPPING A LEVEL",
				"Critical Skip",
				"A skip while the next penalty ends the hunt, so the hunt is lost: a sad trombone."
			),
			new SoundSetting(
				config,
				AthSound.HalfTime,
				"INFO",
				"HUNT CLOCK",
				"Half Time",
				"The hunt clock drops to half its start time, once per hunt: two calm notes up."
			),
			new SoundSetting(
				config,
				AthSound.LowTime,
				"INFO",
				"HUNT CLOCK",
				"Low Time",
				"The clock turns yellow, one more penalty and the next one ends the hunt: two soft notes down."
			),
			new SoundSetting(
				config,
				AthSound.TimeRunningLow,
				"WARNING",
				"HUNT CLOCK",
				"Time Running Low",
				"The next penalty skip would end the hunt: three urgent notes down."
			),
			new SoundSetting(
				config,
				AthSound.FinalAttempt,
				"WARNING",
				"HUNT CLOCK",
				"Final Attempt",
				"The last attempt a level gives is about to start, if it gives more than one: two small notes down."
			),
			new SoundSetting(
				config,
				AthSound.ClockClick,
				"MISC",
				"HUNT CLOCK",
				"Clock Click",
				"The hunt's clock starts, pauses or stops: the button of a stopwatch, pressed a different way for each."
			),
			new SoundSetting(
				config,
				AthSound.LastMinute,
				"ALARMING",
				"HUNT CLOCK",
				"Last Minute",
				"The hunt clock's last minute: an analog clock ticking every quarter second, louder on each whole " +
				"second, very quiet at first and louder the closer it gets to zero."
			),
			new SoundSetting(
				config,
				AthSound.LastTenSeconds,
				"ALARMING",
				"HUNT CLOCK",
				"Last 10 Seconds",
				"Each of the hunt clock's last ten seconds, in a Community Hunt too: the countdown beep."
			),
			new SoundSetting(
				config,
				AthSound.Overtime,
				"INFO",
				"HUNT CLOCK",
				"Overtime",
				"The clock runs out mid-attempt and overtime starts: a low gong with two slow, dark war horns."
			),
			new SoundSetting(
				config,
				AthSound.Heartbeat,
				"ALARMING",
				"HUNT CLOCK",
				"Overtime Heartbeat",
				"A heart beats through overtime, faster and louder the less of it is left."
			),
			new SoundSetting(
				config,
				AthSound.SnipeStart,
				"ALARMING",
				"MULTIPLAYER",
				"Snipe Start",
				"Someone else is the first with the medal in a Community Hunt, and the snipe window opens: a " +
				"war horn echoing far away, over a deep ship horn."
			),
			new SoundSetting(
				config,
				AthSound.SnipeTick,
				"MISC",
				"MULTIPLAYER",
				"Snipe Tick",
				"Each of the last ten seconds of a Community Hunt's snipe window: a soft tick."
			),
			new SoundSetting(
				config,
				AthSound.VoteCast,
				"INFO",
				"MULTIPLAYER",
				"Vote Cast",
				"Someone votes to skip the level in a multiplayer hunt: one short tap."
			),
			new SoundSetting(
				config,
				AthSound.VotePassed,
				"INFO",
				"MULTIPLAYER",
				"Vote Passed",
				"The lobby voted the level away in a multiplayer hunt: two taps and a ringing note up."
			),
			new SoundSetting(
				config,
				AthSound.RivalMedal,
				"WARNING",
				"DUEL",
				"Opponent Medal",
				"Your opponent in a duel takes a medal: a quick step up and a longer one back down."
			),
			new SoundSetting(
				config,
				AthSound.RivalMatchPoint,
				"ALARMING",
				"DUEL",
				"Opponent Last Medal",
				"Your opponent in a duel needs only one more medal to win: two notes knocking three times."
			),
			new SoundSetting(
				config,
				AthSound.RivalOut,
				"SUCCESS",
				"DUEL",
				"Opponent Out",
				"Your opponent in a duel has no lives left: four light notes up."
			),
			new SoundSetting(
				config,
				AthSound.SummaryTick,
				"MISC",
				"LEVEL SUMMARY",
				"Summary Tick",
				"The clock counting on the Level Summary: quick soft ticks."
			),
			new SoundSetting(
				config,
				AthSound.SummaryChime,
				"SUCCESS",
				"LEVEL SUMMARY",
				"Summary Chime",
				"A medal counted in on the Level Summary: two high bell notes."
			),
			new SoundSetting(
				config,
				AthSound.SummaryStamp,
				"MISC",
				"LEVEL SUMMARY",
				"Summary Stamp",
				"The stamp with how the level ended lands on the Level Summary: a short dull thud, like a drum."
			),
			new SoundSetting(
				config,
				AthSound.RunOver,
				"MISC",
				"HUNT RECAP",
				"Hunt Over",
				"The whole hunt is over: the game's own gift jingle."
			),
			new SoundSetting(
				config,
				AthSound.PersonalBest,
				"SUCCESS",
				"HUNT RECAP",
				"New PB",
				"The NEW PB stamp lands on the recap: the stamp's thud over a timpani, then a bell ring and a sparkle of " +
				"high notes running up."
			),
			new SoundSetting(
				config,
				AthSound.RecapAward,
				"SUCCESS",
				"HUNT RECAP",
				"Recap Award",
				"Each trophy as it comes in the recap: a cling, a step higher every time."
			),
			new SoundSetting(
				config,
				AthSound.CommonReveal,
				"SUCCESS",
				"HUNT RECAP",
				"Common Reveal",
				"The Common trophies come up in the recap: two soft bell notes."
			),
			new SoundSetting(
				config,
				AthSound.UncommonReveal,
				"SUCCESS",
				"HUNT RECAP",
				"Uncommon Reveal",
				"The Uncommon trophies come up in the recap: three quick bright notes up."
			),
			new SoundSetting(
				config,
				AthSound.RareReveal,
				"SUCCESS",
				"HUNT RECAP",
				"Rare Reveal",
				"The Rare trophies come up in the recap: a sparkling run of bells up two octaves."
			),
			new SoundSetting(
				config,
				AthSound.EpicReveal,
				"SUCCESS",
				"HUNT RECAP",
				"Epic Reveal",
				"The Epic trophies come up in the recap: three big chords climbing to the top, with a sparkle."
			),
			new SoundSetting(
				config,
				AthSound.LegendaryReveal,
				"SUCCESS",
				"HUNT RECAP",
				"Legendary Reveal",
				"The Legendary trophies come up in the recap: a trumpet fanfare over timpani, a roll and a cymbal " +
				"crash, the game's own kazoos quietly behind it."
			),
			new SoundSetting(
				config,
				AthSound.MythicReveal,
				"SUCCESS",
				"HUNT RECAP",
				"Mythic Reveal",
				"A Mythic tier comes up in the recap: the opening of Strauss' \"Also sprach Zarathustra\" - an organ, the " +
				"trumpet climbing, chords turning major and minor, timpani left and right - for half a minute."
			),
			new SoundSetting(
				config,
				AthSound.Question,
				"INFO",
				"MENUS",
				"Question",
				"ATH asks something: what to do with your hunt, or whether to close the recap. Three soft notes that end " +
				"open, like a question."
			),
			new SoundSetting(
				config,
				AthSound.MenuHover,
				"MISC",
				"MENUS",
				"Menu Hover",
				"The pointer or the controller reaches a button in ATH's menus: the game's own hover. The game's own " +
				"menu sound setting turns it off too."
			),
			new SoundSetting(
				config,
				AthSound.MenuClick,
				"MISC",
				"MENUS",
				"Menu Click",
				"A button in ATH's menus is pressed: the game's own click. The game's own menu sound setting turns it " +
				"off too."
			),
			new SoundSetting(
				config,
				AthSound.InvalidCode,
				"MISC",
				"MENUS",
				"Invalid Code",
				"Paste Code found no rule code on the clipboard: the game's own crash \"Blargh\"."
			),
		];
	}

	/// <summary>How far a HUD element is stretched along one axis only, in percent of its own size.</summary>
	private static ConfigEntry<int> StretchSetting(ConfigFile config, string key, string what)
	{
		return config.Bind(
			"HUD",
			key,
			100,
			new ConfigDescription($"{what}, in percent.", new AcceptableValueRange<int>(MinStretchPercent, MaxSizePercent))
		);
	}

	/// <summary>Reads a setting that is gone and takes it out of the file. <paramref name="missing" /> when it is not there.</summary>
	private static T TakeOld<T>(ConfigFile config, string section, string key, T missing)
	{
		ConfigEntry<T> old = config.Bind(section, key, missing);
		T value = old.Value;

		config.Remove(old.Definition);

		return value;
	}

	/// <summary>The switch Compact While Driving became the choice While Driving. Without the switch in the file nothing changes.</summary>
	private static void TakeOverCompact(ConfigFile config, HudWindow window)
	{
		bool now = window.WhileDriving.Value == DrivingMode.Compact;
		bool before = TakeOld(config, "HUD", $"{window.Name} Compact While Driving", now);

		if (before == now)
		{
			return;
		}

		window.WhileDriving.Value = before ? DrivingMode.Compact : DrivingMode.DoNothing;
	}

	/// <summary>
	///     The layouts Auto, Full and Compact of the Level Card and the Medals became While Driving. What was always Compact
	///     has the parts it left out turned off instead.
	/// </summary>
	private void TakeOverLayouts(ConfigFile config)
	{
		string card = TakeOld(config, "HUD", "Level Card Layout", _autoLayout);
		string medals = TakeOld(config, "HUD", "Medals Layout", _autoLayout);

		if (card != _autoLayout)
		{
			LevelCardWindow.WhileDriving.Value = DrivingMode.DoNothing;
		}

		if (card == _compactLayout)
		{
			ShowLevelCardThumbnail.Value = false;
			ShowLevelCardAttempts.Value = false;
		}

		if (medals == _compactLayout && MedalTimes.Value == MedalTimeMode.TimeAndDelta)
		{
			MedalTimes.Value = MedalTimeMode.Time;
		}
	}

	/// <summary>What was turned off in the switches of 3.0.1 stays off in the settings that replaced them.</summary>
	private void TakeOverOldSettings(ConfigFile config)
	{
		if (!TakeOld(config, "General", "Quick Reset", true))
		{
			Autoskip.Value = AutoskipMode.Disabled;
		}

		if (TakeOld(config, "Developer", "Debug Logs", false))
		{
			LogLevel.Value = AthLogLevel.Debug;
		}

		HudWindow[] windows = [RunBarWindow, LevelCardWindow, MedalsWindow, SplitsWindow, TeamPanelWindow, DuelProgressWindow];

		foreach (HudWindow window in windows)
		{
			TakeOverCompact(config, window);
		}

		TakeOverLayouts(config);
	}
}
