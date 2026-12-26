using AuthorTimeHunting.RunBar;
using AuthorTimeHunting.UI.Toolkit;
using UnityEngine;

namespace AuthorTimeHunting.Start;

/// <summary>
///     One entry of the Start Window's guide: a symbol, a name, what it does and what it costs. A step of the loop
///     or a rule uses only some of it.
/// </summary>
public class GuideEntry
{
	public GuideEntry(SkipKind skip, UiIcon icon, string name, string effect, string cost, Color32 colour)
	{
		Skip = skip;
		Icon = icon;
		Name = name;
		Effect = effect;
		Cost = cost;
		Colour = colour;
	}

	/// <summary>The Skip button's own picture for this kind of skip. None when <see cref="Icon" /> is the symbol.</summary>
	public SkipKind Skip { get; }

	/// <summary>The symbol when it is not a skip. With neither, the symbol is a dot in <see cref="Colour" />.</summary>
	public UiIcon Icon { get; }

	public string Name { get; }

	public string Effect { get; }

	public string Cost { get; }

	public Color32 Colour { get; }
}
