using System;
using System.Collections.Generic;
using AuthorTimeHunting.Gamemodes;
using AuthorTimeHunting.Util;
using UnityEngine;
using Logger = AuthorTimeHunting.Util.Logger;
using Object = UnityEngine.Object;

namespace AuthorTimeHunting.UI.Toolkit;

/// <summary>The game's medals and coins, cut out once into textures of the mod's own.</summary>
public class MedalArt : IDisposable
{
	/// <summary>The side of one copy.</summary>
	private const int _size = 128;

	/// <summary>A coin that is used up.</summary>
	private static readonly Color32 _spent = new(125, 125, 130, 255);

	private readonly Dictionary<UiMedal, Texture2D> _copies = new();

	private readonly AthImage _worldRecord;

	/// <summary>Set once a copy has been attempted and thrown.</summary>
	private bool _failed;

	public MedalArt(AthImage worldRecord)
	{
		_worldRecord = worldRecord;
	}

	public Texture2D Author => Copy(UiMedal.Author, () => GameSprites.AuthorMedal);

	public Texture2D Gold => Copy(UiMedal.Gold, () => GameSprites.GoldMedal);

	public Texture2D Silver => Copy(UiMedal.Silver, () => GameSprites.SilverMedal);

	public Texture2D Bronze => Copy(UiMedal.Bronze, () => GameSprites.BronzeMedal);

	public Texture2D Expert => Copy(UiMedal.Expert, () => EmojiSprites.ExpertMedal);

	public Texture2D Apex => Copy(UiMedal.Apex, () => EmojiSprites.ApexMedal);

	/// <summary>The game's secret medal: the game hands out none for the world record.</summary>
	public Texture2D WorldRecord => Copy(UiMedal.WorldRecord, () => _worldRecord.Sprite);

	/// <summary>In the free skip's blue rather than its own gold, so it does not read as a gold medal.</summary>
	public Texture2D Supercoin => Copy(UiMedal.Supercoin, () => EmojiSprites.Supercoin);

	/// <summary>The same in gray, for free skips that are used up.</summary>
	public Texture2D SpentSupercoin => Copy(UiMedal.SpentSupercoin, () => EmojiSprites.Supercoin);

	public Texture2D Coin => Copy(UiMedal.Coin, () => EmojiSprites.Coin);

	public Texture2D Coin1 => Copy(UiMedal.Coin1, () => EmojiSprites.Coin1);

	public Texture2D Skull => Copy(UiMedal.Skull, () => EmojiSprites.Skull);

	public Texture2D OhNo => Copy(UiMedal.OhNo, () => EmojiSprites.OhNo);

	public Texture2D YannicEyes => Copy(UiMedal.YannicEyes, () => EmojiSprites.YannicEyes);

	public void Dispose()
	{
		foreach (Texture2D copy in _copies.Values)
		{
			Object.Destroy(copy);
		}

		_copies.Clear();
	}

	/// <summary>The coin of a hunt with <paramref name="left" /> free skips left.</summary>
	public Texture2D FreeSkips(int left)
	{
		return left == 0 ? SpentSupercoin : Supercoin;
	}

	public Texture2D Of(UiMedal medal)
	{
		return medal switch
		{
			UiMedal.Author => Author,
			UiMedal.Gold => Gold,
			UiMedal.Silver => Silver,
			UiMedal.Bronze => Bronze,
			UiMedal.Expert => Expert,
			UiMedal.Apex => Apex,
			UiMedal.WorldRecord => WorldRecord,
			UiMedal.Supercoin => Supercoin,
			UiMedal.SpentSupercoin => SpentSupercoin,
			UiMedal.Coin => Coin,
			UiMedal.Coin1 => Coin1,
			UiMedal.YannicEyes => YannicEyes,
			UiMedal.OhNo => OhNo,
			_ => Skull
		};
	}

	public Texture2D Of(HuntMedal medal)
	{
		return Of(PictureOf(medal));
	}

	/// <summary>Which picture stands for a medal of the hunt.</summary>
	public static UiMedal PictureOf(HuntMedal medal)
	{
		return medal switch
		{
			HuntMedal.WorldRecord => UiMedal.WorldRecord,
			HuntMedal.Apex => UiMedal.Apex,
			HuntMedal.Expert => UiMedal.Expert,
			HuntMedal.Author => UiMedal.Author,
			HuntMedal.Silver => UiMedal.Silver,
			HuntMedal.Bronze => UiMedal.Bronze,
			HuntMedal.AnyTime => UiMedal.Coin,
			_ => UiMedal.Gold
		};
	}

	/// <summary>The copy made earlier, or a new one. The sprite is only asked for when there is no copy yet.</summary>
	private Texture2D Copy(UiMedal medal, Func<Sprite> source)
	{
		if (_copies.TryGetValue(medal, out Texture2D done) && done != null)
		{
			return done;
		}

		if (_failed)
		{
			return null;
		}

		Sprite sprite = source();

		if (sprite == null)
		{
			return null;
		}

		Texture2D copy = Cut(sprite);

		if (copy == null)
		{
			return null;
		}

		Recolor(medal, copy);

		_copies[medal] = copy;

		return copy;
	}

	private static void Recolor(UiMedal medal, Texture2D copy)
	{
		switch (medal)
		{
			case UiMedal.Supercoin:
				Paint(copy, Color.HudStyle.Status.FreeSkip);
				break;
			case UiMedal.SpentSupercoin:
				Paint(copy, _spent);
				break;
		}
	}

	private Texture2D Cut(Sprite sprite)
	{
		try
		{
			return Blit(sprite);
		}
		catch (Exception e)
		{
			_failed = true;
			Logger.LogWarning($"MedalArt: The medals stay dots: {e.Message}");

			return null;
		}
	}

	/// <summary>
	///     The blit's scale and offset cut the sprite out of the atlas it shares, and ReadPixels takes the result
	///     back off the GPU into a texture the mod owns.
	/// </summary>
	private static Texture2D Blit(Sprite sprite)
	{
		Rect area = sprite.textureRect;
		Texture source = sprite.texture;

		Vector2 scale = new(area.width / source.width, area.height / source.height);
		Vector2 offset = new(area.x / source.width, area.y / source.height);

		Texture2D copy = new(_size, _size, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave };

		RenderTexture buffer = RenderTexture.GetTemporary(_size, _size, 0, RenderTextureFormat.ARGB32);
		RenderTexture previous = RenderTexture.active;

		try
		{
			Graphics.Blit(source, buffer, scale, offset);
			RenderTexture.active = buffer;
			copy.ReadPixels(new Rect(0f, 0f, _size, _size), 0, 0);
			copy.Apply();
		}
		finally
		{
			RenderTexture.active = previous;
			RenderTexture.ReleaseTemporary(buffer);
		}

		return copy;
	}

	/// <summary>
	///     Every pixel in <paramref name="colour" />, as bright as its brightest channel was, so the shading stays and
	///     the gold goes.
	/// </summary>
	private static void Paint(Texture2D copy, Color32 colour)
	{
		Color32[] pixels = copy.GetPixels32();

		for (int i = 0; i < pixels.Length; i++)
		{
			Color32 pixel = pixels[i];
			float value = Mathf.Max(pixel.r, Mathf.Max(pixel.g, pixel.b)) / 255f;

			pixels[i] = new Color32((byte)(colour.r * value), (byte)(colour.g * value), (byte)(colour.b * value), pixel.a);
		}

		copy.SetPixels32(pixels);
		copy.Apply();
	}
}
