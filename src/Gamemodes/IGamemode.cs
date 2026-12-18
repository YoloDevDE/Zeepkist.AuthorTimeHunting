using System.Collections.Generic;
using AuthorTimeHunting.UI.Toolkit;

namespace AuthorTimeHunting.Gamemodes;

/// <summary>
///     One way of playing ATH: an identity plus the rules a run starts with. Adding a mode is one
///     file implementing this and one line in <see cref="GamemodeRegistry" />.
/// </summary>
public interface IGamemode
{
	string Id { get; }

	string DisplayName { get; }

	string Description { get; }

	/// <summary>A few words under the mode's name on its card.</summary>
	string Tagline { get; }

	/// <summary>The symbol on the mode's card. None shows the medal the mode hunts instead.</summary>
	UiIcon Icon { get; }

	IReadOnlyList<string> Rules { get; }

	RunSettings CreateSettings();
}
