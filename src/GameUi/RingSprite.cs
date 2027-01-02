using UnityEngine;

namespace AuthorTimeHunting.GameUi;

/// <summary>
///     A round ring with a faint glow, painted once. Its corners keep their shape while the sides stretch, so it fits a button
///     of any size.
/// </summary>
public static class RingSprite
{
	/// <summary>How much of each side of the picture belongs to the corners, in its pixels.</summary>
	public const int Border = 48;

	private const int _size = 112;

	/// <summary>The ring's outer edge in from the picture's, its corners' radius, and how thick it is. The glow fills the rest.</summary>
	private const float _inset = 14f;

	private const float _radius = 24f;

	private const float _thickness = 6f;

	private const float _glow = 0.35f;

	/// <summary>A warm, soft white.</summary>
	private static readonly Color32 _color = new(244, 236, 222, 255);

	private static Sprite _sprite;

	public static Sprite Get()
	{
		if (_sprite != null)
		{
			return _sprite;
		}

		Texture2D texture = new(_size, _size, TextureFormat.RGBA32, false)
		{
			hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp,
		};

		texture.SetPixels32(Pixels());
		texture.Apply();

		_sprite = Sprite.Create(
			texture,
			new Rect(0f, 0f, _size, _size),
			new Vector2(0.5f, 0.5f),
			100f,
			0,
			SpriteMeshType.FullRect,
			Vector4.one * Border
		);
		_sprite.hideFlags = HideFlags.HideAndDontSave;

		return _sprite;
	}

	/// <summary>Full on the ring, with soft edges, and fading away outside it.</summary>
	private static float AlphaAt(float outside)
	{
		float ring = Mathf.Clamp01(0.5f - outside) * Mathf.Clamp01(outside + _thickness + 0.5f);
		float fade = Mathf.Clamp01(1f - outside / _inset);

		return outside <= 0f ? ring : Mathf.Max(ring, _glow * fade * fade);
	}

	/// <summary>How far a point lies outside the ring's outer edge, or below 0 inside it.</summary>
	private static float OutsideBy(float x, float y)
	{
		float half = _size * 0.5f - _inset - _radius;
		float dx = Mathf.Max(0f, Mathf.Abs(x - _size * 0.5f) - half);
		float dy = Mathf.Max(0f, Mathf.Abs(y - _size * 0.5f) - half);

		return Mathf.Sqrt(dx * dx + dy * dy) - _radius;
	}

	private static Color32[] Pixels()
	{
		Color32[] pixels = new Color32[_size * _size];

		for (int i = 0; i < pixels.Length; i++)
		{
			float alpha = AlphaAt(OutsideBy(i % _size + 0.5f, i / _size + 0.5f));

			pixels[i] = new Color32(_color.r, _color.g, _color.b, (byte)(255f * alpha));
		}

		return pixels;
	}
}
