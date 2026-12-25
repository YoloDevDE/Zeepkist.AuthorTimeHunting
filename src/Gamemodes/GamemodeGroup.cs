using System.Collections.Generic;

namespace AuthorTimeHunting.Gamemodes;

/// <summary>A section of preset cards on the Play page, with a heading and a code prefix the presets share.</summary>
public class GamemodeGroup
{
	/// <summary>The group whose presets start a Community Medal Hunt rather than a hunt of your own.</summary>
	public const string MultiplayerId = "multiplayer";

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

	/// <summary>The modes still to come, shown under the presets grayed out, with nothing to press.</summary>
	public IReadOnlyList<string> ComingSoon { get; set; } = [];

	public bool Multiplayer => Id == MultiplayerId;
}
