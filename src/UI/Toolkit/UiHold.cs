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

	/// <summary>How long a button that starts something is held: a hunt, a level, the HUD Editor. Longer than the run's buttons.</summary>
	public const float StartSeconds = 1f;

	/// <summary>How much of the white fill shows over the button.</summary>
	private const byte _fillAlpha = 80;

	/// <summary>What opens the words for what a hint's button does: "Hold Start Hunt" to "start it".</summary>
	private const string _purpose = " to ";

	/// <summary>The button being held, by the id taken right before it, and since when.</summary>
	private static uint _held;

	private static float _since;

	/// <summary>Whether the press acted already. It is spent then, also for a button that takes the first one's place.</summary>
	private static bool _fired;

	/// <summary>The last frame a button was held in, which tells one press from the next.</summary>
	private static int _heldFrame;

	/// <summary>The button under the pointer or the focus this frame, and the frame it was there last.</summary>
	private static string _pointed;

	private static int _pointedFrame;

	/// <summary>"Hold Start Hunt" while the pointer or the focus is on such a button, else null.</summary>
	public static string Pointed => _pointedFrame == Time.frameCount ? _pointed : null;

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

	/// <summary>The screen's <see cref="Menu.ButtonHints" /> say what to hold while the button is <paramref name="pointed" /> at.</summary>
	public static void Mention(string hint, bool pointed)
	{
		if (!pointed || hint == null)
		{
			return;
		}

		int purpose = hint.IndexOf(_purpose, StringComparison.Ordinal);

		_pointed = purpose < 0 ? hint : hint.Substring(0, purpose);
		_pointedFrame = Time.frameCount;
	}

	/// <summary>
	///     The hold of a widget drawn already, by the id taken right before it: held with the mouse, or with A while
	///     the controller's focus is on it. Imui counts its ids up, so the widget's own id is the one focus saw last. True the moment it
	///     has been held for <paramref name="seconds" />. Without a <paramref name="hint" /> a shorter press says nothing.
	/// </summary>
	public static bool Track(ImGui gui, ImRect rect, uint id, bool clicked, string hint, float seconds)
	{
		bool under = rect.Contains(gui.Input.MousePosition);
		bool mouse = Input.GetMouseButton(0) && under;

		Mention(hint, UiFocus.PadInUse ? UiFocus.OnLast() : under);

		if (!mouse && !UiFocus.HoldingLast())
		{
			return Release(id, clicked, hint);
		}

		return Hold(gui, rect, id, seconds);
	}

	private static bool Hold(ImGui gui, ImRect rect, uint id, float seconds)
	{
		bool samePress = IsSamePress();

		_heldFrame = Time.frameCount;

		if (_fired && samePress)
		{
			return false;
		}

		if (_held != id || !samePress)
		{
			_held = id;
			_since = Time.unscaledTime;
			_fired = false;
		}

		float progress = Mathf.Clamp01((Time.unscaledTime - _since) / seconds);

		gui.Canvas.Rect(
			new ImRect(rect.X, rect.Y, rect.W * progress, rect.H),
			new Color32(255, 255, 255, _fillAlpha),
			rect.H * 0.2f
		);

		if (progress < 1f)
		{
			return false;
		}

		_fired = true;

		return true;
	}

	private static bool IsSamePress()
	{
		return Time.frameCount - _heldFrame <= 1;
	}

	/// <summary>A press let go before it acted says to hold it, a click as well as a short A.</summary>
	private static bool Release(uint id, bool clicked, string hint)
	{
		bool held = _held == id;
		bool fired = _fired && IsSamePress();

		if (held)
		{
			_held = 0;
		}

		if ((clicked || held) && !fired && hint != null)
		{
			FrogNotification.Warn(hint);
		}

		return false;
	}
}
