using BepInEx.Configuration;

namespace AuthorTimeHunting.UI.Hud;

/// <summary>One sound's two settings: whether it plays, and how loud it is against the master volume.</summary>
public class SoundSetting
{
	private const string _section = "Sound";

	public SoundSetting(ConfigFile config, AthSound sound, string category, string name, string description)
	{
		Sound = sound;
		Category = category;
		Name = name;
		Description = description;
		Enabled = config.Bind(_section, $"{name} Enabled", true, $"Plays this sound. {description}");
		Volume = config.Bind(_section, $"{name} Volume", 100,
			new ConfigDescription($"How loud this sound is, in percent of the master volume. {description}",
				new AcceptableValueRange<int>(0, 100)));
	}

	public AthSound Sound { get; }

	/// <summary>What the sound has to say, as the settings group it: alarming, warning, info, success or misc.</summary>
	public string Category { get; }

	public string Name { get; }

	/// <summary>When it plays and how it sounds.</summary>
	public string Description { get; }

	public ConfigEntry<bool> Enabled { get; }

	public ConfigEntry<int> Volume { get; }

	/// <summary>How loud it plays against the master volume, with <paramref name="switched" /> 0 while it is off.</summary>
	public float Share(bool switched)
	{
		if (switched && !Enabled.Value)
		{
			return 0f;
		}

		return Volume.Value / 100f;
	}
}
