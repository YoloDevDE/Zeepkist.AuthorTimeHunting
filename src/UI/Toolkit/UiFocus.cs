using System.Collections.Generic;
using AuthorTimeHunting.Util;
using Imui.Controls;
using Imui.Core;
using Rewired;
using RewiredConsts;
using UnityEngine;
using Player = Rewired.Player;

namespace AuthorTimeHunting.UI.Toolkit;

/// <summary>
///     Controller focus for the ATH Menu: the widgets drawn between <see cref="Begin" /> and <see cref="End" />
///     register their rects, the d-pad or stick moves the focus to the nearest one in that direction, and A presses
///     the focused one. Moving the mouse hands the menu back to the pointer.
/// </summary>
public static class UiFocus
{
	/// <summary>How far the stick has to lean before it counts as a push.</summary>
	private const float _deadZone = 0.5f;

	/// <summary>How long a held direction waits before it repeats.</summary>
	private const float _repeatDelay = 0.4f;

	/// <summary>How often a held direction repeats once it does.</summary>
	private const float _repeatRate = 0.12f;

	/// <summary>How far off the stick may point from a widget and still aim at it, in degrees.</summary>
	private const float _aimReach = 50f;

	/// <summary>A sideways step counts double, so the focus prefers the next widget in line.</summary>
	private const float _sidewaysWeight = 2f;

	private const float _ringThickness = 3f;

	private static readonly Dictionary<uint, ImRect> _rects = new();

	private static bool _accept;

	/// <summary>A only counts once it has been let go after the menu opened, or the press that opened it clicks too.</summary>
	private static bool _armed;

	private static bool _drawing;

	private static uint _focused;

	private static Vector2Int _held;

	/// <summary>The widget registered last, for <see cref="FocusLast" />.</summary>
	private static uint _last;

	private static Vector2 _lastMouse;

	/// <summary>Where the stick or the arrow keys lean this frame, both axes at once.</summary>
	private static Vector2 _lean;

	/// <summary>A value row took this frame's sideways push, so the focus stays where it is.</summary>
	private static bool _nudged;

	private static Vector2Int _push;

	private static float _nextRepeat;

	/// <summary>Whether the controller drives the menu right now. Only then is the focus shown and pressed.</summary>
	public static bool Active { get; private set; }

	/// <summary>B was pressed this frame.</summary>
	public static bool Cancelled { get; private set; }

	/// <summary>The menu just opened: start from its first widget and wait for A to be let go.</summary>
	public static void Reset()
	{
		_focused = 0;
		_armed = false;
	}

	/// <summary>Reads the controller for this frame. <paramref name="listening" /> false leaves it all unpressed.</summary>
	public static void Begin(ImGui gui, bool listening)
	{
		_rects.Clear();
		_drawing = true;
		_nudged = false;
		_push = Vector2Int.zero;
		_accept = false;
		_lean = Vector2.zero;
		Cancelled = false;

		ReadMouse(gui);

		if (!listening || !ReInput.isReady)
		{
			return;
		}

		Player player = ReInput.players.GetPlayer(RewiredConsts.Player.Singleplayer);

		_lean = new Vector2(player.GetAxis(Action.Menu_MenuHorizontal),
			player.GetAxis(Action.Menu_MenuVertical));

		ReadButtons(player);
		ReadDirection();
	}

	/// <summary>
	///     Like <see cref="Begin" />, for a ring the stick points into: A does nothing, the focus always shows, and
	///     <paramref name="press" /> presses the focused widget - for the ATH Quick Menu, letting go of respawn.
	/// </summary>
	public static void BeginAiming(ImGui gui, bool press)
	{
		Begin(gui, true);
		_accept = press;
		Active = true;
	}

	/// <summary>Moves the focus by this frame's push and draws the ring around the focused widget.</summary>
	public static void End(ImGui gui)
	{
		_drawing = false;

		if (!_rects.ContainsKey(_focused))
		{
			_focused = First();
		}

		Move();
		ScrollToFocus(gui);
		DrawRing(gui);
	}

