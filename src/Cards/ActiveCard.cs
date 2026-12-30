namespace AuthorTimeHunting.Cards;

/// <summary>A card in play, and the levels of the hunt it counts on. Broken levels have no number, so they use none up.</summary>
public class ActiveCard(HuntCard card, int firstLevel, int lastLevel)
{
	public HuntCard Card { get; } = card;

	public int FirstLevel { get; } = firstLevel;

	public int LastLevel { get; } = lastLevel;

	public bool CountsOn(int level)
	{
		return level >= FirstLevel && level <= LastLevel;
	}

	/// <summary>How many levels it still counts on, <paramref name="level" /> included.</summary>
	public int LeftOn(int level)
	{
		return LastLevel - level + 1;
	}
}
