namespace AuthorTimeHunting.Start;

/// <summary>What a block of a guide page is: a big sentence, running text, an example under it, cards, or a screenshot.</summary>
public enum GuideBlockKind
{
	Lead,
	Paragraph,
	Example,
	Cards,
	Screenshot,
}