	/// <summary>Puts a widget in this frame's focus order. Returns whether it is the focused one.</summary>
	public static bool Register(uint id, ImRect rect)
	{
		if (!_drawing)
		{
			return false;
		}

		_rects[id] = rect;
		_last = id;

		return Active && id == _focused;
	}

	/// <summary>Puts the focus on the widget just registered, for a screen that does not start at its top left.</summary>
	public static void FocusLast()
	{
		_focused = _last;
	}

	/// <summary>
	///     The stick as a pointer out of <paramref name="center" />: the widget lying closest to where it leans takes
	///     the focus, in any direction. Let go, or pointed where nothing is, the focus goes back to the widget in the
	///     middle. Replaces this frame's step.
	/// </summary>
	public static void Aim(Vector2 center)
	{
		_push = Vector2Int.zero;

		if (!_drawing)
		{
			return;
		}

		uint aimed = _lean.magnitude < _deadZone ? 0 : Aimed(center);

		_focused = aimed == 0 ? Middle(center) : aimed;
	}

	/// <summary>Whether A pressed this widget this frame.</summary>
	public static bool Accepted(uint id)
	{
		return _drawing && Active && _accept && id == _focused;
	}

	/// <summary>
	///     Left or right on a value row: -1, 0 or 1. A row that asks takes the push, so it changes the value
	///     instead of moving the focus.
	/// </summary>
	public static int Nudge(uint id)
	{
		if (!_drawing || !Active || id != _focused || _push.x == 0)
		{
			return 0;
		}

		_nudged = true;

		return _push.x;
	}

	private static void ReadMouse(ImGui gui)
	{
		Vector2 mouse = gui.Input.MousePosition;

		if (mouse == _lastMouse)
		{
			return;
		}

		_lastMouse = mouse;
		Active = false;
	}

	private static void ReadButtons(Player player)
	{
		if (!player.GetButton(Action.Menu_MenuAccept))
		{
			_armed = true;
		}

		_accept = _armed && player.GetButtonDown(Action.Menu_MenuAccept);
		Cancelled = player.GetButtonDown(Action.Menu_MenuCancel);

		if (!_accept && !Cancelled)
		{
			return;
		}

		Active = true;
	}

	/// <summary>A fresh push moves at once; held, it waits a moment and then repeats.</summary>
	private static void ReadDirection()
	{
		Vector2Int direction = Direction();

		if (direction == Vector2Int.zero)
		{
			_held = Vector2Int.zero;

			return;
		}

		Active = true;

		if (direction != _held)
		{
			_held = direction;
			_push = direction;
			_nextRepeat = Time.unscaledTime + _repeatDelay;

			return;
		}

		if (Time.unscaledTime < _nextRepeat)
		{
			return;
		}

		_push = direction;
		_nextRepeat = Time.unscaledTime + _repeatRate;
	}

	/// <summary>The stick or d-pad as one of four directions, the axis it leans on most.</summary>
	private static Vector2Int Direction()
	{
		float x = _lean.x;
		float y = _lean.y;

		if (Mathf.Abs(x) < _deadZone && Mathf.Abs(y) < _deadZone)
		{
			return Vector2Int.zero;
		}

		if (Mathf.Abs(x) >= Mathf.Abs(y))
		{
			return new Vector2Int((int)Mathf.Sign(x), 0);
		}

		return new Vector2Int(0, (int)Mathf.Sign(y));
	}

	/// <summary>The widget sitting closest to <paramref name="center" />.</summary>
	private static uint Middle(Vector2 center)
	{
		uint middle = 0;
		float best = float.MaxValue;

		foreach (KeyValuePair<uint, ImRect> candidate in _rects)
		{
			float distance = (candidate.Value.Center - center).sqrMagnitude;

			if (distance >= best)
			{
				continue;
			}

			middle = candidate.Key;
			best = distance;
		}

		return middle;
	}

