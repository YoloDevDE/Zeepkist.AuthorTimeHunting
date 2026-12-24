using AuthorTimeHunting.UI.Toolkit;
using BepInEx.Configuration;

namespace AuthorTimeHunting;

/// <summary>The plugin's BepInEx config entries.</summary>
public class PluginConfig
{
	public PluginConfig(ConfigFile config)
	{
		Enabled = config.Bind("General", "Enabled", true,
			"Turned off, ATH leaves the game alone: no button, no menu, no hooks, until it is turned on again.");

		QuickReset = config.Bind("General", "Quick Reset", true,
			"After an author time, respawning plays the next level - unless you pick Grind This Level in the race "
			+ "results. Turned off, a respawn only respawns and ATH Skip in the pause menu moves on.");

		SkipTutorial = config.Bind("General", "Skip Tutorial", false,
			"The start window opens on its overview, not on the first page of the tutorial.");

		Sounds = config.Bind("Sound", "Sounds", true, "Plays the start lights and the medal sounds.");

		SoundVolume = config.Bind("Sound", "Volume", 100,
			new ConfigDescription("How loud ATH's sounds are, in percent of the game's own gameplay volume.",
				new AcceptableValueRange<int>(0, 100)));

		CasualPlaylist = config.Bind("Casual", "Playlist", "",
			"The saved playlist a Casual hunt drives, by its file name. Picked on the ATH Menu's Play page.");

		SavePlaylistOnRunEnd = config.Bind("Misc", "Save Playlist on Run End", false,
			"Literally what it says. what did you expect");

		StartLights = config.Bind("Race Timer", "Start Lights", true,
			"Replaces the running time with three lights during the start countdown.");

		StartLightPitch = config.Bind("Race Timer", "Start Light Pitch", -12,
			new ConfigDescription("Moves the start lights' beep up or down, in semitones.",
				new AcceptableValueRange<int>(-12, 12)));

		StartLightGoStep = config.Bind("Race Timer", "Start Light Go Step", 7,
			new ConfigDescription("How far above the red and amber beep the green beep is, in semitones. "
			                      + "7 is a fifth, 12 an octave.", new AcceptableValueRange<int>(0, 24)));

		Splits = config.Bind("Race Timer", "Checkpoint Splits", true,
			"Lists every checkpoint of the level down the left of the screen, with the gap to your best run "
			+ "on it, instead of the one-second popup the game shows.");

		LeaderboardMedals = config.Bind("Race Timer", "Medals in the Leaderboard", true,
			"Adds the author and gold times to the small in-race leaderboard as if they were two more players, "
			+ "with the gap to your own time instead of theirs.");

		RunBarLayout = config.Bind("HUD", "Run Bar Layout", UI.Toolkit.RunBarLayout.Horizontal,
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
				new AcceptableValueRange<int>(-500, 500)));

		RunBarOffsetY = config.Bind("HUD", "Run Bar Offset Y", 0,
			new ConfigDescription("Moves the Run Bar from its place, in pixels. More is further down.",
				new AcceptableValueRange<int>(-500, 500)));

		RunBarOpacity = config.Bind("HUD", "Run Bar Opacity", 100,
			new ConfigDescription("How solid the Run Bar's background is, in percent. The text stays as it is.",
				new AcceptableValueRange<int>(0, 100)));

		LevelCardOpacity = config.Bind("HUD", "Level Card Opacity", 100,
			new ConfigDescription("How solid the Level Card's background is, in percent. The text stays as it is.",
				new AcceptableValueRange<int>(0, 100)));

		CountManualLevels = config.Bind("Community", "Count Manual Levels", true,
			"A level the host adds to the playlist and skips to by hand joins the Community Medal Hunt like a random "
			+ "level. Off: the hunt moves the lobby on to its own next level.");

		HideServerMessage = config.Bind("Community", "Hide Server Message", true,
			"Hides a Community Medal Hunt's server message while ATH draws the hunt itself.");

		LiveTimes = config.Bind("Community", "Live Times", false,
			"The Team Panel shows the running time of every player driving right now.");

		LobbyName = config.Bind("Community", "Lobby Name", "ATH Community Medal Hunt",
			"The name of the lobby a Community Medal Hunt opens. A hunt in a lobby you already host keeps its name.");

		DebugWhispers = config.Bind("Community", "Debug Whispers", false,
			"The host gets a copy of every private message the hunt sends to a player, marked [Debug].");

		GraphQlUrl = config.Bind("Backend", "GraphQL URL", "https://graphql.zeepki.st/",
			"GraphQL endpoint used for level queries.");

		GtrUrl = config.Bind("Backend", "GTR URL", "https://backend.zeepki.st/",
			"GTR backend, checked by the status window. ATH does not call it - it is here because a hunt is "
			+ "worth little if the times are not being recorded.");
	}

	public ConfigEntry<bool> Enabled { get; }

	public ConfigEntry<bool> QuickReset { get; }

	public ConfigEntry<bool> SkipTutorial { get; }

	public ConfigEntry<bool> Sounds { get; }

	public ConfigEntry<int> SoundVolume { get; }

	public ConfigEntry<string> CasualPlaylist { get; }

	public ConfigEntry<bool> SavePlaylistOnRunEnd { get; }

	public ConfigEntry<string> GraphQlUrl { get; }

	public ConfigEntry<string> GtrUrl { get; }

	public ConfigEntry<bool> StartLights { get; }

	public ConfigEntry<int> StartLightPitch { get; }

	public ConfigEntry<int> StartLightGoStep { get; }

	public ConfigEntry<bool> Splits { get; }

	public ConfigEntry<bool> LeaderboardMedals { get; }

	public ConfigEntry<RunBarLayout> RunBarLayout { get; }

	public ConfigEntry<HudVertical> RunBarVertical { get; }

	public ConfigEntry<HudHorizontal> RunBarHorizontal { get; }

	public ConfigEntry<int> RunBarOffsetX { get; }

	public ConfigEntry<int> RunBarOffsetY { get; }

	public ConfigEntry<int> RunBarOpacity { get; }

	public ConfigEntry<int> LevelCardOpacity { get; }

	public ConfigEntry<bool> CountManualLevels { get; }

	public ConfigEntry<bool> HideServerMessage { get; }

	public ConfigEntry<bool> LiveTimes { get; }

	public ConfigEntry<string> LobbyName { get; }

	public ConfigEntry<bool> DebugWhispers { get; }
}
