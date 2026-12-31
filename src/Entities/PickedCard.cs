namespace AuthorTimeHunting.Entities;

/// <summary>A card the player picked in a hunt, or threw in a duel, as a run left behind and the history keep it.</summary>
public class PickedCard
{
	public string Id { get; set; }

	/// <summary>The number of the level it was picked after.</summary>
	public int Level { get; set; }
}
