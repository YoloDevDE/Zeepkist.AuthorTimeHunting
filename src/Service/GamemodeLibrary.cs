using System;
using System.Collections.Generic;
using AuthorTimeHunting.Entities;
using ZeepSDK.Storage;

namespace AuthorTimeHunting.Service;

/// <summary>
///     The setups the player saved under a name, in one JSON file in the mod's storage. Loaded once and held in
///     memory, so no disk IO happens inside a GUI pass.
/// </summary>
public class GamemodeLibrary
{
	/// <summary>The file's name in the mod's storage, without its extension.</summary>
	private readonly string _name = Developer.Developer.File("gamemodes");

	private readonly List<SavedGamemode> _saved;

	private readonly IModStorage _storage;

	public GamemodeLibrary(IModStorage storage)
	{
		_storage = storage;
		_saved = Load();
	}

	/// <summary>The saved setups, in the order they were first saved.</summary>
	public IReadOnlyList<SavedGamemode> All => _saved;

	/// <summary>Takes it off the list. It goes to the deleted files.</summary>
	public void Delete(SavedGamemode gamemode)
	{
		ProgressVault.KeepDeleted($"gamemode {gamemode.Name}", gamemode);
		_saved.Remove(gamemode);
		_storage.SaveToJson(_name, _saved);
	}

	/// <summary>The name these rules are saved under, or null when they are not.</summary>
	public string NameOf(string code)
	{
		return _saved.Find(saved => saved.Code == code)?.Name;
	}

	/// <summary>Saves a code under a name. One saved under the same name before is replaced, in its place.</summary>
	public void Save(string name, string code)
	{
		SavedGamemode gamemode = new() { Name = name, Code = code };
		int index = _saved.FindIndex(saved => string.Equals(saved.Name, name, StringComparison.OrdinalIgnoreCase));

		if (index < 0)
		{
			_saved.Add(gamemode);
			_storage.SaveToJson(_name, _saved);
			return;
		}

		if (_saved[index].Code != code)
		{
			ProgressVault.KeepDeleted($"gamemode {name}", _saved[index]);
		}

		_saved[index] = gamemode;
		_storage.SaveToJson(_name, _saved);
	}

	private List<SavedGamemode> Load()
	{
		if (!_storage.JsonFileExists(_name))
		{
			return [];
		}

		return _storage.LoadFromJson<List<SavedGamemode>>(_name) ?? [];
	}
}
