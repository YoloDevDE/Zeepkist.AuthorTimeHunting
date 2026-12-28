using System;
using System.Threading.Tasks;
using Steamworks;
using Steamworks.Data;
using UnityEngine;
using Logger = AuthorTimeHunting.Util.Logger;
using Object = UnityEngine.Object;

namespace AuthorTimeHunting.UI.Toolkit;

/// <summary>The player's Steam profile picture, fetched once into a texture of the mod's own.</summary>
public class SteamAvatar : IDisposable
{
	/// <summary>How long to wait before asking again when Steam had no picture to give, as while it is offline.</summary>
	private const float _retrySeconds = 30f;

	private bool _asking;

	private float _nextTry;

	private Texture2D _picture;

	public void Dispose()
	{
		if (_picture == null)
		{
			return;
		}

		Object.Destroy(_picture);
		_picture = null;
	}

	/// <summary>The picture, or null while Steam has not sent it. The first call asks for it.</summary>
	public Texture2D Picture()
	{
		if (_picture != null || _asking || Time.unscaledTime < _nextTry || !SteamClient.IsValid)
		{
			return _picture;
		}

		_asking = true;
		_ = LoadAsync();

		return null;
	}

	private async Task LoadAsync()
	{
		try
		{
			Store(await SteamFriends.GetLargeAvatarAsync(SteamClient.SteamId));
		}
		catch (Exception e)
		{
			Logger.LogWarning($"SteamAvatar: Could not get the profile picture: {e.Message}");
		}
		finally
		{
			_asking = false;
			_nextTry = Time.unscaledTime + _retrySeconds;
		}
	}

	private void Store(Image? image)
	{
		if (image == null)
		{
			Logger.LogDebug($"SteamAvatar: Steam has no profile picture yet, asking again in {_retrySeconds}s.");
			return;
		}

		_picture = ToTexture(image.Value);
	}

	/// <summary>Steam sends the rows top down, a texture wants them bottom up.</summary>
	private static Texture2D ToTexture(Image image)
	{
		int width = (int)image.Width;
		int height = (int)image.Height;
		int stride = width * 4;
		byte[] rows = new byte[image.Data.Length];

		for (int y = 0; y < height; y++)
		{
			Buffer.BlockCopy(image.Data, y * stride, rows, (height - 1 - y) * stride, stride);
		}

		Texture2D picture = new(width, height, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave };

		picture.LoadRawTextureData(rows);
		picture.Apply();

		return picture;
	}
}
