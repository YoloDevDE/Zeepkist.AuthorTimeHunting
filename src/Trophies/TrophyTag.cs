using System;
using System.Linq;
using AuthorTimeHunting.Gamemodes;
using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.Util;
using Imui.Core;
using UnityEngine;

namespace AuthorTimeHunting.Trophies;

/// <summary>
///     A tag the trophies can be filtered by: a button that goes from not filtering to only trophies with the tag, to
///     only trophies without it, and back.
/// </summary>
public class TrophyTag
{
	private readonly Func<TrophyKind, bool> _has;

	private readonly HuntMedal? _medal;

	private readonly string _name;

	/// <summary>One of the words on a card.</summary>
	public TrophyTag(string name)
	{
		_name = name;
		_has = kind => kind.Tags.Contains(name);
	}

	/// <summary>A medal a trophy has as its minimum target.</summary>
	public TrophyTag(HuntMedal medal)
	{
		_name = RunSettings.LabelOf(medal);
		_medal = medal;
		_has = kind => kind.MinimumTarget == medal;
	}

	/// <summary>Only the trophies with the tag, only the ones without it, or null for both.</summary>
	public bool? Wanted { get; private set; }

	/// <summary>The button. Says whether a click changed the filter.</summary>
	public bool Draw(ImGui gui, ImRect rect)
	{
		bool pressed = UiWidgets.IconButton(gui, rect, Symbol(), _medal == null ? _name : "", Accent());

		DrawMedal(gui, rect);

		if (!pressed)
		{
			return false;
		}

		Wanted = Next();

		return true;
	}

	public bool IsOn(TrophyKind kind)
	{
		return _has(kind);
	}

	public void Reset()
	{
		Wanted = null;
	}

	private Color32 Accent()
	{
		return Wanted switch
		{
			true => Color.Style.Action.Resume,
			false => Color.Style.Action.Stop,
			_ => Color.Style.Action.Off,
		};
	}

	/// <summary>The medal and its short name, right of the symbol.</summary>
	private void DrawMedal(ImGui gui, ImRect rect)
	{
		if (_medal == null)
		{
			return;
		}

		float size = rect.H * 0.7f;
		ImRect medal = new(rect.X + rect.H, rect.Center.y - size * 0.5f, size, size);
		ImRect words = new(medal.Right, rect.Y, rect.Right - medal.Right, rect.H);

		UiWidgets.Medal(gui, medal, Plugin.Instance.Services.Medals.Of(_medal.Value), Color.Style.Surface.White);
		UiText.Centre(
			gui,
			_name,
			Color.Style.Surface.White,
			words,
			UiText.Fit(gui, _name, gui.Style.Layout.TextSize, words.W * 0.85f)
		);
	}

	private bool? Next()
	{
		return Wanted switch
		{
			null => true,
			true => false,
			_ => null,
		};
	}

	private UiIcon Symbol()
	{
		return Wanted switch
		{
			true => UiIcon.Check,
			false => UiIcon.Cross,
			_ => UiIcon.None,
		};
	}
}
