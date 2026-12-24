using System;
using AuthorTimeHunting.Util;
using Imui.Core;
using UnityEngine;

namespace AuthorTimeHunting.UI.Toolkit;

/// <summary>
///     Buttons that act only once held, so a stray click cannot start, restart or end a hunt. A fill runs along the
///     button while it is held; a click let go sooner says to hold it.
/// </summary>
public static class UiHold
{
	public const float Seconds = 0.6f;

	/// <summary>How long Quickstart is held. It starts a whole hunt, so it waits longer than the run's buttons.</summary>
	public const float QuickstartSeconds = 1f;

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
		return Button(gui, rect, hint, Seconds, draw);
	}

	/// <summary>The same, held for <paramref name="seconds" />.</summary>
	public static bool Button(ImGui gui, ImRect rect, string hint, float seconds, Func<bool> draw)
	{
		uint id = gui.GetNextControlId();
		bool clicked = draw();

		return Track(gui, rect, id, clicked, hint, seconds);
	}

	/// <summary>
	///     The hold of a widget drawn already, by the id taken right before it: held with the mouse, or with A while
	///     the controller's focus is on it. Imui counts its ids up, so the widget's own id is the one focus saw last. True the moment it
	///     has been held for <paramref name="seconds" />.
	/// </summary>
	public static bool Track(ImGui gui, ImRect rect, uint id, bool clicked, string hint, float seconds)
	{
		bool mouse = Input.GetMouseButton(0) && rect.Contains(gui.Input.MousePosition);

		if (!mouse && !UiFocus.HoldingLast())
		{
			return Release(id, clicked, hint);
		}

		return Hold(gui, rect, id, seconds);
	}

	/// <summary>A press let go before it acted says to hold it, a click as well as a short A.</summary>
	private static bool Release(uint id, bool clicked, string hint)
	{
		bool held = _held == id;
		bool fired = held && _fired;

		if (held)
		{
			_held = 0;
			_fired = false;
		}

		if ((clicked || held) && !fired)
		{
			FrogNotification.Warn(hint);
		}

		return false;
	}

	private static bool Hold(ImGui gui, ImRect rect, uint id, float seconds)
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

		float progress = Mathf.Clamp01((Time.unscaledTime - _since) / seconds);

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
