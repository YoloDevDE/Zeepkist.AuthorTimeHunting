using System;
using System.IO;
using BepInEx;
using BepInEx.Configuration;
using Logger = AuthorTimeHunting.Util.Logger;

namespace AuthorTimeHunting.Service;

/// <summary>
///     The fresh start of the overhaul: on the first start of 3.0 everything ATH kept before - its History, its
///     trophies, the run left behind, the saved gamemodes and its settings - moves into a folder of its own, which ATH
///     never reads, and every setting starts at its default.
/// </summary>
public static class ProgressArchive
{
	private const string _folderName = "pre-3.0";

	/// <summary>Written once the move is done, so the files and settings of 3.0 itself are never moved.</summary>
	private const string _markerName = "overhaul.done";

	/// <summary>Where the History was kept before it moved into the mod's storage.</summary>
	private const string _legacyHistory = "AuthorTimeHunting.history.json";

	private static readonly string[] _storedFiles = ["history.json", "trophies.json", "resume.json", "gamemodes.json"];

	/// <summary>The folder ZeepSDK keeps the mod's storage in.</summary>
	public static string StorageFolder =>
		Path.Combine(
			Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
			"Zeepkist",
			"Mods",
			MyPluginInfo.PLUGIN_GUID
		);

	/// <summary>Whether there was anything from before 3.0 to move.</summary>
	public static bool HasOldProgress => Directory.Exists(Folder);

	private static string Folder => Path.Combine(StorageFolder, _folderName);

	private static string Marker => Path.Combine(StorageFolder, _markerName);

	/// <summary>Moves it all once, before anything of ATH has read its files or bound its settings.</summary>
	public static void MoveOnce(ConfigFile config)
	{
		if (File.Exists(Marker))
		{
			return;
		}

		try
		{
			Move(config);
			Directory.CreateDirectory(StorageFolder);
			File.WriteAllText(Marker, DateTime.UtcNow.ToString("u"));
		}
		catch (Exception e)
		{
			Logger.LogError($"ProgressArchive: Could not move the progress from before 3.0: {e.Message}");
		}
	}

	/// <summary>The settings file is emptied and read again, so no value from before is left for a setting to take.</summary>
	private static void Move(ConfigFile config)
	{
		foreach (string name in _storedFiles)
		{
			MoveFile(Path.Combine(StorageFolder, name));
		}

		MoveFile(Path.Combine(Paths.ConfigPath, _legacyHistory));

		if (!File.Exists(config.ConfigFilePath))
		{
			return;
		}

		Directory.CreateDirectory(Folder);
		File.Copy(config.ConfigFilePath, Path.Combine(Folder, Path.GetFileName(config.ConfigFilePath)), true);
		File.WriteAllText(config.ConfigFilePath, "");
		config.Reload();
		Logger.LogWarning("ProgressArchive: Every setting is back at its default for 3.0.");
	}

	private static void MoveFile(string path)
	{
		if (!File.Exists(path))
		{
			return;
		}

		string target = Path.Combine(Folder, Path.GetFileName(path));

		Directory.CreateDirectory(Folder);

		if (File.Exists(target))
		{
			File.Delete(target);
		}

		File.Move(path, target);
		Logger.LogWarning($"ProgressArchive: Moved {path} to {target}.");
	}
}
