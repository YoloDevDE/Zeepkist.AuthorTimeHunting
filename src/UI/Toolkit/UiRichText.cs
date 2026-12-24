using System;
using System.Collections.Generic;
using AuthorTimeHunting.Util;
using Imui.Controls;
using Imui.Core;
using UnityEngine;

namespace AuthorTimeHunting.UI.Toolkit;

/// <summary>
///     Text with its keywords in bold - marked **like this** - broken into lines word by word inside a rect, so a
///     reader can skim from keyword to keyword. A keyword the palette knows takes its color there, and its medal in
///     front of it.
/// </summary>
public class UiRichText
{
	private const string _marker = "**";

	/// <summary>How far the second stroke of a bold word sits beside the first, as a share of the text size.</summary>
	private const float _boldShift = 0.05f;

	/// <summary>The smallest a space may be, as a share of the text size, for a font that measures it as nothing.</summary>
	private const float _minSpace = 0.25f;

	/// <summary>How big a keyword's medal is, as a share of the line.</summary>
	private const float _medalShare = 0.9f;

	private readonly Color32 _colour;

	/// <summary>False to only lay the words out, for <see cref="Height" />.</summary>
	private readonly bool _drawing;

	private readonly ImGui _gui;
	private readonly float _line;

	/// <summary>Each keyword that has a look of its own, by the keyword in lower case.</summary>
	private readonly IReadOnlyDictionary<string, UiKeyword> _palette;

	private readonly ImRect _rect;
	private readonly float _size;
	private readonly float _space;

	private bool _spaced;
	private float _x;
	private float _y;

	private UiRichText(ImGui gui, ImRect rect, float size, Color32 colour, IReadOnlyDictionary<string, UiKeyword> palette,
		bool drawing)
	{
		_gui = gui;
		_colour = colour;
		_palette = palette;
		_drawing = drawing;
		_rect = rect;
		_size = size;
		_line = UiText.LineHeight(gui, size);
		_space = Mathf.Max(UiText.Width(gui, " ", size), size * _minSpace);
		_x = rect.X;
		_y = rect.Top - _line;
	}

	/// <summary>The text from the rect's top down, its plain words in <paramref name="colour" />.</summary>
	public static void Draw(ImGui gui, string text, Color32 colour, ImRect rect, float size,
		IReadOnlyDictionary<string, UiKeyword> palette)
	{
		if (string.IsNullOrEmpty(text))
		{
			return;
		}

		new UiRichText(gui, rect, size, colour, palette, true).WriteAll(text);
	}

	/// <summary>How tall <see cref="Draw" /> comes out when the lines break at <paramref name="width" />.</summary>
	public static float Height(ImGui gui, string text, float width, float size,
		IReadOnlyDictionary<string, UiKeyword> palette)
	{
		if (string.IsNullOrEmpty(text))
		{
			return 0f;
		}

		UiRichText writer = new(gui, new ImRect(0f, 0f, width, 0f), size, default, palette, false);

		writer.WriteAll(text);

		return -writer._y;
	}

	private void WriteAll(string text)
	{
		string[] parts = text.Split([_marker], StringSplitOptions.None);

		for (int part = 0; part < parts.Length; part++)
		{
			WritePart(parts[part], part % 2 == 1);
		}
	}

	/// <summary>A plain stretch in the text's color, or a keyword in its own look, its medal first.</summary>
	private void WritePart(string part, bool bold)
	{
		if (!bold)
		{
			Write(part, _colour, false);
			return;
		}

		if (!_palette.TryGetValue(part.ToLowerInvariant(), out UiKeyword keyword))
		{
			Write(part, Color.Style.Text.Strong, true);
			return;
		}

		WriteMedal(keyword);
		Write(part, keyword.Colour, true);
	}

	/// <summary>One stretch between two markers, word by word. A space in the text stays a space on screen.</summary>
	private void Write(string part, Color32 colour, bool bold)
	{
		string[] words = part.Split(' ');

		for (int word = 0; word < words.Length; word++)
		{
			_spaced |= word > 0;
			WriteWord(words[word], colour, bold);
		}
	}

	/// <summary>A keyword's medal, placed like a word of its own so the keyword follows it on the same line.</summary>
	private void WriteMedal(UiKeyword keyword)
	{
		if (keyword.Medal == null)
		{
			return;
		}

		float size = _line * _medalShare;

		Place(size);

		if (_drawing)
		{
			UiWidgets.Medal(_gui, new ImRect(_x, _y + (_line - size) * 0.5f, size, size), keyword.Medal, keyword.Colour);
		}

		_x += size;
		_spaced = true;
	}

	/// <summary>A word that does not fit the rest of the line starts the next one.</summary>
	private void WriteWord(string word, Color32 colour, bool bold)
	{
		if (word.Length == 0)
		{
			return;
		}

		float width = UiText.Width(_gui, word, _size);

		Place(width);

		if (_drawing)
		{
			Stroke(word, width, colour, bold);
		}

		_x += width;
	}

	/// <summary>Moves to where something this wide goes: after a space, or onto the next line when it does not fit.</summary>
	private void Place(float width)
	{
		float gap = _spaced && _x > _rect.X ? _space : 0f;

		_spaced = false;

		if (_x > _rect.X && _x + gap + width > _rect.Right)
		{
			_x = _rect.X;
			_y -= _line;
			return;
		}

		_x += gap;
	}

	/// <summary>A word in its color: a bold one twice, a hair apart.</summary>
	private void Stroke(string word, float width, Color32 colour, bool bold)
	{
		ImTextSettings settings = new(_size, 0f, 0.5f);
		ImRect rect = new(_x, _y, width + _size, _line);

		_gui.Text(word.AsSpan(), in settings, colour, rect);

		if (!bold)
		{
			return;
		}

		_gui.Text(word.AsSpan(), in settings, colour, new ImRect(rect.X + _size * _boldShift, rect.Y, rect.W, rect.H));
	}
}
