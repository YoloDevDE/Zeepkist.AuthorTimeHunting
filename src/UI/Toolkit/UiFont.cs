using System;
using System.IO;
using System.Linq;
using System.Reflection;
using BepInEx;
using Imui.Core;
using Imui.Rendering;
using UnityEngine;
using Logger = AuthorTimeHunting.Util.Logger;

namespace AuthorTimeHunting.UI.Toolkit;

/// <summary>
///     The ATH menus' own font, Barlow Semi Condensed. ZeepSDK shares one Imui text drawer between every mod, so the
///     font is lent to it only while an ATH menu draws: <see cref="Push" /> swaps it in, <see cref="Pop" /> back out.
/// </summary>
public static class UiFont
{
	private const string _resource = "AuthorTimeHunting.MenuFont.ttf";

	private const string _fileName = "AuthorTimeHunting-MenuFont.ttf";

	/// <summary>Everything a text drawer knows about its font. Its mesh buffer, color and lifetime stay its own.</summary>
	private static readonly FieldInfo[] _fontFields = new[]
	{
		"fontAsset", "renderMode", "lineHeight", "renderSize", "descentLine", "glyphsLookup", "ellipsisWidth",
		"ellipsisGlyphs", "ellipsisStr", "atlasDirty"
	}.Select(name => typeof(ImTextDrawer).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)).ToArray();

	private static ImTextDrawer _drawer;

	private static bool _tried;

	private static bool _pushed;

	/// <summary>Draws the text from here on in the menu font, until <see cref="Pop" />. Without it, nothing changes.</summary>
	public static void Push(ImGui gui)
	{
		ImTextDrawer drawer = Drawer(gui);

		if (drawer == null)
		{
			return;
		}

		Swap(gui.TextDrawer, drawer);

		ImCanvasSettings settings = gui.Canvas.GetActiveSettingsCopy();
		settings.FontTex = gui.TextDrawer.FontAtlas;
		gui.Canvas.PushSettings(settings);
		_pushed = true;
	}

	/// <summary>Gives the shared text drawer its own font back, and uploads the glyphs the menu added.</summary>
	public static void Pop(ImGui gui)
	{
		if (!_pushed)
		{
			return;
		}

		_pushed = false;
		gui.Canvas.PopSettings();
		Swap(gui.TextDrawer, _drawer);
		_drawer.ApplyAtlasChanges();
	}

	/// <summary>The drawer that holds the menu font, loaded on the first ask. Null when it could not be.</summary>
	private static ImTextDrawer Drawer(ImGui gui)
	{
		if (_tried)
		{
			return _drawer;
		}

		_tried = true;
		_drawer = Load(gui);

		return _drawer;
	}

	private static ImTextDrawer Load(ImGui gui)
	{
		if (_fontFields.Any(field => field == null))
		{
			Logger.LogWarning("UiFont: This Imui keeps its font in other fields, the menus keep Imui's font.");

			return null;
		}

		try
		{
			string path = WriteFontFile();

			if (path == null)
			{
				return null;
			}

			ImTextDrawer drawer = new(gui.MeshBuffer);
			drawer.LoadFont(new Font(path), Mathf.RoundToInt(gui.TextDrawer.FontRenderSize), ImGlyphRenderMode.Sdf);

			if (drawer.GetCharacterAdvance('A') <= 0f)
			{
				Logger.LogWarning("UiFont: The menu font loaded without letters, the menus keep Imui's font.");

				return null;
			}

			return drawer;
		}
		catch (Exception e)
		{
			Logger.LogWarning($"UiFont: Could not load the menu font, the menus keep Imui's: {e.Message}");

			return null;
		}
	}

	/// <summary>Unity loads a font only from a file, so the embedded one is written to the cache first.</summary>
	private static string WriteFontFile()
	{
		using Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(_resource);

		if (stream == null)
		{
			Logger.LogWarning($"UiFont: '{_resource}' is not in the plugin.");

			return null;
		}

		string path = Path.Combine(Paths.CachePath, _fileName);

		Directory.CreateDirectory(Paths.CachePath);
		using FileStream file = File.Create(path);
		stream.CopyTo(file);

		return path;
	}

	/// <summary>Trades the font of one drawer for the other's.</summary>
	private static void Swap(ImTextDrawer first, ImTextDrawer second)
	{
		foreach (FieldInfo field in _fontFields)
		{
			object value = field.GetValue(first);

			field.SetValue(first, field.GetValue(second));
			field.SetValue(second, value);
		}
	}
}
