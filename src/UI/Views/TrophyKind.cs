using AuthorTimeHunting.UI.Hud;
using AuthorTimeHunting.UI.Toolkit;

namespace AuthorTimeHunting.UI.Views;

/// <summary>One trophy a run can earn: its name, how rare it is and how to get it.</summary>
public class TrophyKind
{
	public TrophyKind(string title, TrophyTier tier, UiIcon icon, string howTo, bool fun)
	{
		Title = title;
		Tier = tier;
		Icon = icon;
		HowTo = howTo;
		Fun = fun;
	}

	/// <summary>The name on the card. Stored runs and the collection know a trophy by it.</summary>
	public string Title { get; }

	public TrophyTier Tier { get; }

	/// <summary>The symbol on its card, so it is known at a glance.</summary>
	public UiIcon Icon { get; }

	/// <summary>A picture its card shows in place of the symbol, or null for none.</summary>
	public AthImage Art { get; set; }

	/// <summary>What earns it, as the trophy collection explains it.</summary>
	public string HowTo { get; }

	/// <summary>A fun prize for something that went wrong, handed out after the trophies, the way a party game does.</summary>
	public bool Fun { get; }
}
