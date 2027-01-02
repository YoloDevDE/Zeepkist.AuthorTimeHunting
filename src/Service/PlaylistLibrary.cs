using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AuthorTimeHunting.Util;
using Newtonsoft.Json;
using ZeepkistNetworking;

namespace AuthorTimeHunting.Service;

/// <summary>The player's saved playlists, read from the game's playlist folder and named after their files.</summary>
public static class PlaylistLibrary
{
	public static bool IsPlayable(OnlineZeeplevel level)
	{
		return AdventureLevels.IsPlayable(level.UID, level.WorkshopID);
	}

	/// <summary>The level as the server takes it.</summary>
	public static OnlineZeeplevel Level(ZeeplistLevel level)
	{
		ulong.TryParse(level.WorkshopID, out ulong workshopId);

		return new OnlineZeeplevel
		{
			UID = level.UID,
			WorkshopID = AdventureLevels.WorkshopIdFor(level.UID, workshopId),
			Name = level.Name,
			Author = level.Author,
			played = false,
		};
	}

	/// <summary>Every saved playlist with at least one level the server can serve, by name.</summary>
	public static List<PlaylistSaveJSON> Load()
	{
		string folder = Path.Combine(
			Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
			"Zeepkist",
			"Playlists"
		);

		if (Directory.Exists(folder))
		{
			return Directory.GetFiles(folder, "*.zeeplist", SearchOption.TopDirectoryOnly)
				.Select(Read)
				.Where(playlist => playlist != null && playlist.levels.Count > 0)
				.OrderBy(playlist => playlist.name, StringComparer.OrdinalIgnoreCase)
				.ToList();
		}

		Logger.LogWarning($"PlaylistLibrary: There is no playlist folder at {folder}.");

		return [];
	}

	/// <summary>
	///     The file as the game names it in its own playlist menu, with only the levels the server can play: the
	///     lobby skips the others on the spot.
	/// </summary>
	private static PlaylistSaveJSON Read(string file)
	{
		try
		{
			ZeeplistFile parsed = JsonConvert.DeserializeObject<ZeeplistFile>(File.ReadAllText(file));

			if (parsed?.Levels == null)
			{
				return null;
			}

			return new PlaylistSaveJSON
			{
				name = Path.GetFileNameWithoutExtension(file),
				levels = parsed.Levels.Select(Level).Where(IsPlayable).ToList(),
			};
		}
		catch (Exception ex)
		{
			Logger.LogWarning($"PlaylistLibrary: Could not read {Path.GetFileName(file)}: {ex.Message}");

			return null;
		}
	}
}
