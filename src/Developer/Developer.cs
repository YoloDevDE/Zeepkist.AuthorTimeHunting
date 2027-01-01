using System.IO;
using AuthorTimeHunting.Trophies;
using BepInEx;
using BepInEx.Configuration;
using ZeepSDK.Storage;

namespace AuthorTimeHunting.Developer;

/// <summary>
///     Devmode: debug options that only a Debug build has. Nothing in it is meant as progress: what it shows lasts
///     until the game restarts, a run it touched stays out of the real history, and a fresh profile keeps its files
///     apart from the real ones.
/// </summary>
public static class Developer
{
	private const string _stateName = "developer";

	private const string _betaVersions = "2.20.";

	/// <summary>What a fresh profile's stored files and settings file start with, beside the real ones.</summary>
	private const string _profilePrefix = "dev-profile.";

	private static DevState _state = new();

	private static IModStorage _storage;

	private static bool _showAllTrophies;

	private static bool _showDebugInfo;

	private static bool _showTrophyDebug;

	private static bool _showNetworkLog;

	private static bool _testLevels = true;

	/// <summary>Whether this is a Debug build. The releases and betas on mod.io are not, so they have no Devmode at all.</summary>
	public static bool IsDevBuild =>
#if DEBUG
		true;
#else
		false;
#endif

	/// <summary>A Debug build or a beta, which all are 2.20.x. What only testing needs is gone from a release by itself.</summary>
	public static bool IsTestBuild => IsDevBuild || MyPluginInfo.PLUGIN_VERSION.StartsWith(_betaVersions);

	public static bool On => IsDevBuild && _state.DevMode;

	/// <summary>Whether the Screenshot Tour runs. Devmode's own windows stay out of its pictures.</summary>
	public static bool Photographing { get; set; }

	/// <summary>Whether Hunt Debug is on the screen. Kept between starts.</summary>
	public static bool ShowHuntDebug => On && !Photographing && _state.ShowHuntDebug;

	/// <summary>Whether the game ignores every controller. Kept between starts, and only in a test build.</summary>
	public static bool LockControls => IsTestBuild && _state.LockControls;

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
		get => On && !Photographing && _showDebugInfo;
		set => _showDebugInfo = value;
	}

	/// <summary>The window with the numbers behind one trophy while Devmode is on, until the game restarts.</summary>
	public static bool ShowTrophyDebug
	{
		get => On && !Photographing && _showTrophyDebug;
		set => _showTrophyDebug = value;
	}

	/// <summary>The window with everything ATH sends and gets while Devmode is on, until the game restarts.</summary>
	public static bool ShowNetworkLog
	{
		get => On && !Photographing && _showNetworkLog;
		set => _showNetworkLog = value;
	}

	/// <summary>Random hunts only draw the levels of <see cref="TestHunts" /> while Devmode is on. Every start turns it on again.</summary>
	public static bool TestLevels
	{
		get => On && _testLevels;
		set => _testLevels = value;
	}

	/// <summary>How many attempts a level of a test hunt gives, or 0 for the gamemode's own rule. Kept between starts.</summary>
	public static int TestAttempts => _state.TestAttempts;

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

		FreshProfile = IsDevBuild && _state.FreshProfile;
	}

	public static void SetDevMode(bool on)
	{
		_state.DevMode = on;
		Save();
	}

	public static void SetShowHuntDebug(bool shown)
	{
		_state.ShowHuntDebug = shown;
		Save();
	}

	public static void SetLockControls(bool locked)
	{
		_state.LockControls = locked;
		Save();
	}

	public static void SetTestAttempts(int attempts)
	{
		_state.TestAttempts = attempts;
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
