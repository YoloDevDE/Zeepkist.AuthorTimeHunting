using BepInEx.Configuration;

namespace AuthorTimeHunting.Sound;

/// <summary>One sound's two settings: whether it plays, and how loud it is against the master volume.</summary>
public class SoundSetting
{
	private const string _section = "Sound";

	public SoundSetting(ConfigFile config, AthSound sound, string category, string name, string description)
	{
		Sound = sound;
		Category = category;
		Name = name;
		Enabled = config.Bind(_section, $"{name} Enabled", true, $"Plays this sound. {description}");
		Volume = config.Bind(_section, $"{name} Volume", 100,
			new ConfigDescription($"{description} The volume is in percent of the master volume.",
				new AcceptableValueRange<int>(0, 100)));
	}

	public AthSound Sound { get; }

	/// <summary>What the sound has to say, as the settings group it: alarming, warning, info, success or misc.</summary>
	public string Category { get; }

	public string Name { get; }

	public ConfigEntry<bool> Enabled { get; }

	public ConfigEntry<int> Volume { get; }

	/// <summary>How loud it plays against the master volume, from 0 to 1.</summary>
	public float Share => Volume.Value / 100f;
}
