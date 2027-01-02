using System;
using UnityEngine;

namespace AuthorTimeHunting.Start;

/// <summary>One block of a guide page: a lead, a paragraph, an example, cards, or a screenshot.</summary>
public class GuideBlock
{
	/// <summary>The most cards side by side, unless there are exactly three.</summary>
	private const int _pair = 2;

	private GuideBlock(GuideBlockKind kind, string text, GuideEntry[] entries, int columns, Texture2D picture = null)
	{
		Kind = kind;
		Text = text;
		Entries = entries;
		Columns = columns;
		Picture = picture;
	}

	public GuideBlockKind Kind { get; }

	/// <summary>The text of a lead, a paragraph or an example. Null for anything else.</summary>
	public string Text { get; }

	/// <summary>The cards. Empty for text.</summary>
	public GuideEntry[] Entries { get; }

	/// <summary>How many cards stand side by side.</summary>
	public int Columns { get; }

	/// <summary>The screenshot. Null for anything else.</summary>
	public Texture2D Picture { get; }

	/// <summary>Cards that fill their rows: three side by side, any other number in pairs.</summary>
	public static GuideBlock Cards(GuideEntry[] entries)
	{
		int columns = entries.Length == 3 ? 3 : Math.Min(entries.Length, _pair);

		return new GuideBlock(GuideBlockKind.Cards, null, entries, columns);
	}

	public static GuideBlock Example(string text)
	{
		return new GuideBlock(GuideBlockKind.Example, text, [], 1);
	}

	/// <summary>The sentence a page is about, bigger than the rest.</summary>
	public static GuideBlock Lead(string text)
	{
		return new GuideBlock(GuideBlockKind.Lead, text, [], 1);
	}

	public static GuideBlock Paragraph(string text)
	{
		return new GuideBlock(GuideBlockKind.Paragraph, text, [], 1);
	}

	public static GuideBlock Screenshot(Texture2D picture)
	{
		return new GuideBlock(GuideBlockKind.Screenshot, null, [], 1, picture);
	}
}
