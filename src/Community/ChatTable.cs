using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using AuthorTimeHunting.Util;
using UnityEngine;

namespace AuthorTimeHunting.Community;

/// <summary>
///     Lays out chat and server messages with TextMeshPro tags every player's game can draw: lines, headings and columns.
///     Columns are in heights of the font, as wide as the chat: the server message's box is nearly as wide as the screen.
/// </summary>
public static class ChatTable
{
	public const string LineBreak = "<br>";

	/// <summary>Where a long name is cut, so it stays in its column, and in one of two tables side by side.</summary>
	public const int LongestName = 12;

	public const int LongestHalfName = 10;

	/// <summary>How wide a character of the game's chat font is at most.</summary>
	private const float _letter = 0.6f;

	/// <summary>The room behind a heading, in letters.</summary>
	private const float _headingGap = 1.3f;

	/// <summary>Where the lines end.</summary>
	private const float _lineEnd = 16.3f;

	private const float _halvesEnd = 20f;

	/// <summary>Where the names start behind a place, and behind a label.</summary>
	private const float _nameColumn = 1.5f;

	private const float _labelColumn = 7f;

	/// <summary>Where the value behind a name starts, and one of several words.</summary>
	private const float _valueColumn = 14.6f;

	private const float _wordsColumn = 12.6f;

	/// <summary>Where the first number behind a label starts, and how far the next ones are apart.</summary>
	private const float _numberColumn = 4.4f;

	private const float _numberStep = 1.5f;

	/// <summary>Where the right one of two tables side by side starts, and where the names and values of each are.</summary>
	private const float _rightHalf = 10.6f;

	private const float _halfName = 1.2f;

	private const float _halfValue = 7.6f;

	private static readonly Color32 _text = Color.HudStyle.Text.Default;

	private static readonly Color32 _dim = Color.HudStyle.Text.Muted;

	/// <summary>A line beside the sender's name, then the heading with its value on the right.</summary>
	public static string Heading(Color32 color, string title, string value)
	{
		return Rule(color) + LineBreak + Row($"<b>{CommunityMessage.Tinted(color, title)}</b>", Strong(value));
	}

	/// <summary>A line to the right edge: underlined characters nobody sees.</summary>
	public static string Rule(Color32 color)
	{
		return CommunityMessage.Tinted(color, "<u><alpha=#00>|" + LineTo(_lineEnd));
	}

	/// <summary>One text on the left and one on the chat's right edge: two lines on top of each other. Not for the server message.</summary>
	public static string Row(string left, string right)
	{
		return $"{left}<line-height=0>{LineBreak}<align=right>{right}</align></line-height>";
	}

	/// <summary>"1  Alice  34": a place, who has it and their points.</summary>
	public static string Place(int place, string name, string value)
	{
		Color32 color = place == 1 ? Color.HudZeepkist.Medal.Gold : _dim;

		return
			$"<b>{CommunityMessage.Tinted(color, place.ToString())}</b>{At(_nameColumn)}{name}{At(_valueColumn)}{Strong(value)}";
	}

	/// <summary>"Most firsts  Alice  6": what it is, who has it and how many.</summary>
	public static string Labeled(string label, string name, string value)
	{
		return $"{CommunityMessage.Tinted(_dim, label)}{At(_labelColumn)}{name}{At(_valueColumn)}{Strong(value)}";
	}

	/// <summary>"The team took ATs  9 of 12": a text and a value of several words behind it.</summary>
	public static string Worded(string text, string value)
	{
		return text + At(_wordsColumn) + Strong(value);
	}

	/// <summary>A label with a number in every column behind it.</summary>
	public static string Numbers(string label, Color32 color, IEnumerable<string> numbers)
	{
		IEnumerable<string> columns = numbers.Select((number, index) => At(_numberColumn + (index * _numberStep)) + number);

		return CommunityMessage.Tinted(_dim, label) + CommunityMessage.Tinted(color, string.Concat(columns));
	}

	/// <summary>Column headings with a line under all of them, every value under its heading.</summary>
	public static string Grid(List<string> headings, List<string> values)
	{
		string top = "";
		string bottom = "";
		float column = 0f;

		for (int i = 0; i < headings.Count; i++)
		{
			top += At(column) + headings[i];
			bottom += At(column) + values[i];
			column += (headings[i].Length + _headingGap) * _letter;
		}

		return $"{Underlined(top, Mathf.Max(column, _lineEnd))}{LineBreak}{bottom}";
	}

	/// <summary>The headings of two tables side by side, with a line under both.</summary>
	public static string HalfHeadings(string left, string right)
	{
		return Underlined($"{left}{At(_rightHalf)}{right}", _halvesEnd);
	}

	/// <summary>A place in the left or the right one of two tables side by side.</summary>
	public static string HalfPlace(bool right, int place, string name, string value)
	{
		float start = right ? _rightHalf : 0;

		return $"{At(start)}{CommunityMessage.Tinted(_dim, place.ToString())}{At(start + _halfName)}{name}"
		       + At(start + _halfValue) + Strong(value);
	}

	/// <summary><paramref name="name" /> in at most <paramref name="longest" /> letters, so it stays in its column.</summary>
	public static string Short(string name, int longest)
	{
		return name.Length <= longest ? name : name.Substring(0, longest - 2).TrimEnd() + "..";
	}

	private static string Underlined(string text, float end)
	{
		return CommunityMessage.Tinted(_dim, $"<u>{text}{LineTo(end)}");
	}

	private static string Strong(string value)
	{
		return $"<b>{CommunityMessage.Tinted(_text, value)}</b>";
	}

	/// <summary>Ends an underline there with a character nobody sees.</summary>
	private static string LineTo(float end)
	{
		return $"<alpha=#00>{At(end)}|</u>";
	}

	private static string At(float heights)
	{
		return $"<pos={heights.ToString("0.#", CultureInfo.InvariantCulture)}em>";
	}
}
