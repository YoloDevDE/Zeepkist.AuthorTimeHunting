using AuthorTimeHunting.UI.Toolkit;

namespace AuthorTimeHunting.Cards;

/// <summary>A card a hunt can deal: a good one for a level taken, a bad one for a level lost.</summary>
public class HuntCard(string id, string name, bool good, CardEffect effect, int levels, int chance, UiIcon icon, string text)
{
	/// <summary>How a saved hunt knows the card, so it never changes.</summary>
	public string Id { get; } = id;

	public string Name { get; } = name;

	public bool Good { get; } = good;

	public CardEffect Effect { get; } = effect;

	/// <summary>How many levels the card counts for. 0 is a card that does its work at once.</summary>
	public int Levels { get; } = levels;

	/// <summary>How likely the card is dealt, against the chances of the others.</summary>
	public int Chance { get; } = chance;

	public UiIcon Icon { get; } = icon;

	/// <summary>What it does, with the formatting of <see cref="UiCardText" />.</summary>
	public string Text { get; } = text;

	/// <summary>How long it counts when dealt for that many levels: "At once", "Next level" or "Next 6 levels (x2)".</summary>
	public string Span(int levels)
	{
		if (Effect == CardEffect.DoubleCards)
		{
			return $"Next {CardEffects.DoubledCards} cards";
		}

		string doubled = levels > Levels ? " (x2)" : "";

		return levels switch
		{
			0 => "At once",
			1 => "Next level",
			_ => $"Next {levels} levels{doubled}",
		};
	}
}
