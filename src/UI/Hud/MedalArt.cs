using System;
using System.Collections.Generic;
using AuthorTimeHunting.Gamemodes;
using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.Util;
using UnityEngine;
using Logger = AuthorTimeHunting.Util.Logger;
using Object = UnityEngine.Object;

namespace AuthorTimeHunting.UI.Hud;

/// <summary>The game's medals and its Supercoin, cut out once into textures of the mod's own.</summary>
public class MedalArt : IDisposable
{
	/// <summary>The side of one copy.</summary>
	private const int _size = 128;

	private readonly Dictionary<UiMedal, Texture2D> _copies = new();

	/// <summary>Set once a copy has been attempted and thrown.</summary>
	private bool _failed;

	public Texture2D Author => Copy(UiMedal.Author, () => GameSprites.AuthorMedal);

	public Texture2D Gold => Copy(UiMedal.Gold, () => GameSprites.GoldMedal);

	public Texture2D Expert => Copy(UiMedal.Expert, () => EmojiSprites.ExpertMedal);

	public Texture2D Apex => Copy(UiMedal.Apex, () => EmojiSprites.ApexMedal);

	/// <summary>
	///     The game has no medal for the world record. GTR marks it with the host's star, so ATH does too; a game
	///     without the star gets the apex medal in red.
	/// </summary>
	public Texture2D WorldRecord => StarOrRedApex();

	/// <summary>In the free skip's blue rather than its own gold, so it does not read as a gold medal.</summary>
	public Texture2D Supercoin => Copy(UiMedal.Supercoin, () => EmojiSprites.Supercoin);

	public void Dispose()
	{
		foreach (Texture2D copy in _copies.Values)
		{
			Object.Destroy(copy);
		}

		_copies.Clear();
	}

	public Texture2D Of(HuntMedal medal)
	{
		return medal switch
		{
			HuntMedal.WorldRecord => WorldRecord,
			HuntMedal.Apex => Apex,
			HuntMedal.Expert => Expert,
			HuntMedal.Author => Author,
			_ => Gold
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

	private Texture2D StarOrRedApex()
	{
		Texture2D star = Copy(UiMedal.HostStar, () => EmojiSprites.HostStar);

		if (star != null)
		{
			return star;
		}

		return Copy(UiMedal.RedApex, () => EmojiSprites.ApexMedal);
	}

	private static void Recolor(UiMedal medal, Texture2D copy)
	{
		switch (medal)
		{
			case UiMedal.Supercoin:
				Paint(copy, Color.HudStyle.Status.FreeSkip);
				break;
			case UiMedal.RedApex:
				Paint(copy, Color.HudStyle.Status.Danger);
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
