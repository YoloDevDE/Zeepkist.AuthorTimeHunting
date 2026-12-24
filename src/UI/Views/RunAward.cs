using System.Collections.Generic;
using UnityEngine;

namespace AuthorTimeHunting.UI.Views;

/// <summary>One trophy of a finished run, already written out: a title, the number, what it means, and where.</summary>
public class RunAward
{
	public RunAward(string title, string value, string caption, string detail, IReadOnlyList<string> levelUids,
		Color32 colour, bool fun)
	{
		Title = title;
		Value = value;
		Caption = caption;
		Detail = detail;
		LevelUids = levelUids;
		Colour = colour;
		Fun = fun;
	}

	public string Title { get; }

	public string Value { get; }

	public string Caption { get; }

	/// <summary>The level or author it was earned on, or empty for a count over the whole run.</summary>
	public string Detail { get; }

	/// <summary>The levels it was earned on, in the order that matters most first. Empty for none in particular.</summary>
	public IReadOnlyList<string> LevelUids { get; }

	public Color32 Colour { get; }

	/// <summary>A fun prize for something that went wrong, handed out after the trophies, the way a party game does.</summary>
	public bool Fun { get; }
}
