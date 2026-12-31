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
///     ATH's own font, Barlow Semi Condensed. ZeepSDK shares one Imui text drawer between every mod, so the font is
///     lent to it only while ATH draws: <see cref="Push" /> swaps it in, <see cref="Pop" /> back out.
/// </summary>
public static class UiFont
{
	private const string _resource = "AuthorTimeHunting.MenuFont.ttf";

	private const string _fileName = "AuthorTimeHunting-MenuFont.ttf";

	private static UiFontFields _fields;

	private static ImTextDrawer _drawer;

	private static bool _tried;

	private static bool _pushed;

	/// <summary>Draws the text from here on in ATH's font, until <see cref="Pop" />. Without it, nothing changes.</summary>
	public static void Push(ImGui gui)
	{
		ImTextDrawer drawer = Drawer(gui);

		if (drawer == null)
		{
			return;
		}

		_fields.Swap(gui.TextDrawer, drawer);

		ImCanvasSettings settings = gui.Canvas.GetActiveSettingsCopy();
		settings.FontTex = gui.TextDrawer.FontAtlas;
		gui.Canvas.PushSettings(settings);
		_pushed = true;
	}

	/// <summary>Gives the shared text drawer its own font back, and uploads the glyphs ATH added.</summary>
	public static void Pop(ImGui gui)
	{
		if (!_pushed)
		{
			return;
		}

		_pushed = false;
		gui.Canvas.PopSettings();
		_fields.Swap(gui.TextDrawer, _drawer);
		_drawer.ApplyAtlasChanges();
	}

	/// <summary>The drawer that holds ATH's font, loaded on the first ask. Null when it could not be.</summary>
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
		try
		{
			string path = WriteFontFile();

			if (path == null)
			{
				return null;
			}

			_fields = new UiFontFields();

			ImTextDrawer drawer = new(gui.MeshBuffer);
			drawer.LoadFont(new Font(path), Mathf.RoundToInt(gui.TextDrawer.FontRenderSize), ImGlyphRenderMode.Sdf);

			if (drawer.GetCharacterAdvance('A') <= 0f)
			{
				Logger.LogWarning("UiFont: The font loaded without letters, ATH keeps Imui's font.");

				return null;
			}

			_fields.EvenDigits(drawer);

			return drawer;
		}
		catch (Exception e)
		{
			Logger.LogWarning($"UiFont: Could not load the font, ATH keeps Imui's: {e.Message}");

			return null;
		}
	}

	/// <summary>
	///     Unity loads a font only from a file, so the embedded one is written to the cache first. One that is there already
	///     stays: Windows may still have it open, and then it cannot be written again.
	/// </summary>
	private static string WriteFontFile()
	{
		using Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(_resource);

		if (stream == null)
		{
			Logger.LogWarning($"UiFont: '{_resource}' is not in the plugin.");

			return null;
		}

		using MemoryStream font = new();
		stream.CopyTo(font);

		string path = Path.Combine(Paths.CachePath, _fileName);

		if (File.Exists(path) && File.ReadAllBytes(path).SequenceEqual(font.ToArray()))
		{
			return path;
		}

		Directory.CreateDirectory(Paths.CachePath);
		File.WriteAllBytes(path, font.ToArray());

		return path;
	}
}
