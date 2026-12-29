using System.Collections.Generic;
using UnityEngine;

namespace AuthorTimeHunting.Trophies;

/// <summary>One trophy of a finished run, already written out: a title, the number, what it means, and where.</summary>
public class RunAward
{
	public RunAward(TrophyKind kind, string value, string caption, string detail, IReadOnlyList<string> levelUids,
		Color32 colour)
	{
		Kind = kind;
		Value = value;
		Caption = caption;
		Detail = detail;
		LevelUids = levelUids;
		Colour = colour;
	}

	public TrophyKind Kind { get; }

	public string Title => Kind.Title;

	public string Value { get; }

	public string Caption { get; }

	/// <summary>The level or author it was earned on, or empty for a count over the whole run.</summary>
	public string Detail { get; }

	/// <summary>The levels it was earned on, in the order that matters most first. Empty for none in particular.</summary>
	public IReadOnlyList<string> LevelUids { get; }

	public Color32 Colour { get; }

	public bool Fun => Kind.Fun;

	/// <summary>The trophy as a shared picture or text has it: of a mythic, not even what the run did for it.</summary>
	public RunAward ForSharing()
	{
		return Kind.Tier == TrophyTier.Mythic ? new RunAward(Kind, "Mythic", "a secret trophy", "", [], Colour) : this;
	}
}
