using System;
using System.Collections.Generic;
using AuthorTimeHunting.Entities;
using AuthorTimeHunting.Util;
using ZeepSDK.Storage;

namespace AuthorTimeHunting.Service;

/// <summary>Every level that was written off as broken, in one JSON file in the mod's storage.</summary>
public class BrokenLevels
{
	private readonly List<BrokenLevel> _levels;

	/// <summary>The file's name in the mod's storage, without its extension.</summary>
	private readonly string _name = Developer.Developer.File("broken");

	private readonly IModStorage _storage;

	public BrokenLevels(IModStorage storage)
	{
		_storage = storage;
		_levels = Load();
	}

	public void Add(Level level)
	{
		_levels.Add(
			new BrokenLevel
			{
				Uid = level.LevelUid,
				WorkshopId = level.WorkshopId,
				Name = level.Name,
				Author = level.Author,
				Auto = level.AutoBroken,
				Reason = level.BrokenReason,
				At = DateTime.UtcNow,
			}
		);
		_storage.SaveToJson(_name, _levels);
		Logger.LogInfo($"BrokenLevels: Saved '{level.Name}' (UID {level.LevelUid}): {level.BrokenReason}.");
	}

	private List<BrokenLevel> Load()
	{
		if (!_storage.JsonFileExists(_name))
		{
			return [];
		}

		try
		{
			return _storage.LoadFromJson<List<BrokenLevel>>(_name) ?? [];
		}
		catch (Exception ex)
		{
			Logger.LogWarning($"BrokenLevels: Could not read the broken levels: {ex.Message}");

			return [];
		}
	}
}
