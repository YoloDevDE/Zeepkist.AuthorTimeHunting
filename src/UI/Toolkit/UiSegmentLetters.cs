using System.Collections.Generic;
using System.Linq;
using Imui.Controls;
using Imui.Core;
using UnityEngine;

namespace AuthorTimeHunting.UI.Toolkit;

/// <summary>
///     Words drawn as a fourteen-segment display, the way an old arcade or a train sign writes them, to go with the
///     digits of <see cref="UiSegments" />. The unlit segments stay out: behind letters they only blur them.
/// </summary>
public static class UiSegmentLetters
{
	/// <summary>
	///     A letter's width, a space's and a colon's, a segment's thickness and the gap between two letters, as shares of the
	///     height.
	/// </summary>
	private const float _letterAspect = 0.55f;

	private const float _spaceAspect = 0.3f;

	private const float _thickness = 0.11f;

	/// <summary>How thick the segments of a name are, which stands out from the words behind it.</summary>
	private const float _boldThickness = 0.17f;

	private const float _spacing = 0.16f;

	/// <summary>How far a segment is pulled in at both ends, as a share of its thickness.</summary>
	private const float _inset = 0.3f;

	/// <summary>
	///     Where each segment runs in a letter, from its bottom left (0, 0) to its top right (1, 1): a to f around it as
	///     on a digit, g and h the middle's halves, then from the middle to the top left, top, top right, bottom left,
	///     bottom and bottom right. o and p are a colon's dots.
	/// </summary>
	private static readonly Dictionary<char, (Vector2 From, Vector2 To)> _segments = new()
	{
		['a'] = (new Vector2(0f, 1f), new Vector2(1f, 1f)),
		['b'] = (new Vector2(1f, 1f), new Vector2(1f, 0.5f)),
		['c'] = (new Vector2(1f, 0.5f), new Vector2(1f, 0f)),
		['d'] = (new Vector2(0f, 0f), new Vector2(1f, 0f)),
		['e'] = (new Vector2(0f, 0.5f), new Vector2(0f, 0f)),
		['f'] = (new Vector2(0f, 1f), new Vector2(0f, 0.5f)),
		['g'] = (new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f)),
		['h'] = (new Vector2(0.5f, 0.5f), new Vector2(1f, 0.5f)),
		['i'] = (new Vector2(0f, 1f), new Vector2(0.5f, 0.5f)),
		['j'] = (new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f)),
		['k'] = (new Vector2(1f, 1f), new Vector2(0.5f, 0.5f)),
		['l'] = (new Vector2(0f, 0f), new Vector2(0.5f, 0.5f)),
		['m'] = (new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0f)),
		['n'] = (new Vector2(1f, 0f), new Vector2(0.5f, 0.5f)),
		['o'] = (new Vector2(0.5f, 0.82f), new Vector2(0.5f, 0.64f)),
		['p'] = (new Vector2(0.5f, 0.36f), new Vector2(0.5f, 0.18f)),
	};

	/// <summary>The lit segments of every character it can write.</summary>
	private static readonly Dictionary<char, string> _characters = new()
	{
		[' '] = "",
		['-'] = "gh",
		[':'] = "op",
		['/'] = "kl",
		['0'] = "abcdef",
		['1'] = "bc",
		['2'] = "abdegh",
		['3'] = "abcdgh",
		['4'] = "bcfgh",
		['5'] = "acdfgh",
		['6'] = "acdefgh",
		['7'] = "abc",
		['8'] = "abcdefgh",
		['9'] = "abcdfgh",
		['A'] = "abcefgh",
		['B'] = "abcdhjm",
		['C'] = "adef",
		['D'] = "abcdjm",
		['E'] = "adefgh",
		['F'] = "aefgh",
		['G'] = "acdefh",
		['H'] = "bcefgh",
		['I'] = "adjm",
		['J'] = "bcde",
		['K'] = "efgkn",
		['L'] = "def",
		['M'] = "bcefik",
		['N'] = "bcefin",
		['O'] = "abcdef",
		['P'] = "abefgh",
		['Q'] = "abcdefn",
		['R'] = "abefghn",
		['S'] = "acdfgh",
		['T'] = "ajm",
		['U'] = "bcdef",
		['V'] = "efkl",
		['W'] = "bcefln",
		['X'] = "ikln",
		['Y'] = "ikm",
		['Z'] = "adkl",
	};

	/// <summary>Whether it has every character of <paramref name="text" />: capitals, digits, spaces, dashes, slashes and colons.</summary>
	public static bool CanWrite(string text)
	{
		return text.All(_characters.ContainsKey);
	}

	/// <summary>
	///     Draws <paramref name="text" /> centered in <paramref name="rect" />, <paramref name="height" /> tall. Its first
	///     <paramref name="boldLetters" /> are bold and in a color of their own.
	/// </summary>
	public static void Draw(
		ImGui gui,
		ImRect rect,
		string text,
		Color32 colour,
		float height,
		int boldLetters,
		Color32 boldColour
	)
	{
		float x = rect.Center.x - Width(text, height) * 0.5f;
		float y = rect.Center.y - height * 0.5f;

		for (int i = 0; i < text.Length; i++)
		{
			bool bold = i < boldLetters;
			float width = CharacterWidth(text[i], height);

			Character(
				gui,
				new ImRect(x, y, width, height),
				text[i],
				bold ? boldColour : colour,
				height * (bold ? _boldThickness : _thickness)
			);
			x += width + height * _spacing;
		}
	}

	/// <summary>How wide <paramref name="text" /> comes out at the given height.</summary>
	public static float Width(string text, float height)
	{
		return text.Sum(character => CharacterWidth(character, height) + height * _spacing) - height * _spacing;
	}

	private static void Character(ImGui gui, ImRect cell, char character, Color32 colour, float thickness)
	{
		ImRect middle = cell.WithPadding(thickness * 0.5f);

		foreach (char name in _characters[character])
		{
			(Vector2 from, Vector2 to) = _segments[name];

			Segment(gui, Point(middle, from), Point(middle, to), colour, thickness);
		}
	}

	private static float CharacterWidth(char character, float height)
	{
		return height * (character is ' ' or ':' ? _spaceAspect : _letterAspect);
	}

	private static Vector2 Point(ImRect cell, Vector2 share)
	{
		return new Vector2(cell.X + cell.W * share.x, cell.Y + cell.H * share.y);
	}

	private static void Segment(ImGui gui, Vector2 from, Vector2 to, Color32 colour, float thickness)
	{
		Vector2 inset = (to - from).normalized * (thickness * _inset);

		gui.Canvas.Line(from + inset, to - inset, colour, thickness);
	}
}
