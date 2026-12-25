using System.Collections.Generic;
using Imui.Core;

namespace AuthorTimeHunting.UI.Toolkit;

/// <summary>
///     The game's own menu sounds for the widgets of the ATH menus: a hover when the pointer or the controller reaches
///     one, a click when it is pressed. Off with the game's own menu button sounds.
/// </summary>
public static class UiSounds
{
	private static readonly HashSet<uint> _controls = [];

	private static uint _hovered;

	private static uint _pressed;

	/// <summary>A widget drawn this frame that sounds.</summary>
	public static void Add(uint id)
	{
		_controls.Add(id);
	}

	/// <summary>
	///     Plays what this frame's widgets did, then forgets them. <paramref name="focused" /> is the controller's
	///     widget, 0 while the mouse drives.
	/// </summary>
	public static void Play(ImGui gui, uint focused, bool accepted)
	{
		uint hovered = focused != 0 ? focused : Sounding(gui.GetHoveredControl());
		uint pressed = Sounding(gui.GetActiveControl());

		if (hovered != _hovered && hovered != 0)
		{
			Hover();
		}

		if ((pressed != _pressed && pressed != 0) || accepted)
		{
			Click();
		}

		_hovered = hovered;
		_pressed = pressed;
		_controls.Clear();
	}

	private static uint Sounding(uint id)
	{
		return _controls.Contains(id) ? id : 0;
	}

	private static void Hover()
	{
		if (Muted())
		{
			return;
		}

		Plugin.Instance.Services.Sounds.MenuHover();
	}

	private static void Click()
	{
		if (Muted())
		{
			return;
		}

		Plugin.Instance.Services.Sounds.MenuClick();
	}

	private static bool Muted()
	{
		if (PlayerManager.Instance == null || PlayerManager.Instance.instellingen == null)
		{
			return true;
		}

		return PlayerManager.Instance.instellingen.Settings.audio_disable_menu_buttons;
	}
}
