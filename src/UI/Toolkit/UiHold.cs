using System;
using AuthorTimeHunting.Util;
using Imui.Core;
using UnityEngine;

namespace AuthorTimeHunting.UI.Toolkit;

/// <summary>
///     Buttons that act only once held for <see cref="Seconds" />, so a stray click cannot restart or end a hunt. A fill
///     runs along the button while it is held; a click let go sooner says to hold it.
/// </summary>
public static class UiHold
{
	public const float Seconds = 0.6f;

	/// <summary>How much of the white fill shows over the button.</summary>
	private const byte _fillAlpha = 80;

	/// <summary>The button being held, by the id taken right before it, since when, and whether it already acted.</summary>
	private static uint _held;

	private static float _since;

	private static bool _fired;

	/// <summary>
	///     Draws the button with <paramref name="draw" />, which returns whether it was clicked, and returns true the
	///     moment it has been held long enough. A shorter click shows <paramref name="hint" />.
	/// </summary>
	public static bool Button(ImGui gui, ImRect rect, string hint, Func<bool> draw)
	{
		uint id = gui.GetNextControlId();
		bool clicked = draw();

		if (!Input.GetMouseButton(0) || !rect.Contains(gui.Input.MousePosition))
		{
			return Release(id, clicked, hint);
		}

		return Hold(gui, rect, id);
	}

	private static bool Release(uint id, bool clicked, string hint)
	{
		bool fired = _held == id && _fired;

		if (_held == id)
		{
			_held = 0;
			_fired = false;
		}

		if (clicked && !fired)
		{
			FrogNotification.Warn(hint);
		}

		return false;
	}

	private static bool Hold(ImGui gui, ImRect rect, uint id)
	{
		if (_held != id)
		{
			_held = id;
			_since = Time.unscaledTime;
			_fired = false;
		}

		if (_fired)
		{
			return false;
		}

		float progress = Mathf.Clamp01((Time.unscaledTime - _since) / Seconds);

		gui.Canvas.Rect(new ImRect(rect.X, rect.Y, rect.W * progress, rect.H), new Color32(255, 255, 255, _fillAlpha),
			rect.H * 0.2f);

		if (progress < 1f)
		{
			return false;
		}

		_fired = true;

		return true;
	}
}
