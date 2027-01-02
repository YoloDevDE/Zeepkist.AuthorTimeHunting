using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using AuthorTimeHunting.Util;
using Imui.Core;
using UnityEngine;

namespace AuthorTimeHunting.UI.Toolkit;

/// <summary>
///     The text on a card, a trophy's or a gamemode's, written like Markdown: "# " starts a heading and "-# " an aside, a
///     **keyword**
///     stands out, and a **value|time** takes the color of its kind. An aside is slanted, under a line of its own, like the
///     flavor text of a trading card.
/// </summary>
public static class UiCardText
{
	private const string _heading = "# ";
	private const string _aside = "-# ";

	/// <summary>Sizes against the text between them.</summary>
	private const float _headingSize = 1.12f;

	private const float _asideSize = 0.86f;

	/// <summary>The room between two lines, against the text size.</summary>
	private const float _gap = 0.25f;

	/// <summary>The room over an aside, with the line in its middle, and how much of the width the line takes.</summary>
	private const float _asideGap = 0.7f;

	private const float _ruleShare = 0.7f;

	/// <summary>How far the text goes from the default color to the muted one, so the values stand out from it.</summary>
	private const float _grayness = 0.4f;

	private static Dictionary<string, UiKeyword> _palette;

	/// <summary>Whether <see cref="_palette" /> is the one for a light theme.</summary>
	private static bool _light;

	/// <summary>The text from the rect's top down, with a line over an aside. A justified text has its heading in the middle.</summary>
	public static void Draw(ImGui gui, string text, ImRect rect, float size, UiAlign align)
	{
		string[] lines = text.Split('\n');
		float top = rect.Top;

		for (int i = 0; i < lines.Length; i++)
		{
			string line = lines[i];
			float gap = GapOver(lines, i) * size;
			float height = LineHeight(gui, line, rect.W, size);
			ImRect row = new(rect.X, top - gap - height, rect.W, height);

			UiRichText.Draw(
				gui,
				WordsOf(line),
				ColourOf(line),
				row,
				size * SizeOf(line),
				Palette(),
				AlignOf(line, align),
				IsAside(line)
			);
			DrawRule(gui, line, new ImRect(rect.X, row.Top, rect.W, gap));
			top = row.Y;
		}
	}

	/// <summary>
	///     The text size, made smaller until what <paramref name="height" /> says fits into <paramref name="room" />, but
	///     never under <paramref name="smallest" /> of it.
	/// </summary>
	public static float FittedSize(float size, float smallest, float room, Func<float, float> height)
	{
		float fitted = size;

		while (fitted > size * smallest && height(fitted) > room)
		{
			fitted *= 0.95f;
		}

		return fitted;
	}

	/// <summary>How tall <see cref="Draw" /> comes out when the lines break at <paramref name="width" />.</summary>
	public static float Height(ImGui gui, string text, float width, float size)
	{
		string[] lines = text.Split('\n');
		float height = 0f;

		for (int i = 0; i < lines.Length; i++)
		{
			height += GapOver(lines, i) * size + LineHeight(gui, lines[i], width, size);
		}

		return height;
	}

	/// <summary>Whether this line of a text is a heading.</summary>
	public static bool IsHeading(string line)
	{
		return line.StartsWith(_heading, StringComparison.Ordinal);
	}

	/// <summary>The text in one line without any formatting, for a tooltip or the search.</summary>
	public static string Plain(string text)
	{
		string words = Regex.Replace(text, @"\*\*([^*|]+)(\|[^*]+)?\*\*", "$1");
		string line = Regex.Replace(words, "^# (.+)\n", "$1: ");

		return Regex.Replace(line, @"\.?\n(-# )?", ". ");
	}

	private static UiAlign AlignOf(string line, UiAlign align)
	{
		return IsHeading(line) && align == UiAlign.Justified ? UiAlign.Centered : align;
	}

	private static Color32 ColourOf(string line)
	{
		if (IsHeading(line))
		{
			return Color.Style.Text.Strong;
		}

		if (IsAside(line))
		{
			return Color.Style.Text.Muted;
		}

		return Color32.Lerp(Color.Style.Text.Default, Color.Style.Text.Muted, _grayness);
	}

	/// <summary>The line over an aside, in the middle of the <paramref name="gap" /> above it. The first line has no gap.</summary>
	private static void DrawRule(ImGui gui, string line, ImRect gap)
	{
		if (!IsAside(line) || gap.H <= 0f)
		{
			return;
		}

		float width = gap.W * _ruleShare;

		gui.Canvas.Rect(new ImRect(gap.Center.x - width * 0.5f, gap.Center.y, width, 1f), Color.Style.Surface.Outline);
	}

	/// <summary>The room over a line, against the text size.</summary>
	private static float GapOver(string[] lines, int index)
	{
		if (index == 0)
		{
			return 0f;
		}

		return IsAside(lines[index]) ? _asideGap : _gap;
	}

	private static bool IsAside(string line)
	{
		return line.StartsWith(_aside, StringComparison.Ordinal);
	}

	private static float LineHeight(ImGui gui, string line, float width, float size)
	{
		return UiRichText.Height(gui, WordsOf(line), width, size * SizeOf(line), Palette());
	}

	/// <summary>What the kinds of values and the medals look like, built again when the theme turns light or dark.</summary>
	private static Dictionary<string, UiKeyword> Palette()
	{
		if (_palette != null && _light == UiTheme.IsLight)
		{
			return _palette;
		}

		_light = UiTheme.IsLight;
		_palette = new Dictionary<string, UiKeyword>
		{
			["time"] = new(Color.Style.Value.Time, null) { IsValue = true },
			["speed"] = new(Color.Style.Value.Speed, null) { IsValue = true },
			["world record"] = new(Color.Zeepkist.Medal.WorldRecord, null),
			["apex"] = new(Color.Zeepkist.Medal.Apex, null),
			["expert"] = new(Color.Zeepkist.Medal.Expert, null),
			["author"] = new(Color.Zeepkist.Medal.AuthorText, null),
			["author time"] = new(Color.Zeepkist.Medal.AuthorText, null),
			["apex medal"] = new(Color.Zeepkist.Medal.Apex, null),
			["expert medal"] = new(Color.Zeepkist.Medal.Expert, null),
			["gold"] = new(Color.Zeepkist.Medal.Gold, null),
			["silver"] = new(Color.Zeepkist.Medal.Silver, null),
			["bronze"] = new(Color.Zeepkist.Medal.Bronze, null),
			["consolation skip"] = new(Color.Zeepkist.Medal.Gold, null),
			["free skip"] = new(Color.Style.Skip.Free, null),
			["free"] = new(Color.Style.Skip.Free, null),
			["penalty skip"] = new(Color.Style.Status.Bad, null),
			["overtime"] = new(Color.Style.Clock.Overtime, null),
			["warning"] = new(Color.Style.Status.Warning, null),
		};

		return _palette;
	}

	private static float SizeOf(string line)
	{
		if (IsHeading(line))
		{
			return _headingSize;
		}

		return IsAside(line) ? _asideSize : 1f;
	}

	private static string WordsOf(string line)
	{
		if (IsHeading(line))
		{
			return line.Substring(_heading.Length);
		}

		return IsAside(line) ? line.Substring(_aside.Length) : line;
	}
}
