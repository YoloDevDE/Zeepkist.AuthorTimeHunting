using Imui.Core;
using UnityEngine;

namespace AuthorTimeHunting.UI.Toolkit;

/// <summary>
///     A clock drawn as a seven-segment display, the way a scoreboard or an old stopwatch writes digits. The
///     unlit segments stay faintly visible behind the lit ones.
/// </summary>
public static class UiSegments
{
	/// <summary>A digit's width as a share of its height.</summary>
	private const float _digitAspect = 0.52f;

	/// <summary>A segment's thickness as a share of the digit's height.</summary>
	private const float _thickness = 0.11f;

	/// <summary>The gap between two characters as a share of the digit's height.</summary>
	private const float _spacing = 0.14f;

	/// <summary>How far each segment is pulled in from its neighbors, as a share of its thickness.</summary>
	private const float _inset = 0.18f;

	private const float _colonDot = 1.1f;

	/// <summary>A slash's width as a share of the digit's height.</summary>
	private const float _slashAspect = 0.32f;

	private const int _minus = 0x40;

	/// <summary>Segments a to g as bits 0 to 6: top, top right, bottom right, bottom, bottom left, top left, middle.</summary>
	private static readonly int[] _digits = [0x3F, 0x06, 0x5B, 0x4F, 0x66, 0x6D, 0x7D, 0x07, 0x7F, 0x6F];

	/// <summary>
	///     Draws <paramref name="text" /> centered in <paramref name="rect" />, as tall as the rect allows and narrow
	///     enough to fit it. Digits, colons, dots, slashes, minus and plus signs are drawn; anything else is a gap.
	/// </summary>
	public static void Draw(ImGui gui, ImRect rect, string text, Color32 lit, Color32 unlit)
	{
		float height = Mathf.Min(rect.H, rect.H * rect.W / Mathf.Max(1f, Width(text, rect.H)));
		float x = rect.X + (rect.W - Width(text, height)) * 0.5f;
		float y = rect.Y + (rect.H - height) * 0.5f;

		foreach (char character in text)
		{
			x += Character(gui, character, x, y, height, lit, unlit) + height * _spacing;
		}
	}

	/// <summary>How wide <paramref name="text" /> comes out at the given height.</summary>
	public static float Width(string text, float height)
	{
		float width = 0f;

		foreach (char character in text)
		{
			width += CharacterWidth(character, height) + height * _spacing;
		}

		return Mathf.Max(0f, width - height * _spacing);
	}

	/// <returns>How wide the character was.</returns>
	private static float Character(ImGui gui, char character, float x, float y, float height, Color32 lit,
		Color32 unlit)
	{
		if (character == ':')
		{
			Colon(gui, x, y, height, lit);

			return CharacterWidth(character, height);
		}

		if (character == '.')
		{
			Dot(gui, x, y, height, lit);

			return CharacterWidth(character, height);
		}

		if (character == '/')
		{
			gui.Canvas.Line(new Vector2(x, y), new Vector2(x + height * _slashAspect, y + height), lit, height * _thickness);

			return CharacterWidth(character, height);
		}

		if (character == '+')
		{
			Plus(gui, x, y, height, lit);

			return CharacterWidth(character, height);
		}

		Digit(gui, new ImRect(x, y, height * _digitAspect, height), Mask(character), lit, unlit);

		return CharacterWidth(character, height);
	}

	private static float CharacterWidth(char character, float height)
	{
		return character switch
		{
			':' or '.' => height * _thickness * _colonDot,
			'/' => height * _slashAspect,
			_ => height * _digitAspect
		};
	}

	private static int Mask(char character)
	{
		if (character >= '0' && character <= '9')
		{
			return _digits[character - '0'];
		}

		return character == '-' ? _minus : 0;
	}

	private static void Colon(ImGui gui, float x, float y, float height, Color32 colour)
	{
		Dot(gui, x, y + height * 0.25f, height, colour);
		Dot(gui, x, y + height * 0.7f, height, colour);
	}

	private static void Dot(ImGui gui, float x, float y, float height, Color32 colour)
	{
		float side = height * _thickness * _colonDot;

		gui.Canvas.Rect(new ImRect(x, y, side, side), colour, side * 0.3f);
	}

	/// <summary>A plus as two crossed bars in a digit's cell. No display has one, so it has no unlit segments.</summary>
	private static void Plus(ImGui gui, float x, float y, float height, Color32 colour)
	{
		float width = height * _digitAspect;
		float t = height * _thickness;
		float middle = y + height * 0.5f;

		gui.Canvas.Rect(new ImRect(x, middle - t * 0.5f, width, t), colour, t * 0.2f);
		gui.Canvas.Rect(new ImRect(x + (width - t) * 0.5f, middle - width * 0.5f, t, width), colour, t * 0.2f);
	}

	private static void Digit(ImGui gui, ImRect cell, int mask, Color32 lit, Color32 unlit)
	{
		ImRect[] segments = Segments(cell);

		for (int segment = 0; segment < segments.Length; segment++)
		{
			bool on = (mask & (1 << segment)) != 0;

			gui.Canvas.Rect(segments[segment], on ? lit : unlit, segments[segment].H * 0.2f);
		}
	}

	/// <summary>The seven bars of a digit, in the order of the bits in <see cref="_digits" />. Imui's y runs up.</summary>
	private static ImRect[] Segments(ImRect cell)
	{
		float t = cell.H * _thickness;
		float gap = t * _inset;
		float half = cell.H * 0.5f;
		float across = cell.W - t * 2f - gap * 2f;
		float down = half - t * 1.5f - gap * 2f;

		return
		[
			new ImRect(cell.X + t + gap, cell.Y + cell.H - t, across, t),
			new ImRect(cell.X + cell.W - t, cell.Y + half + t * 0.5f + gap, t, down),
			new ImRect(cell.X + cell.W - t, cell.Y + t + gap, t, down),
			new ImRect(cell.X + t + gap, cell.Y, across, t),
			new ImRect(cell.X, cell.Y + t + gap, t, down),
			new ImRect(cell.X, cell.Y + half + t * 0.5f + gap, t, down),
			new ImRect(cell.X + t + gap, cell.Y + half - t * 0.5f, across, t)
		];
	}
}
