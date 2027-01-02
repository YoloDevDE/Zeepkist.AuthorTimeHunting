using System.Collections.Generic;
using System.Linq;
using AuthorTimeHunting.QuickEdit;
using BepInEx.Configuration;

namespace AuthorTimeHunting.Developer;

/// <summary>
///     The player's settings during the Screenshot Tour, which changes them as it likes: nothing is written to the disk
///     meanwhile, and its end puts every one of them back.
/// </summary>
public class ScreenshotSettings
{
	private Dictionary<ConfigEntryBase, object> _kept = new();

	private bool _saves;

	private static PluginConfig Config => Plugin.Instance.MyConfig;

	private static ConfigFile File => Config.RunBarOpacity.ConfigFile;

	public void Keep()
	{
		_saves = File.SaveOnConfigSet;
		File.SaveOnConfigSet = false;
		_kept = File.ToDictionary(setting => setting.Value, setting => setting.Value.BoxedValue);
	}

	/// <summary>Nothing of the race shines through the HUD.</summary>
	public void MakeSolid()
	{
		HudWindow[] windows =
		[
			Config.RunBarWindow, Config.LevelCardWindow, Config.MedalsWindow, Config.SplitsWindow, Config.TeamPanelWindow,
			Config.DuelProgressWindow,
		];

		foreach (HudWindow window in windows)
		{
			window.Opacity.Value = 100;
		}
	}

	public void PutAllBack()
	{
		foreach (ConfigEntryBase setting in _kept.Keys)
		{
			PutBack(setting);
		}

		File.SaveOnConfigSet = _saves;
	}

	public void PutThemeBack()
	{
		PutBack(Config.ThemeOverride);
		PutBack(Config.Theme);
	}

	private void PutBack(ConfigEntryBase setting)
	{
		setting.BoxedValue = _kept[setting];
	}
}
