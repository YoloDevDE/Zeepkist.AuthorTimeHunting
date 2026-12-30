namespace AuthorTimeHunting.Entities;

/// <summary>A card in play as a run left behind keeps it.</summary>
public class CardSnapshot
{
	public string Id { get; set; }

	public int FirstLevel { get; set; }

	public int LastLevel { get; set; }
}
