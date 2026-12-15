using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using Logger = AuthorTimeHunting.Util.Logger;

namespace AuthorTimeHunting.UI.Toolkit;

/// <summary>
///     Level thumbnails, as something a drawer can ask for without waiting. A level the game does not know yet -
///     still downloading, say - has no thumbnail, so it is asked again a little later rather than given up on.
/// </summary>
public static class LevelThumbnails
{
	private const float _retrySeconds = 2f;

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
}
