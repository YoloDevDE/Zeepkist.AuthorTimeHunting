namespace AuthorTimeHunting.UI.Views;

/// <summary>What a block of a guide page is: running text, an example under it, cards, or the chain of skips.</summary>
public enum GuideBlockKind
{
	Paragraph,
	Example,
	Cards,
	Chain
}
