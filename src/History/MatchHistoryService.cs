using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AuthorTimeHunting.Service;
using AuthorTimeHunting.Util;
using BepInEx;
using Newtonsoft.Json;
using ZeepSDK.Storage;

namespace AuthorTimeHunting.History;

/// <summary>
///     Every finished run on this machine, kept in one JSON file in the mod's own folder under Zeepkist's Mods
///     folder. Loaded once and held in memory, so no disk IO happens inside a GUI pass.
/// </summary>
public class MatchHistoryService
{
	/// <summary>Where the history was kept before it moved into the mod's storage.</summary>
	private const string _legacyFileName = "AuthorTimeHunting.history.json";

	private const int _maxRecords = 200;

	/// <summary>The file's name in the mod's storage, without its extension.</summary>
	private readonly string _name = Developer.Developer.File("history");

	private readonly IModStorage _storage;

	private List<RunRecord> _records;

	public MatchHistoryService(IModStorage storage)
	{
		_storage = storage;
	}

	public IReadOnlyList<RunRecord> Records => _records ??= Load();

	private static string LegacyPath => Path.Combine(Paths.ConfigPath, _legacyFileName);

	public void Add(RunRecord record)
	{
		if (record == null)
		{
			return;
		}

		List<RunRecord> records = _records ??= Load();

		records.Insert(0, record);

		MakeRoom(records);
		_storage.SaveToJson(_name, records);
		Logger.LogInfo($"MatchHistoryService: Saved a {record.Gamemode} run ({record.RuleCode}): {record.LevelsPlayed} levels, "
		               + $"{record.AuthorMedals} targets, {record.GoldMedals} consolation, {record.Penalties} penalties, "
		               + $"{record.TotalAttempts} attempts, {record.Awards.Count} awards{(record.Aborted ? ", aborted" : "")}.");
	}

	/// <summary>Forgets every run. The file moves to the deleted ones. False when it could not, and everything stays.</summary>
	public bool Clear()
	{
		if (!ProgressVault.MoveToDeleted(_name))
		{
			return false;
		}

		_records = [];

		return true;
	}

	/// <summary>The oldest runs over the limit go to the deleted files.</summary>
	private static void MakeRoom(List<RunRecord> records)
	{
		if (records.Count <= _maxRecords)
		{
			return;
		}

		int over = records.Count - _maxRecords;

		ProgressVault.KeepDeleted("old hunts", records.GetRange(_maxRecords, over));
		records.RemoveRange(_maxRecords, over);
	}

	private List<RunRecord> Load()
	{
		MoveLegacyFile();

		if (!_storage.JsonFileExists(_name))
		{
			return [];
		}

		List<RunRecord> records = _storage.LoadFromJson<List<RunRecord>>(_name);

		if (records == null)
		{
			return [];
		}

		return records.Where(record => record != null).OrderByDescending(record => record.EndedAt).ToList();
	}

	/// <summary>A history still next to the config is moved into the mod's storage, once.</summary>
	private void MoveLegacyFile()
	{
		if (_storage.JsonFileExists(_name) || !File.Exists(LegacyPath))
		{
			return;
		}

		try
		{
			CopyLegacyFile();
		}
		catch (Exception e)
		{
			Logger.LogError($"MatchHistoryService: Could not move {LegacyPath}: {e.Message}");
		}
	}

	/// <summary>The old file only goes to the deleted ones once the copy is on disk.</summary>
	private void CopyLegacyFile()
	{
		List<RunRecord> records = JsonConvert.DeserializeObject<List<RunRecord>>(File.ReadAllText(LegacyPath));

		_storage.SaveToJson(_name, records ?? []);

		if (!_storage.JsonFileExists(_name))
		{
			return;
		}

		ProgressVault.MoveToDeletedFrom(LegacyPath);
		Logger.LogInfo($"MatchHistoryService: Moved the history from {LegacyPath} into the mod's storage.");
	}
}
