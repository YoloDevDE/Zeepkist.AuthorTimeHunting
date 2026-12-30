using System.Collections.Generic;

namespace AuthorTimeHunting.Gamemodes;

/// <summary>A section of preset cards on the Play page, with a heading and a code prefix the presets share.</summary>
public class GamemodeGroup
{
	public GamemodeGroup(string id, string name, string description, string codePrefix, List<Gamemode> variants)
	{
		Id = id;
		Name = name;
		Description = description;
		CodePrefix = codePrefix;
		Variants = variants;
	}

	public string Id { get; }

	public string Name { get; }

	/// <summary>What the group's presets have in common, for the card beside the categories.</summary>
	public string Description { get; }

	/// <summary>How the code of a preset in this group starts: "AuthorTimeHunt" makes "AuthorTimeHuntClassic".</summary>
	public string CodePrefix { get; }

	public IReadOnlyList<Gamemode> Variants { get; }

	/// <summary>
	///     A multiplayer group's presets in a private lobby, in the order of <see cref="Variants" />. The card beside the
	///     page switches between the two.
	/// </summary>
	public IReadOnlyList<Gamemode> PrivateVariants { get; set; } = [];

	/// <summary>The modes still to come, shown under the presets grayed out, with nothing to press.</summary>
	public IReadOnlyList<string> ComingSoon { get; set; } = [];

	/// <summary>Its presets are duels: Start asks for an opponent first.</summary>
	public bool Duel { get; set; }

	/// <summary>Its presets are hunts with a lobby rather than of your own.</summary>
	public bool Multiplayer { get; set; }
}
