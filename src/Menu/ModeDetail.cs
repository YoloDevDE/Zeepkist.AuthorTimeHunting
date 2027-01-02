using System;
using System.Collections.Generic;
using AuthorTimeHunting.Gamemodes;
using AuthorTimeHunting.Trophies;
using AuthorTimeHunting.UI.Toolkit;
using Imui.Core;
using UnityEngine;

namespace AuthorTimeHunting.Menu;

/// <summary>What the Play page's detail card says about the gamemode card under the pointer or the focus.</summary>
public class ModeDetail
{
	/// <summary>The code of the rules <see cref="Rules" /> and <see cref="Trophies" /> were read from.</summary>
	private string _followed;

	public ModeDetail(
		string key,
		string title,
		string description,
		RunSettings settings,
		Color32 accent,
		Action<ImRect, Color32> symbol
	)
	{
		Key = key;
		Title = title;
		Description = description;
		Settings = settings;
		Accent = accent;
		Symbol = symbol;
		Follow();
	}

	/// <summary>Which card this is, so that card stays lit while the detail card shows it.</summary>
	public string Key { get; }

	public string Title { get; }

	/// <summary>The code of the rules as they are right now, over the rules on the Play page. Null without <see cref="Settings" />.</summary>
	public string Code { get; private set; }

	/// <summary>What the mode is about, with the formatting of <see cref="UiCardText" />, like the rules.</summary>
	public string Description { get; }

	/// <summary>The rules a press starts, or null for a card that opens the setup instead.</summary>
	public RunSettings Settings { get; }

	/// <summary>The gamemode's own rules, which a changed one can go back to. Null without <see cref="Settings" />.</summary>
	public RunSettings Standard { get; set; }

	public IReadOnlyList<string> Rules { get; private set; } = [];

	/// <summary>The trophies a hunt with those rules can earn.</summary>
	public IReadOnlyList<TrophyKind> Trophies { get; private set; } = [];

	public Color32 Accent { get; }

	/// <summary>Draws the mode's symbol into the square it is given, in the color it is given.</summary>
	public Action<ImRect, Color32> Symbol { get; }

	/// <summary>The mode's own picture for the card, or null for the symbol on its accent.</summary>
	public Texture2D Picture { get; set; }

	/// <summary>Reads the rules, their code and the trophies from the settings again, once those have changed.</summary>
	public void Follow()
	{
		string code = Settings == null ? null : RuleCode.Of(Settings);

		if (code == _followed)
		{
			return;
		}

		_followed = code;
		Code = Settings == null ? null : Plugin.Instance.Services.Gamemodes.CodeOf(Settings);
		Rules = GamemodeRules.Of(Settings);
		Trophies = EligibleTrophies.Of(Settings);
	}
}
