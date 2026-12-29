using System.IO;
using AuthorTimeHunting.Trophies;
using BepInEx;
using BepInEx.Configuration;
using Steamworks;
using ZeepSDK.Storage;

namespace AuthorTimeHunting.Developer;

/// <summary>
///     Devmode: debug options only the mod's author sees, signed in with his own Steam account. Nothing in it is
///     meant as progress: what it shows lasts until the game restarts, a run it touched stays out of the real
///     history, and a fresh profile keeps its files apart from the real ones.
/// </summary>
public static class Developer
{
	private const ulong _authorSteamId = 76561198091849339UL;

	private const string _stateName = "developer";

	/// <summary>What a fresh profile's stored files and settings file start with, beside the real ones.</summary>
	private const string _profilePrefix = "dev-profile.";

	private static DevState _state = new();

	private static IModStorage _storage;

	private static bool _showAllTrophies;

	private static bool _showDebugInfo;

	private static bool _showTrophyDebug;

	/// <summary>Whether the player is the mod's author: only then does Devmode show.</summary>
	public static bool IsAuthor => SteamClient.IsValid && SteamClient.SteamId.Value == _authorSteamId;

	public static bool On => IsAuthor && _state.DevMode;

	/// <summary>Whether this start plays the fresh profile. Fixed at the start, so files never mix mid-session.</summary>
	public static bool FreshProfile { get; private set; }

	/// <summary>Whether the next start plays the fresh profile.</summary>
	public static bool FreshProfileNext => _state.FreshProfile;

	/// <summary>Every trophy shows as earned while Devmode is on, until the game restarts. Never saved.</summary>
	public static bool ShowAllTrophies
	{
		get => On && _showAllTrophies;
		set => _showAllTrophies = value;
	}

	/// <summary>The debug numbers in the top left corner while Devmode is on, until the game restarts.</summary>
	public static bool ShowDebugInfo
	{
		get => On && _showDebugInfo;
		set => _showDebugInfo = value;
	}

	/// <summary>The window with the numbers behind one trophy while Devmode is on, until the game restarts.</summary>
	public static bool ShowTrophyDebug
	{
		get => On && _showTrophyDebug;
		set => _showTrophyDebug = value;
	}

	/// <summary>The trophy that window looks at.</summary>
	public static TrophyKind DebuggedTrophy { get; set; } = TrophyCatalog.Collectible[0];

	/// <summary>Reads what Devmode kept, before anything of ATH reads its files or binds its settings.</summary>
	public static void Load(BaseUnityPlugin plugin)
	{
		_storage = StorageApi.CreateModStorage(plugin);

		if (_storage.JsonFileExists(_stateName))
		{
			_state = _storage.LoadFromJson<DevState>(_stateName) ?? new DevState();
		}

		FreshProfile = _state.FreshProfile;
	}

	public static void SetDevMode(bool on)
	{
		_state.DevMode = on;
		Save();
	}

	/// <summary>Picks the profile the next start plays.</summary>
	public static void SetFreshProfileNext(bool fresh)
	{
		_state.FreshProfile = fresh;
		Save();
	}

	/// <summary>The name a stored file goes by: its own, or in a fresh profile the profile's copy of it.</summary>
	public static string File(string name)
	{
		return FreshProfile ? _profilePrefix + name : name;
	}

	/// <summary>The settings ATH reads: the real ones, or in a fresh profile a settings file of the profile's own.</summary>
	public static ConfigFile Config(ConfigFile real)
	{
		if (!FreshProfile)
		{
			return real;
		}

		return new ConfigFile(Path.Combine(Paths.ConfigPath, $"{_profilePrefix}{MyPluginInfo.PLUGIN_GUID}.cfg"), true);
	}

	private static void Save()
	{
		_storage.SaveToJson(_stateName, _state);
	}
}
