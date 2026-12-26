using AuthorTimeHunting.UI.Hud;
using AuthorTimeHunting.UI.Toolkit;

namespace AuthorTimeHunting.UI.Views;

/// <summary>One trophy a run can earn: its name, how rare it is and how to get it.</summary>
public class TrophyKind
{
	/// <summary>What a shared picture or text calls a mythic: its name stays for everyone to find.</summary>
	private const string _secretTitle = "???";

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

	/// <summary>The name on a shared picture or text: the title, or "???" for a mythic.</summary>
	public string SharedTitle => Tier == TrophyTier.Mythic ? _secretTitle : Title;

	public TrophyTier Tier { get; }

	/// <summary>The symbol on its card, so it is known at a glance.</summary>
	public UiIcon Icon { get; }

	/// <summary>A picture its card shows in place of the symbol, or null for none.</summary>
	public AthImage Art { get; set; }

	/// <summary>
	///     One of the game's medals or coins its card shows in place of the symbol, like a sticker; null for none.
	/// </summary>
	public UiMedal? Sticker { get; set; }

	/// <summary>What earns it, as the trophy collection explains it.</summary>
	public string HowTo { get; }

	/// <summary>A fun prize for something that went wrong, handed out after the trophies, the way a party game does.</summary>
	public bool Fun { get; }
}
