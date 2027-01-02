using System;
using System.Collections.Generic;
using System.Linq;
using AuthorTimeHunting.Util;
using ZeepkistNetworking;
using ZeepSDK.Storage;

namespace AuthorTimeHunting.Service;

/// <summary>
///     The levels a playlist hunt drives: the saved playlists the player picked, in that order, then single levels. The
///     config holds the playlists by name, a JSON file in the mod's storage the single levels.
/// </summary>
public class PlaylistPicks
{
	/// <summary>Stands between two playlists in the config. No file name can have it.</summary>
	private const char _separator = '|';

	private const string _levelsName = "Single Levels";

	/// <summary>The file's name in the mod's storage, without its extension.</summary>
	private readonly string _file = Developer.Developer.File("levels");

	private readonly List<ZeeplistLevel> _levels;

	private readonly IModStorage _storage;

	/// <summary>Every pick as one playlist, or null once a pick changed.</summary>
	private PlaylistSaveJSON _merged;

	private List<PlaylistSaveJSON> _saved;

	public PlaylistPicks(IModStorage storage)
	{
		_storage = storage;
		_levels = Load();
	}

	/// <summary>Every playlist the player could pick, by name.</summary>
	public IReadOnlyList<PlaylistSaveJSON> Saved => _saved ??= PlaylistLibrary.Load();

	/// <summary>The single levels, in the order they were added.</summary>
	public IReadOnlyList<ZeeplistLevel> Levels => _levels;

	/// <summary>The picked playlists by name, in the order they were picked.</summary>
	private static List<string> Names =>
		Plugin.Instance.MyConfig.CasualPlaylist.Value.Split(_separator).Where(name => name.Length > 0).ToList();

	public bool Has(string levelUid)
	{
		return _levels.Any(level => level.UID == levelUid);
	}

	/// <summary>
	///     Everything picked as one playlist, the same one until a pick changes, or null while nothing is picked. A level
	///     an earlier playlist has is left out of the later ones.
	/// </summary>
	public PlaylistSaveJSON Picked()
	{
		_merged ??= Merged(Sources());

		return _merged.levels.Count == 0 ? null : _merged;
	}

	/// <summary>The place of a picked playlist, counted from 1, or 0 for one that is not picked.</summary>
	public int PlaceOf(PlaylistSaveJSON playlist)
	{
		return Names.IndexOf(playlist.name) + 1;
	}

	/// <summary>Reads the folder again, so a playlist saved since the last look shows up.</summary>
	public void Reload()
	{
		_saved = null;
		_merged = null;
	}

	/// <summary>Picks a playlist behind the others, or takes it out again.</summary>
	public void Toggle(PlaylistSaveJSON playlist)
	{
		List<string> names = Names;

		if (!names.Remove(playlist.name))
		{
			names.Add(playlist.name);
		}

		Plugin.Instance.MyConfig.CasualPlaylist.Value = string.Join(_separator.ToString(), names);
		_merged = null;
	}

	/// <summary>Adds a single level, or takes it out again.</summary>
	public void Toggle(ZeeplistLevel level)
	{
		if (_levels.RemoveAll(added => added.UID == level.UID) == 0)
		{
			_levels.Add(level);
		}

		_storage.SaveToJson(_file, _levels);
		_merged = null;
	}

	private static PlaylistSaveJSON Merged(List<PlaylistSaveJSON> sources)
	{
		HashSet<string> seen = [];
		List<OnlineZeeplevel> levels = [];

		foreach (PlaylistSaveJSON source in sources)
		{
			levels.AddRange(source.levels.Where(level => !seen.Contains(level.UID)));
			seen.UnionWith(source.levels.Select(level => level.UID));
		}

		string more = sources.Count > 1 ? $" + {sources.Count - 1} more" : "";

		return new PlaylistSaveJSON { name = sources.FirstOrDefault()?.name + more, levels = levels };
	}

	private List<ZeeplistLevel> Load()
	{
		if (!_storage.JsonFileExists(_file))
		{
			return [];
		}

		try
		{
			return _storage.LoadFromJson<List<ZeeplistLevel>>(_file) ?? [];
		}
		catch (Exception ex)
		{
			Logger.LogWarning($"PlaylistPicks: Could not read the single levels: {ex.Message}");

			return [];
		}
	}

	/// <summary>The picked playlists whose files are still there, and the single levels as one more.</summary>
	private List<PlaylistSaveJSON> Sources()
	{
		List<PlaylistSaveJSON> sources = Names.Select(name => Saved.FirstOrDefault(playlist => playlist.name == name))
			.Where(playlist => playlist != null)
			.ToList();
		List<OnlineZeeplevel> levels = _levels.Select(PlaylistLibrary.Level).Where(PlaylistLibrary.IsPlayable).ToList();

		if (levels.Count > 0)
		{
			sources.Add(new PlaylistSaveJSON { name = _levelsName, levels = levels });
		}

		return sources;
	}
}
