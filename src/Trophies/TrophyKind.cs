using System.Collections.Generic;
using AuthorTimeHunting.Gamemodes;
using AuthorTimeHunting.UI.Toolkit;

namespace AuthorTimeHunting.Trophies;

/// <summary>One trophy a run can earn: its name, how rare it is and how to get it.</summary>
public class TrophyKind
{
	/// <summary>The tag of a trophy that needs a hunt for a medal or a faster one. The medal stands behind it.</summary>
	public const string MinimumTargetTag = "Minimum Target:";

	public const string RandomTag = "Random Only";

	/// <summary>What a shared picture or text calls a mythic: its name stays for everyone to find.</summary>
	private const string _secretTitle = "???";

	private IReadOnlyList<string> _tags;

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

	/// <summary>A picture its calling card shows in place of the symbol, or null for none.</summary>
	public AthImage SmallArt { get; set; }

	/// <summary>
	///     One of the game's medals or coins its card shows in place of the symbol, like a sticker; null for none.
	/// </summary>
	public UiMedal? Sticker { get; set; }

	/// <summary>Where it can be earned. The recap hands it out nowhere else.</summary>
	public TrophyPlace Place { get; set; }

	/// <summary>The slowest medal a hunt can be for and still earn it, or null for any: with a slower one it is too easy.</summary>
	public HuntMedal? MinimumTarget { get; set; }

	/// <summary>Whether a hunt on a playlist earns it too. Any other needs random levels: a playlist could be picked for it.</summary>
	public bool CountsOnPlaylists { get; set; }

	/// <summary>What its card's tags say of where it can be earned: every limit, or that any hunt earns it.</summary>
	public IReadOnlyList<string> Tags => _tags ??= BuildTags();

	/// <summary>What earns it, as the trophy collection explains it.</summary>
	public string HowTo { get; }

	/// <summary>A fun prize for something that went wrong, handed out after the trophies, the way a party game does.</summary>
	public bool Fun { get; }

	/// <summary>Whether a hunt under these rules can earn it, in multiplayer or alone.</summary>
	public bool CountsIn(bool multiplayer, RunSettings settings)
	{
		if (!CountsOnPlaylists && !settings.RandomPlaylist)
		{
			return false;
		}

		if (MinimumTarget != null && RunSettings.LadderIndex(settings.Goal) > RunSettings.LadderIndex(MinimumTarget.Value))
		{
			return false;
		}

		return Place == TrophyPlace.Everywhere || Place == TrophyPlace.Multiplayer == multiplayer;
	}

	private List<string> BuildTags()
	{
		List<string> tags = [];

		if (Place != TrophyPlace.Everywhere)
		{
			tags.Add(TrophyCatalog.NameOf(Place));
		}

		if (!CountsOnPlaylists)
		{
			tags.Add(RandomTag);
		}

		if (tags.Count == 0)
		{
			tags.Add(TrophyCatalog.NameOf(TrophyPlace.Everywhere));
		}

		return tags;
	}
}
