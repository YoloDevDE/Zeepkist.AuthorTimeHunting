using UnityEngine;

namespace AuthorTimeHunting.UI.Views;

/// <summary>One highlight of a finished run, already written out: a title, the number, what it means, and where.</summary>
public class RunAward
{
	public RunAward(string title, string value, string caption, string detail, string levelUid, Color32 colour)
	{
		Title = title;
		Value = value;
		Caption = caption;
		Detail = detail;
		LevelUid = levelUid;
		Colour = colour;
	}

	public string Title { get; }

	public string Value { get; }

	public string Caption { get; }

	/// <summary>The level or author it was earned on, or empty for a count over the whole run.</summary>
	public string Detail { get; }

	/// <summary>The level it was earned on, or empty when it belongs to no single level.</summary>
	public string LevelUid { get; }

	public Color32 Colour { get; }
}
