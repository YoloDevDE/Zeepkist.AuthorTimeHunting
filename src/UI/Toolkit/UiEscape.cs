using AuthorTimeHunting.Service;
using Imui.Core;
using UnityEngine;

namespace AuthorTimeHunting.UI.Toolkit;

/// <summary>
///     Escape for ATH's windows that leave the game in view. One press closes one window, and the game's pause menu stays
///     shut for it. While a menu of the game or a whole screen of ATH's is up, the key belongs to that.
/// </summary>
public static class UiEscape
{
	/// <summary>The last frame a window waited for the key.</summary>
	private static int _listenedAt = -1;

	private static int _spentAt = -1;

	/// <summary>The last frame the key belonged to something else, whose closing press must not close a window too.</summary>
	private static int _lentAt = -1;

	/// <summary>Whether this frame's press belongs to one of ATH's windows, also before that window was drawn.</summary>
	public static bool Takes => Input.GetKeyDown(KeyCode.Escape) && Time.frameCount - _listenedAt <= 1;

	/// <summary>Asked every frame by a window that is up. True when this press of Escape is the window's.</summary>
	public static bool Pressed(ImGui gui)
	{
		if (GameStateObserver.IsGamePaused || Plugin.Instance.Services.CoversGame)
		{
			_lentAt = Time.frameCount;
			return false;
		}

		if (Time.frameCount - _lentAt <= 1 || UiFocus.Typing(gui) || UiFields.TypingInGame())
		{
			return false;
		}

		_listenedAt = Time.frameCount;

		if (!Input.GetKeyDown(KeyCode.Escape) || _spentAt == Time.frameCount)
		{
			return false;
		}

		_spentAt = Time.frameCount;

		return true;
	}
}
