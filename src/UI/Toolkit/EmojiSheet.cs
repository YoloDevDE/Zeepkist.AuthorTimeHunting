using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.TextCore;
using Logger = AuthorTimeHunting.Util.Logger;

namespace AuthorTimeHunting.UI.Toolkit;

/// <summary>One of the game's chat emoji sheets, its glyphs cut out into sprites the mod can draw.</summary>
public class EmojiSheet
{
	/// <summary>
	///     How long to wait before looking for the sheet again while the game has not loaded it. Looking is one of the
	///     most expensive calls Unity has; done every frame, it halves the frame rate.
	/// </summary>
	private const float _searchSeconds = 10f;

	private readonly Dictionary<string, Sprite> _cut = new();

	private readonly string _name;

	private TMP_SpriteAsset _asset;

	private float _nextSearch;

	private bool _reportedMissing;

	public EmojiSheet(string name)
	{
		_name = name;
	}

	/// <summary>
	///     The glyph cut out once. While the sheet is not loaded it is null and asked again next time; a glyph the
	///     loaded sheet does not have stays null, so it is only reported once.
	/// </summary>
	public Sprite Glyph(string glyphName)
	{
		if (_cut.TryGetValue(glyphName, out Sprite done))
		{
			return done;
		}

		Sprite sprite = Cut(glyphName);

		if (_asset == null)
		{
			return null;
		}

		_cut[glyphName] = sprite;

		return sprite;
	}

	private Sprite Cut(string glyphName)
	{
		TMP_SpriteAsset asset = Asset();

		if (asset == null || asset.spriteSheet == null)
		{
			return null;
		}

		TMP_SpriteCharacter character =
			asset.spriteCharacterTable.FirstOrDefault(candidate => candidate.name == glyphName);

		if (character?.glyph == null)
		{
			Logger.LogWarning($"EmojiSheet: '{_name}' has no glyph called '{glyphName}'.");

			return null;
		}

		GlyphRect area = character.glyph.glyphRect;
		Rect rect = new(area.x, area.y, area.width, area.height);

		Sprite sprite = Sprite.Create((Texture2D)asset.spriteSheet, rect, new Vector2(0.5f, 0.5f));

		sprite.hideFlags = HideFlags.HideAndDontSave;

		return sprite;
	}

	/// <summary>The sheet, looked for at most every <see cref="_searchSeconds" /> while it is not loaded.</summary>
	private TMP_SpriteAsset Asset()
	{
		if (_asset != null)
		{
			return _asset;
		}

		if (Time.unscaledTime < _nextSearch)
		{
			return null;
		}

		_nextSearch = Time.unscaledTime + _searchSeconds;
		_asset = Load();

		Report();

		return _asset;
	}

	/// <summary>
	///     The sheet the way TextMeshPro itself gets it for a <c>&lt;sprite&gt;</c> tag: loaded from the sprite asset
	///     folder on first use. Until the chat has shown one of its emoji it is in no list of loaded objects.
	/// </summary>
	private TMP_SpriteAsset Load()
	{
		TMP_SpriteAsset loaded = Resources.Load<TMP_SpriteAsset>(TMP_Settings.defaultSpriteAssetPath + _name);

		if (loaded != null)
		{
			return loaded;
		}

		return Resources.FindObjectsOfTypeAll<TMP_SpriteAsset>()
			.FirstOrDefault(candidate => string.Equals(candidate.name, _name, StringComparison.OrdinalIgnoreCase));
	}

	/// <summary>Says once that the sheet is missing, and when it turns up.</summary>
	private void Report()
	{
		if (_asset != null)
		{
			Logger.LogDebug($"EmojiSheet: Found '{_name}'.");
			return;
		}

		if (_reportedMissing)
		{
			return;
		}

		_reportedMissing = true;
		Logger.LogDebug($"EmojiSheet: '{_name}' is not loaded yet, looking again every {_searchSeconds}s.");
	}
}
