using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.TextCore;
using Logger = AuthorTimeHunting.Util.Logger;

namespace AuthorTimeHunting.UI.Hud;

/// <summary>The game's chat emoji, as sprites the mod can draw.</summary>
public static class EmojiSprites
{
	/// <summary>The game's chat emoji sheet. Every face ATH borrows is on it.</summary>
	private const string _emojiAsset = "Zeepkist2";

	private const string _ohNoGlyph = "OhNo";

	private const string _supercoinGlyph = "Supercoin";

	/// <summary>
	///     How long to wait before looking for the sheet again while the game has not loaded it. Looking is one of the
	///     most expensive calls Unity has; done every frame, it halves the frame rate.
	/// </summary>
	private const float _searchSeconds = 10f;

	private static TMP_SpriteAsset _asset;

	private static float _nextSearch;

	private static bool _reportedMissing;

	private static Sprite _ohNo;

	private static Sprite _supercoin;

	/// <summary>The face this mode makes when a run misses the author time.</summary>
	public static Sprite OhNo
	{
		get
		{
			if (_ohNo != null)
			{
				return _ohNo;
			}

			_ohNo = Cut(_ohNoGlyph);

			return _ohNo;
		}
	}

	/// <summary>The coin a free skip is paid with.</summary>
	public static Sprite Supercoin
	{
		get
		{
			if (_supercoin != null)
			{
				return _supercoin;
			}

			_supercoin = Cut(_supercoinGlyph);

			return _supercoin;
		}
	}

	private static Sprite Cut(string glyphName)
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
			Logger.LogWarning($"EmojiSprites: '{_emojiAsset}' has no glyph called '{glyphName}'.");

			return null;
		}

		GlyphRect area = character.glyph.glyphRect;
		Rect rect = new(area.x, area.y, area.width, area.height);

		Sprite sprite = Sprite.Create((Texture2D)asset.spriteSheet, rect, new Vector2(0.5f, 0.5f));

		sprite.hideFlags = HideFlags.HideAndDontSave;

		return sprite;
	}

	/// <summary>The emoji sheet, looked for at most every <see cref="_searchSeconds" /> while it is not loaded.</summary>
	private static TMP_SpriteAsset Asset()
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
	private static TMP_SpriteAsset Load()
	{
		TMP_SpriteAsset loaded = Resources.Load<TMP_SpriteAsset>(TMP_Settings.defaultSpriteAssetPath + _emojiAsset);

		if (loaded != null)
		{
			return loaded;
		}

		return Resources.FindObjectsOfTypeAll<TMP_SpriteAsset>()
			.FirstOrDefault(candidate => candidate.name == _emojiAsset);
	}

	/// <summary>Says once that the sheet is missing, and when it turns up.</summary>
	private static void Report()
	{
		if (_asset != null)
		{
			Logger.LogInfo($"EmojiSprites: Found '{_emojiAsset}'.");
			return;
		}

		if (_reportedMissing)
		{
			return;
		}

		_reportedMissing = true;
		Logger.LogInfo($"EmojiSprites: '{_emojiAsset}' is not loaded yet, looking again every {_searchSeconds}s.");
	}
}
