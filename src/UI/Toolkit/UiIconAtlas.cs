using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEngine;
using Logger = AuthorTimeHunting.Util.Logger;
using Object = UnityEngine.Object;

namespace AuthorTimeHunting.UI.Toolkit;

/// <summary>
///     The button icons, as one strip of white on transparent: one square cell per <see cref="UiIcon" />, in that
///     enum's order.
/// </summary>
public static class UiIconAtlas
{
	private const string _resource = "AuthorTimeHunting.Icons.png";

	/// <summary>How many cells the strip has. One per <see cref="UiIcon" /> except None.</summary>
	private static readonly int _cells = Enum.GetValues(typeof(UiIcon)).Length - 1;

	/// <summary>The cells as sprites, for the game's own buttons, made the first time each one is asked for.</summary>
	private static readonly Dictionary<UiIcon, Sprite> _sprites = new();

	private static Texture2D _strip;

	private static bool _tried;

	public static Texture2D Texture
	{
		get
		{
			if (_tried)
			{
				return _strip;
			}

			_tried = true;
			_strip = Load();

			return _strip;
		}
	}

	/// <summary>
	///     Where this icon sits on the strip, in the scale-then-offset form Imui hands the shader: the cell's width
	///     as a fraction of the strip, and its left edge in the same units.
	/// </summary>
	public static Vector4 Cell(UiIcon icon)
	{
		int index = Mathf.Clamp((int)icon - 1, 0, _cells - 1);

		return new Vector4(1f / _cells, 1f, index / (float)_cells, 0f);
	}

	public static void Release()
	{
		foreach (Sprite sprite in _sprites.Values)
		{
			Object.Destroy(sprite);
		}

		_sprites.Clear();

		if (_strip == null)
		{
			return;
		}

		Object.Destroy(_strip);
		_strip = null;
		_tried = false;
	}

	/// <summary>The icon as a sprite, for a Unity UI image; null when the strip could not be loaded.</summary>
	public static Sprite Sprite(UiIcon icon)
	{
		if (_sprites.TryGetValue(icon, out Sprite cached) && cached != null)
		{
			return cached;
		}

		Texture2D strip = Texture;

		if (strip == null)
		{
			return null;
		}

		Vector4 cell = Cell(icon);
		Rect rect = new(cell.z * strip.width, 0f, cell.x * strip.width, strip.height);
		Sprite sprite = UnityEngine.Sprite.Create(strip, rect, new Vector2(0.5f, 0.5f));

		sprite.hideFlags = HideFlags.HideAndDontSave;
		_sprites[icon] = sprite;

		return sprite;
	}

	private static Texture2D Load()
	{
		try
		{
			using Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(_resource);

			if (stream == null)
			{
				Logger.LogWarning($"UiIconAtlas: '{_resource}' is not in the plugin. The buttons keep their words.");

				return null;
			}

			byte[] png = new byte[stream.Length];
			stream.Read(png, 0, png.Length);

			Texture2D strip = new(2, 2, TextureFormat.RGBA32, false)
			{
				hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear,
			};

			strip.LoadImage(png);

			return strip;
		}
		catch (Exception e)
		{
			Logger.LogWarning($"UiIconAtlas: Could not load the icons: {e.Message}");

			return null;
		}
	}
}