	/// <summary>The widget whose direction from <paramref name="center" /> is nearest the lean, the middle one aside.</summary>
	private static uint Aimed(Vector2 center)
	{
		uint aimed = 0;
		float best = _aimReach;

		foreach (KeyValuePair<uint, ImRect> candidate in _rects)
		{
			Vector2 toward = candidate.Value.Center - center;
			float angle = Vector2.Angle(toward, _lean);

			if (toward.sqrMagnitude < 1f || angle >= best)
			{
				continue;
			}

			aimed = candidate.Key;
			best = angle;
		}

		return aimed;
	}

	private static void Move()
	{
		Vector2Int push = _nudged ? new Vector2Int(0, _push.y) : _push;

		if (push == Vector2Int.zero || !_rects.TryGetValue(_focused, out ImRect from))
		{
			return;
		}

		uint next = Nearest(from, push);

		if (next == 0)
		{
			return;
		}

		_focused = next;
	}

	private static uint Nearest(ImRect from, Vector2 push)
	{
		uint nearest = 0;
		float best = float.MaxValue;

		foreach (KeyValuePair<uint, ImRect> candidate in _rects)
		{
			float score = Score(from, candidate.Value, push);

			if (score >= best)
			{
				continue;
			}

			nearest = candidate.Key;
			best = score;
		}

		return nearest;
	}

	/// <summary>How far the push has to travel to reach <paramref name="to" />, or MaxValue if it lies behind.</summary>
	private static float Score(ImRect from, ImRect to, Vector2 push)
	{
		Vector2 delta = to.Center - from.Center;
		float along = Vector2.Dot(delta, push);

		if (along <= 1f)
		{
			return float.MaxValue;
		}

		float sideways = Mathf.Abs(push.x * delta.y - push.y * delta.x);

		return along + sideways * _sidewaysWeight;
	}

	/// <summary>The widget at the top left, where a page starts.</summary>
	private static uint First()
	{
		uint first = 0;
		ImRect best = default;

		foreach (KeyValuePair<uint, ImRect> candidate in _rects)
		{
			if (first != 0 && !Before(candidate.Value, best))
			{
				continue;
			}

			first = candidate.Key;
			best = candidate.Value;
		}

		return first;
	}

	private static bool Before(ImRect a, ImRect b)
	{
		if (!Mathf.Approximately(a.Top, b.Top))
		{
			return a.Top > b.Top;
		}

		return a.X < b.X;
	}

	/// <summary>
	///     Scrolls the window so the focused widget is in view, a row clear of the edge, the way a console menu
	///     follows its cursor. Runs inside the window, whose content is a scroll area.
	/// </summary>
	private static void ScrollToFocus(ImGui gui)
	{
		if (!Active || !_rects.TryGetValue(_focused, out ImRect rect))
		{
			return;
		}

		ImRect view = gui.Layout.GetBoundsRect();
		float margin = gui.GetRowHeight();
		Vector2 offset = gui.GetScrollOffset();

		if (rect.H > view.H - margin * 2f)
		{
			return;
		}

		float under = view.Y + margin - rect.Y;

		if (under > 0f)
		{
			gui.SetScrollOffset(new Vector2(offset.x, offset.y + under));
			return;
		}

		float over = rect.Top - (view.Top - margin);

		if (over <= 0f)
		{
			return;
		}

		gui.SetScrollOffset(new Vector2(offset.x, offset.y - over));
	}

	private static void DrawRing(ImGui gui)
	{
		if (!Active || !_rects.TryGetValue(_focused, out ImRect rect))
		{
			return;
		}

		float grow = _ringThickness;
		ImRect ring = new(rect.X - grow, rect.Y - grow, rect.W + grow * 2f, rect.H + grow * 2f);

		gui.Canvas.RectOutline(ring, Color.Style.Surface.White, _ringThickness, Mathf.Min(ring.W, ring.H) * 0.2f);
	}
}
