using System;
using System.IO;
using System.Linq;
using BepInEx.Configuration;
using Newtonsoft.Json;
using UnityEngine;
using Logger = AuthorTimeHunting.Util.Logger;

namespace AuthorTimeHunting.Service;

/// <summary>
///     Keeps what ATH saved from getting lost: a backup of all of it on a start, at most one a day and the last twenty, and
///     a folder that everything the player deletes moves to.
/// </summary>
public static class ProgressVault
{
	private const int _mostBackups = 20;

	private const string _backups = "backups";

	private const string _deleted = "deleted";

	/// <summary>What a backup is called while it is written, so one cut off is never taken for a whole one.</summary>
	private const string _unfinished = "unfinished";

	private const string _stampFormat = "yyyy-MM-dd HH-mm-ss";

	private static readonly TimeSpan _backupEvery = TimeSpan.FromDays(1);

	private static string BackupFolder => Path.Combine(ProgressArchive.StorageFolder, _backups);

	private static string DeletedFolder => Path.Combine(ProgressArchive.StorageFolder, _deleted);

	private static string Stamp => $"{DateTime.UtcNow.ToString(_stampFormat)} UTC";

	/// <summary>Copies every file ATH saved and its settings into a folder of their own. False when that did not work.</summary>
	public static bool BackUp(ConfigFile config)
	{
		try
		{
			Copy(config);
			DropOldest();
			return true;
		}
		catch (Exception e)
		{
			Logger.LogError($"ProgressVault: Could not make a backup: {e.Message}");
			return false;
		}
	}

	/// <summary>A backup if the last one is a day old. Called before anything of ATH reads its files.</summary>
	public static void BackUpDaily(ConfigFile config)
	{
		if (Directory.Exists(BackupFolder) && Directory.GetDirectories(BackupFolder).Any(IsFresh))
		{
			return;
		}

		BackUp(config);
	}

	/// <summary>Writes something that goes out of a file which stays, like one saved gamemode, to the deleted ones.</summary>
	public static void KeepDeleted(string name, object data)
	{
		try
		{
			File.WriteAllText(NewDeletedFile(name), JsonConvert.SerializeObject(data, Formatting.Indented));
		}
		catch (Exception e)
		{
			Logger.LogError($"ProgressVault: Could not keep the deleted {name}: {e.Message}");
		}
	}

	/// <summary>Moves a file of the mod's storage to the deleted ones. False when it is still there.</summary>
	public static bool MoveToDeleted(string name)
	{
		return MoveToDeletedFrom(Path.Combine(ProgressArchive.StorageFolder, $"{name}.json"));
	}

	/// <summary>The same for a file anywhere else.</summary>
	public static bool MoveToDeletedFrom(string path)
	{
		if (!File.Exists(path))
		{
			return true;
		}

		try
		{
			File.Move(path, NewDeletedFile(Path.GetFileNameWithoutExtension(path)));
			return true;
		}
		catch (Exception e)
		{
			Logger.LogError($"ProgressVault: Could not move {path} to the deleted files: {e.Message}");
			return false;
		}
	}

	/// <summary>Opens the folder with the backups and the deleted files.</summary>
	public static void OpenFolder()
	{
		Application.OpenURL($"file:///{ProgressArchive.StorageFolder.Replace('\\', '/')}");
	}

	private static void Copy(ConfigFile config)
	{
		string[] files = Directory.Exists(ProgressArchive.StorageFolder) ?
			Directory.GetFiles(ProgressArchive.StorageFolder, "*.json") : [];

		if (files.Length == 0)
		{
			return;
		}

		string target = Path.Combine(BackupFolder, _unfinished);

		if (Directory.Exists(target))
		{
			Directory.Delete(target, true);
		}

		Directory.CreateDirectory(target);

		foreach (string file in files.Append(config.ConfigFilePath).Where(File.Exists))
		{
			File.Copy(file, Path.Combine(target, Path.GetFileName(file)), true);
		}

		string done = Path.Combine(BackupFolder, Stamp);

		if (Directory.Exists(done))
		{
			return;
		}

		Directory.Move(target, done);
		Logger.LogInfo($"ProgressVault: Backed up {files.Length} files and the settings to {done}.");
	}

	/// <summary>The names start with their date, so they sort by age.</summary>
	private static void DropOldest()
	{
		if (!Directory.Exists(BackupFolder))
		{
			return;
		}

		foreach (string folder in Directory.GetDirectories(BackupFolder, "*UTC")
			         .OrderByDescending(Path.GetFileName)
			         .Skip(_mostBackups))
		{
			Directory.Delete(folder, true);
			Logger.LogInfo($"ProgressVault: Dropped the oldest backup {folder}.");
		}
	}

	private static bool IsFresh(string folder)
	{
		return Path.GetFileName(folder) != _unfinished && DateTime.UtcNow - Directory.GetCreationTimeUtc(folder) < _backupEvery;
	}

	/// <summary>A free name that starts with the time. Characters a file cannot have become a dash.</summary>
	private static string NewDeletedFile(string name)
	{
		string clean = string.Concat(name.Select(letter => Path.GetInvalidFileNameChars().Contains(letter) ? '-' : letter));
		string path = Path.Combine(DeletedFolder, $"{Stamp} {clean}");
		string free = $"{path}.json";

		Directory.CreateDirectory(DeletedFolder);

		for (int copy = 2; File.Exists(free); copy++)
		{
			free = $"{path} ({copy}).json";
		}

		return free;
	}
}
