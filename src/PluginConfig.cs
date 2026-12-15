using BepInEx.Configuration;

namespace AuthorTimeHunting;

/// <summary>The plugin's BepInEx config entries.</summary>
public class PluginConfig
{
	public PluginConfig(ConfigFile config)
	{
		Enabled = config.Bind("General", "Enabled", true,
			"Turned off, ATH leaves the game alone: no button, no menu, no hooks, until it is turned on again.");

		Sounds = config.Bind("Sound", "Sounds", true, "Plays the start lights and the medal sounds.");

		SoundVolume = config.Bind("Sound", "Volume", 100,
			new ConfigDescription("How loud ATH's sounds are, in percent of the game's own gameplay volume.",
				new AcceptableValueRange<int>(0, 100)));

		SavePlaylistOnRunEnd = config.Bind("Misc", "Save Playlist on Run End", false,
			"Literally what it says. what did you expect");

		StartLights = config.Bind("Race Timer", "Start Lights", true,
			"Replaces the running time with three lights during the start countdown.");

		StartLightPitch = config.Bind("Race Timer", "Start Light Pitch", -12,
			new ConfigDescription("Moves the start lights' chord up or down, in semitones.",
				new AcceptableValueRange<int>(-12, 12)));

		StartLightGoStep = config.Bind("Race Timer", "Start Light Go Step", 7,
			new ConfigDescription("How far above the red and amber chord the green one is, in semitones. "
			                      + "7 is a fifth, 12 an octave.", new AcceptableValueRange<int>(0, 24)));

		Splits = config.Bind("Race Timer", "Checkpoint Splits", true,
			"Lists every checkpoint of the level down the left of the screen, with the gap to your best run "
			+ "on it, instead of the one-second popup the game shows.");

		LeaderboardMedals = config.Bind("Race Timer", "Medals in the Leaderboard", true,
			"Adds the author and gold times to the small in-race leaderboard as if they were two more players, "
			+ "with the gap to your own time instead of theirs.");

		GraphQlUrl = config.Bind("Backend", "GraphQL URL", "https://graphql.zeepki.st/",
			"GraphQL endpoint used for level queries.");

		GtrUrl = config.Bind("Backend", "GTR URL", "https://backend.zeepki.st/",
			"GTR backend, checked by the status window. ATH does not call it - it is here because a hunt is "
			+ "worth little if the times are not being recorded.");
	}

	public ConfigEntry<bool> Enabled { get; }

	public ConfigEntry<bool> Sounds { get; }

	public ConfigEntry<int> SoundVolume { get; }

	public ConfigEntry<bool> SavePlaylistOnRunEnd { get; }

	public ConfigEntry<string> GraphQlUrl { get; }

	public ConfigEntry<string> GtrUrl { get; }

	public ConfigEntry<bool> StartLights { get; }

	public ConfigEntry<int> StartLightPitch { get; }

	public ConfigEntry<int> StartLightGoStep { get; }

	public ConfigEntry<bool> Splits { get; }

	public ConfigEntry<bool> LeaderboardMedals { get; }
}
