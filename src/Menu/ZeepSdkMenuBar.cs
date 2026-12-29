using BepInEx;
using BepInEx.Bootstrap;
using BepInEx.Configuration;
using UnityEngine;
using Logger = AuthorTimeHunting.Util.Logger;

namespace AuthorTimeHunting.Menu;

/// <summary>The key that opens ZeepSDK's menu bar, read from ZeepSDK's own settings.</summary>
public static class ZeepSdkMenuBar
{
	private const string _guid = "ZeepSDK";

	private const string _section = "General";

	private const string _key = "Toggle Menu Bar Key";

	private static ConfigEntry<KeyCode> _entry;

	/// <summary>Whether a key opens the menu bar; also while ZeepSDK's setting cannot be found, so nothing warns for nothing.</summary>
	public static bool HasKey
	{
		get
		{
			ConfigEntry<KeyCode> entry = Entry();

			return entry == null || entry.Value != KeyCode.None;
		}
	}

	/// <summary>Puts the menu bar on <paramref name="key" />, in ZeepSDK's own settings.</summary>
	public static void SetKey(KeyCode key)
	{
		ConfigEntry<KeyCode> entry = Entry();

		if (entry == null)
		{
			return;
		}

		entry.Value = key;
		Logger.LogDebug($"ZeepSdkMenuBar: The menu bar is on {key} now.");
	}

	private static ConfigEntry<KeyCode> Entry()
	{
		if (_entry != null)
		{
			return _entry;
		}

		if (!Chainloader.PluginInfos.TryGetValue(_guid, out PluginInfo info) || info.Instance == null)
		{
			return null;
		}

		info.Instance.Config.TryGetEntry(_section, _key, out _entry);

		return _entry;
	}
}
