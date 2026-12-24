namespace AuthorTimeHunting.UI.Views;

/// <summary>One block of a guide page: a paragraph, an example, a row or grid of cards, or the chain of skips.</summary>
public class GuideBlock
{
	private GuideBlock(GuideBlockKind kind, string text, GuideEntry[] entries, int columns)
	{
		Kind = kind;
		Text = text;
		Entries = entries;
		Columns = columns;
	}

	public GuideBlockKind Kind { get; }

	/// <summary>The text of a paragraph or an example. Null for cards and the chain.</summary>
	public string Text { get; }

	/// <summary>The cards, or the skips of the chain. Empty for text.</summary>
	public GuideEntry[] Entries { get; }

	/// <summary>How many cards stand side by side.</summary>
	public int Columns { get; }

	public static GuideBlock Paragraph(string text)
	{
		return new GuideBlock(GuideBlockKind.Paragraph, text, [], 1);
	}

	public static GuideBlock Example(string text)
	{
		return new GuideBlock(GuideBlockKind.Example, text, [], 1);
	}

	public static GuideBlock Cards(GuideEntry[] entries, int columns)
	{
		return new GuideBlock(GuideBlockKind.Cards, null, entries, columns);
	}

	public static GuideBlock Chain(GuideEntry[] entries)
	{
		return new GuideBlock(GuideBlockKind.Chain, null, entries, 1);
	}
}
