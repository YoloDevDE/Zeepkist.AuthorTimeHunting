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
	public ModeDetail(string key, string title, string description, RunSettings settings, Color32 accent,
		Action<ImRect, Color32> symbol)
	{
		Key = key;
		Title = title;
		Description = description;
		Settings = settings;
		Rules = settings == null ? [] : GamemodeRules.Of(settings);
		Trophies = settings == null ? [] : EligibleTrophies.Of(settings);
		Accent = accent;
		Symbol = symbol;
	}

	/// <summary>Which card this is, so that card stays lit while the detail card shows it.</summary>
	public string Key { get; }

	public string Title { get; }

	/// <summary>What the mode is about, with the formatting of <see cref="UiCardText" />, like the rules.</summary>
	public string Description { get; }

	/// <summary>The rules a press starts, or null for a card that opens the setup instead.</summary>
	public RunSettings Settings { get; }

	public IReadOnlyList<string> Rules { get; }

	/// <summary>The trophies a hunt with those rules can earn.</summary>
	public IReadOnlyList<TrophyKind> Trophies { get; }

	/// <summary>Whether the card asks who can join: only a multiplayer hunt has a lobby for others.</summary>
	public bool AsksLobby => Settings != null && Settings.Multiplayer;

	public Color32 Accent { get; }

	/// <summary>Draws the mode's symbol into the square it is given, in the color it is given.</summary>
	public Action<ImRect, Color32> Symbol { get; }

	/// <summary>The mode's own picture for the card, or null for the symbol on its accent.</summary>
	public Texture2D Picture { get; set; }
}
