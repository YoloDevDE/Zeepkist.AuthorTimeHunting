using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;
using Logger = AuthorTimeHunting.Util.Logger;
using Object = UnityEngine.Object;

namespace AuthorTimeHunting.UI.Toolkit;

/// <summary>
///     Level thumbnails, as something a drawer can ask for without waiting. A level the game does not know yet -
///     still downloading, say - has no thumbnail, so it is asked again a little later rather than given up on.
/// </summary>
public static class LevelThumbnails
{
	private const float _retrySeconds = 2f;

	/// <summary>What the game puts after a level's name for the picture next to it.</summary>
	private const string _thumbnailSuffix = "_Thumbnail.jpg";

	private static readonly Dictionary<string, Texture2D> _loaded = new();

	private static readonly HashSet<string> _pending = new();

	/// <summary>When a level that had no thumbnail may be asked again.</summary>
	private static readonly Dictionary<string, float> _retryAt = new();

	public static Texture2D Get(string levelUid)
	{
		if (string.IsNullOrEmpty(levelUid) || ThumbnailManager.Instance == null)
		{
			return null;
		}

		if (_loaded.TryGetValue(levelUid, out Texture2D cached))
		{
			return cached;
		}

		if (ThumbnailManager.Instance.TryGetLevelThumbnail(levelUid, out Texture2D ready) && ready != null)
		{
			_loaded[levelUid] = ready;

			return ready;
		}

		if (_retryAt.TryGetValue(levelUid, out float retryAt) && Time.unscaledTime < retryAt)
		{
			return null;
		}

		if (_pending.Add(levelUid))
		{
			_ = LoadAsync(levelUid);
		}

		return null;
	}

	/// <summary>
	///     Reads a level's thumbnail straight from the folder Steam installed it to. The game only finds the thumbnail
	///     of a level it has loaded itself, and a level downloaded ahead has not been - so the picture would wait for it.
	/// </summary>
	public static void LoadFromFolder(string levelUid, string levelName, string folder)
	{
		if (string.IsNullOrEmpty(levelUid) || _loaded.ContainsKey(levelUid))
		{
			return;
		}

		try
		{
			Remember(levelUid, ThumbnailFile(levelName, folder));
		}
		catch (Exception e)
		{
			Logger.LogWarning($"LevelThumbnails: Could not read the thumbnail of '{levelName}' from '{folder}': {e.Message}");
		}
	}

	private static async Task LoadAsync(string levelUid)
	{
		try
		{
			Texture2D thumbnail = await ThumbnailManager.Instance.GetLevelThumbnailAsync(levelUid);

			Keep(levelUid, thumbnail);
		}
		catch (Exception e)
		{
			Keep(levelUid, null);
			Logger.LogWarning($"LevelThumbnails: Could not load the thumbnail for '{levelUid}': {e.Message}");
		}
		finally
		{
			_pending.Remove(levelUid);
		}
	}

	private static void Keep(string levelUid, Texture2D thumbnail)
	{
		if (thumbnail == null)
		{
			_retryAt[levelUid] = Time.unscaledTime + _retrySeconds;

			return;
		}

		_loaded[levelUid] = thumbnail;
		_retryAt.Remove(levelUid);
	}

	/// <summary>Decodes the file and keeps it for the level. No file, nothing kept: the game is asked as before.</summary>
	private static void Remember(string levelUid, string file)
	{
		if (file == null)
		{
			Logger.LogInfo($"LevelThumbnails: No thumbnail in the folder of '{levelUid}', asking the game instead.");
			return;
		}

		Texture2D texture = new(2, 2) { hideFlags = HideFlags.HideAndDontSave };

		if (!texture.LoadImage(File.ReadAllBytes(file)))
		{
			Object.Destroy(texture);
			return;
		}

		Keep(levelUid, texture);
		Logger.LogInfo($"LevelThumbnails: Read the thumbnail of '{levelUid}' from its download.");
	}

	/// <summary>
	///     The thumbnail the game names after the level, as it looks for it itself. A workshop item with a single
	///     level and a differently named picture still gives that one.
	/// </summary>
	private static string ThumbnailFile(string levelName, string folder)
	{
		if (string.IsNullOrEmpty(folder) || !Directory.Exists(folder))
		{
			return null;
		}

		string[] files = Directory.GetFiles(folder, "*" + _thumbnailSuffix, SearchOption.AllDirectories);
		string named = files.FirstOrDefault(file => Path.GetFileName(file) == levelName + _thumbnailSuffix);

		if (named != null)
		{
			return named;
		}

		return files.Length == 1 ? files[0] : null;
	}
}
