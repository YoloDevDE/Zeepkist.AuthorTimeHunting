using System.Collections.Generic;
using System.Linq;
using AuthorTimeHunting.Util;
using UnityEngine;

namespace AuthorTimeHunting.Community;

/// <summary>Lays out chat and server messages with TextMeshPro tags every player's game can draw: lines, headings and columns.</summary>
public static class ChatTable
{
	public const string LineBreak = "<br>";

	/// <summary>Where a long name is cut, so it stays in its column.</summary>
	private const int _longestName = 14;

	/// <summary>Where the names start behind a place, in percent of the chat's width.</summary>
	private const int _nameColumn = 9;

	/// <summary>Where the names start behind a label.</summary>
	private const int _labelColumn = 41;

	/// <summary>Where the first number behind a label starts, and how far the next ones are apart.</summary>
	private const int _numberColumn = 26;

	private const int _numberStep = 9;

	/// <summary>How far the columns of a grid are apart.</summary>
	private const int _gridStep = 16;

	/// <summary>Where the right half of two tables side by side starts, and where the values of each half are.</summary>
	private const int _rightHalf = 52;

	private const int _halfName = 5;

	private const int _halfValue = 36;

	/// <summary>Ends an underline at the right edge with a character nobody sees.</summary>
	private const string _toRightEdge = "<alpha=#00><pos=96%>|</u>";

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
		return CommunityMessage.Tinted(color, "<u><alpha=#00>|" + _toRightEdge);
	}

	/// <summary>One text on the left and one on the right edge: two lines on top of each other.</summary>
	public static string Row(string left, string right)
	{
		return $"{left}<line-height=0>{LineBreak}<align=right>{right}</align></line-height>";
	}

	/// <summary>"1  Alice  34": a place, who has it and their points.</summary>
	public static string Place(int place, string name, string value)
	{
		Color32 color = place == 1 ? Color.HudZeepkist.Medal.Gold : _dim;

		return Row($"<b>{CommunityMessage.Tinted(color, place.ToString())}</b>{At(_nameColumn)}{name}", Strong(value));
	}

	/// <summary>"Most firsts  Alice  6": what it is, who has it and how many.</summary>
	public static string Labeled(string label, string name, string value)
	{
		return Row($"{CommunityMessage.Tinted(_dim, label)}{At(_labelColumn)}{name}", Strong(value));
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
		string top = string.Concat(headings.Select((heading, index) => At(index * _gridStep) + heading));
		string bottom = string.Concat(values.Select((value, index) => At(index * _gridStep) + value));

		return $"{Underlined(top)}{LineBreak}{bottom}";
	}

	/// <summary>The headings of two tables side by side, with a line under both.</summary>
	public static string HalfHeadings(string left, string right)
	{
		return Underlined($"{left}{At(_rightHalf)}{right}");
	}

	/// <summary>A place in the left or the right one of two tables side by side.</summary>
	public static string HalfPlace(bool right, int place, string name, string value)
	{
		int start = right ? _rightHalf : 0;

		return $"{At(start)}{CommunityMessage.Tinted(_dim, place.ToString())}{At(start + _halfName)}{name}"
		       + At(start + _halfValue) + Strong(value);
	}

	/// <summary><paramref name="name" /> short enough for its column.</summary>
	public static string Short(string name)
	{
		return name.Length <= _longestName ? name : name.Substring(0, _longestName - 2).TrimEnd() + "..";
	}

	private static string Underlined(string text)
	{
		return CommunityMessage.Tinted(_dim, $"<u>{text}{_toRightEdge}");
	}

	private static string Strong(string value)
	{
		return $"<b>{CommunityMessage.Tinted(_text, value)}</b>";
	}

	private static string At(int percent)
	{
		return $"<pos={percent}%>";
	}
}
