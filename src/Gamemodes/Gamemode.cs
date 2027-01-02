using System.Collections.Generic;
using AuthorTimeHunting.UI.Toolkit;

namespace AuthorTimeHunting.Gamemodes;

/// <summary>
///     One way of playing ATH: a name, a few words about it and the rules a run starts with. The presets live in
///     <see cref="GamemodeRegistry" />; a setup that matches none of them is a custom one.
/// </summary>
public class Gamemode
{
	private readonly RunSettings _settings;

	public Gamemode(
		string id,
		string displayName,
		string variant,
		string description,
		string tagline,
		UiIcon icon,
		RunSettings settings
	)
	{
		Id = id;
		DisplayName = displayName;
		Variant = variant;
		CardText = description;
		Description = UiCardText.Plain(description);
		Tagline = tagline;
		Icon = icon;
		_settings = settings;
	}

	public string Id { get; }

	public string DisplayName { get; }

	/// <summary>The end of the mode's preset code, after its group's prefix: "Classic" makes "AuthorTimeHuntClassic".</summary>
	public string Variant { get; }

	/// <summary>What the mode is about as its card has it, with the formatting of <see cref="UiCardText" />.</summary>
	public string CardText { get; }

	/// <summary>The same in one plain line.</summary>
	public string Description { get; }

	/// <summary>A few words under the mode's name on its card.</summary>
	public string Tagline { get; }

	/// <summary>The symbol on the mode's card. None shows the medal the mode hunts instead.</summary>
	public UiIcon Icon { get; }

	public IReadOnlyList<string> Rules => GamemodeRules.Of(_settings);

	/// <summary>A copy of the rules, so a run can never change the mode it started from.</summary>
	public RunSettings CreateSettings()
	{
		return _settings.Copy();
	}
}
