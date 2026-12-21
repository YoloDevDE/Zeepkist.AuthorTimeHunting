using System.Collections.Generic;

namespace AuthorTimeHunting.Gamemodes;

/// <summary>A section of preset cards on the Play page, with a heading and a code prefix the presets share.</summary>
public class GamemodeGroup
{
	public GamemodeGroup(string id, string name, string codePrefix, List<Gamemode> variants)
	{
		Id = id;
		Name = name;
		CodePrefix = codePrefix;
		Variants = variants;
	}

	public string Id { get; }

	public string Name { get; }

	/// <summary>How the code of a preset in this group starts: "AuthorTimeHunt" makes "AuthorTimeHuntClassic".</summary>
	public string CodePrefix { get; }

	public IReadOnlyList<Gamemode> Variants { get; }
}
