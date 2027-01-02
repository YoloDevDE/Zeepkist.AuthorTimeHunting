using System.Collections.Generic;
using AuthorTimeHunting.Sound;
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

	/// <summary>A sideways step counts double, so the focus prefers the next widget in line.</summary>
	private const float _sidewaysWeight = 2f;

	/// <summary>What being out of line costs: a widget level with the current one always wins over one that is not.</summary>
	private const float _outOfLine = 1000000f;

	/// <summary>How much the distance between centers counts. Only enough to settle a tie between two edges.</summary>
	private const float _centerWeight = 0.01f;

	/// <summary>How many rows the focus keeps clear of a fixed header, so the row above it is nearer than the header.</summary>
	private const float _headerRows = 3f;

	private static readonly Dictionary<uint, ImRect> _rects = new();

	/// <summary>Areas the focus does not leave once it is in them: the d-pad stops at their edge, only B goes out.</summary>
	private static readonly List<ImRect> _fences = [];

	/// <summary>The hotkeys the widgets drawn this frame listen to, each with its word, for the hint bar.</summary>
	private static readonly List<(UiHotkey Key, string Word)> _hotkeys = [];

	/// <summary>Where the focus lands when a move comes into a column from outside: the column's selected row.</summary>
	private static readonly List<(ImRect Area, uint Id)> _entries = [];

	private static bool _accept;

	/// <summary>A is down this frame, pressed after the menu opened: what a held button counts.</summary>
	private static bool _acceptHeld;

	/// <summary>
	///     A widget already took this frame's A. A press that opens a page moves the focus onto the page in the same
	///     frame, and its first widget must not take the same A again.
	/// </summary>
	private static bool _acceptTaken;

	/// <summary>A only counts once it has been let go after the menu opened, or the press that opened it clicks too.</summary>
	private static bool _armed;

	private static bool _drawing;

	private static uint _focused;

	/// <summary>The slider or the open list A took hold of, which the d-pad moves until it is let go, or 0.</summary>
	private static uint _gripped;

	/// <summary>Y was pressed this frame.</summary>
	private static bool _yPressed;

	private static bool _yHeld;

	/// <summary>The widget the window was last scrolled to, so it only follows the focus when that moves.</summary>
	private static uint _scrolledTo;

	/// <summary>The same for a page's own scroll area.</summary>
	private static uint _scrolledAreaTo;

	/// <summary>The next widget to register this frame takes the focus: the top of a page just entered.</summary>
	private static bool _takeNext;

	/// <summary>The widgets drawn right now are the mouse's alone.</summary>
	private static bool _muted;

	/// <summary>The focused widget is no part of what scrolls, so the window does not scroll to it this frame.</summary>
	private static bool _fixed;

	/// <summary>Where the focused widget sat when the last frame ended.</summary>
	private static ImRect _focusedRect;

	/// <summary>Where the focus sat before the last frame's push moved it.</summary>
	private static ImRect _movedFrom;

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

	/// <summary>The game's own menu directions: stick, d-pad and arrow keys, as its menus read them.</summary>
	private static GetMenuInput _menuInput;

	/// <summary>Whether the controller drives the menu right now. Only then is the focus shown and pressed.</summary>
	public static bool Active { get; private set; }

	/// <summary>B was pressed this frame.</summary>
	public static bool Cancelled { get; private set; }

	/// <summary>Whether A holds a slider or an open list, so B lets go of it and does not go back.</summary>
	public static bool Holding => _gripped != 0;

	/// <summary>The focus sits on a value row this frame, so left and right change it.</summary>
	public static bool OnValue { get; private set; }

	/// <summary>LB or RB this frame, or Q or E: -1 for the tab to the left, 1 for the one to the right, else 0.</summary>
	public static int Tab { get; private set; }

	/// <summary>What the widgets drawn so far this frame listen to besides the usual buttons. The hint bar shows it.</summary>
	public static IReadOnlyList<(UiHotkey Key, string Word)> Hotkeys => _hotkeys;

	/// <summary>How many widgets the controller can reach so far this frame.</summary>
	public static int Choices => _rects.Count;

	/// <summary>The controller was used last, not the keyboard or the mouse. B is its way back, so no Back button shows.</summary>
	public static bool PadInUse =>
		ReInput.isReady && ReInput.controllers.GetLastActiveControllerType() == ControllerType.Joystick;

	/// <summary>Whether A pressed this widget this frame.</summary>
	public static bool Accepted(uint id)
	{
		if (!_drawing || !Active || !_accept || _acceptTaken || id != _focused)
		{
			return false;
		}

		_acceptTaken = true;

		return true;
	}

	/// <summary>
	///     Right on a row that leads on: the controller's way into the column next to it, like A. True takes the
	///     push, so the focus does not move as well and the widget it lands on does not see it.
	/// </summary>
	public static bool Advanced(uint id)
	{
		if (!_drawing || !Active || id != _focused || _push.x <= 0)
		{
			return false;
		}

		_push = Vector2Int.zero;

		return true;
	}

	/// <summary>Whether right was pressed on the widget registered last, which takes the push.</summary>
	public static bool AdvancedLast()
	{
		return Advanced(_last);
	}

	/// <summary>
	///     Reads the controller for this frame. Typing in a text field leaves it all unpressed, so Backspace and the
	///     arrow keys stay with the text.
	/// </summary>
	public static void Begin(ImGui gui)
	{
		_rects.Clear();
		_entries.Clear();
		_fences.Clear();
		_hotkeys.Clear();
		_drawing = true;
		_muted = false;
		_fixed = false;
		_nudged = false;
		_push = Vector2Int.zero;
		_accept = false;
		_acceptHeld = false;
		_acceptTaken = false;
		_lean = Vector2.zero;
		_yPressed = false;
		_yHeld = false;
		Cancelled = false;
		OnValue = false;
		Tab = 0;

		ReadMouse(gui);

		if (!ReInput.isReady || Typing(gui))
		{
			return;
		}

		Player player = ReInput.players.GetPlayer(RewiredConsts.Player.Singleplayer);

		_lean = new Vector2(player.GetAxis(Action.Menu_MenuHorizontal), player.GetAxis(Action.Menu_MenuVertical)) + GameLean();

		ReadButtons(player);
		ReadY();
		ReadDirection();
		Tab = Shoulders() + TabKeys();
	}

	/// <summary>Lets go of the text field being typed in, or of the held slider. False when nothing was held.</summary>
	public static bool Drop(ImGui gui)
	{
		if (Typing(gui))
		{
			gui.ResetActiveControl();
			return true;
		}

		bool held = Holding;

		_gripped = 0;

		return held;
	}

	/// <summary>Moves the focus by this frame's push and draws the frame around the focused widget.</summary>
	public static void End(ImGui gui)
	{
		_drawing = false;
		_takeNext = false;

		if (!_rects.ContainsKey(_focused))
		{
			_focused = _focused == 0 ? First() : Closest(_focusedRect.Center);
		}

		_movedFrom = FocusedRect();
		Move();
		LetGo();
		_focusedRect = FocusedRect();
		UiSounds.Play(gui, Active ? _focused : 0, _accept);
		ScrollToFocus(gui, _focused != _scrolledTo && !_fixed, gui.GetRowHeight());
		_scrolledTo = _focused;
		DrawFrame(gui);
	}

	/// <summary>
	///     Makes the widget just registered the one the focus lands on when a move comes into
	///     <paramref name="area" /> from outside, not whichever widget of it is level with the focus.
	/// </summary>
	public static void Entry(ImRect area)
	{
		_entries.Add((area, _last));
	}

	/// <summary>
	///     Keeps the focus inside <paramref name="area" /> once it is in it, for this frame: a page whose edge the
	///     d-pad must not fall off. B still leaves it.
	/// </summary>
	public static void Fence(ImRect area)
	{
		_fences.Add(area);
	}

	/// <summary>Puts the focus on the widget just registered, for a screen that does not start at its top left.</summary>
	public static void FocusLast()
	{
		_focused = _last;
	}

	/// <summary>Puts the focus on the next widget registered this frame: the first one of a page or column drawn next.</summary>
	public static void FocusNext()
	{
		_takeNext = true;
	}

	/// <summary>Whether the controller's focus sat inside this area when the last frame ended: where B steps back from.</summary>
	public static bool FocusedIn(ImRect area)
	{
		return Active && area.Contains(_focusedRect.Center);
	}

	/// <summary>A takes hold of this widget until <see cref="Release" />, B, the mouse or another focus lets it go.</summary>
	public static void Grip(uint id)
	{
		_gripped = id;
	}

	/// <summary>
	///     The same for a slider beside other widgets, which the focus has to get past: only once A took hold of it.
	///     A or B lets go of it again.
	/// </summary>
	public static int HeldNudge(uint id)
	{
		if (Accepted(id))
		{
			_gripped = _gripped == id ? 0 : id;
		}

		return _gripped == id ? Nudge(id) : 0;
	}

	/// <summary>
	///     Up or down on a held list: -1 for the row above, 1 for the one below, else 0. The list takes every push, so the
	///     focus stays on its dropdown.
	/// </summary>
	public static int HeldStep(uint id)
	{
		if (!_drawing || !Active || !Holds(id))
		{
			return 0;
		}

		int step = -_push.y;

		_push = Vector2Int.zero;

		return step;
	}

	/// <summary>Whether Y is down this frame with the focus inside <paramref name="area" />.</summary>
	public static bool HeldY(ImRect area)
	{
		return _drawing && _yHeld && FocusedIn(area);
	}

	/// <summary>The focus is on widgets beside the scrolled page this frame, so the page stays where it is.</summary>
	public static void HoldScroll()
	{
		_fixed = true;
	}

	/// <summary>Whether A is held down this frame on the widget registered last, the one just drawn.</summary>
	public static bool HoldingLast()
	{
		return _acceptHeld && OnLast();
	}

	/// <summary>Whether A holds this widget.</summary>
	public static bool Holds(uint id)
	{
		return _gripped == id;
	}

	/// <summary>A widget listens to the hotkey this frame: the hint bar shows it with the word, once.</summary>
	public static void Listen(UiHotkey key, string word)
	{
		if (!_drawing || _hotkeys.Exists(hotkey => hotkey.Key == key))
		{
			return;
		}

		_hotkeys.Add((key, word));
	}

	/// <summary>
	///     Whether the last frame's push moved the focus into this area from outside it. A focus that only fell
	///     back there, because its widget went away, does not count.
	/// </summary>
	public static bool MovedInto(ImRect area)
	{
		return FocusedIn(area) && !area.Contains(_movedFrom.Center);
	}

	/// <summary>Keeps the controller off the widgets drawn from here on, or lets it back on. The mouse still has them all.</summary>
	public static void Mute(bool muted)
	{
		_muted = muted;
	}

	/// <summary>
	///     Left or right on a value row: -1, 0 or 1. A row that asks takes the push, so it changes the value
	///     instead of moving the focus.
	/// </summary>
	public static int Nudge(uint id)
	{
		if (!_drawing || !Active || id != _focused)
		{
			return 0;
		}

		OnValue = true;

		if (_push.x == 0)
		{
			return 0;
		}

		_nudged = true;

		return _push.x;
	}

	/// <summary>Whether the focus is on the widget registered last.</summary>
	public static bool OnLast()
	{
		return _drawing && Active && _last != 0 && _last == _focused;
	}

	/// <summary>Whether Y was pressed this frame with the focus inside <paramref name="area" />.</summary>
	public static bool PressedY(ImRect area)
	{
		return _drawing && _yPressed && FocusedIn(area);
	}

	/// <summary>Puts a widget in this frame's focus order. Returns whether it is the focused one.</summary>
	public static bool Register(uint id, ImRect rect)
	{
		if (!_drawing)
		{
			return false;
		}

		UiSounds.Add(id);

		if (_muted)
		{
			_last = 0;
			return false;
		}

		_rects[id] = rect;
		_last = id;
		TakeFocus(id);

		return Active && id == _focused;
	}

	public static void Release(uint id)
	{
		_gripped = Holds(id) ? 0 : _gripped;
	}

	/// <summary>The menu just opened: start from its first widget and wait for A to be let go.</summary>
	public static void Reset()
	{
		_focused = 0;
		_gripped = 0;
		_armed = false;
	}

	/// <summary>
	///     Scrolls a page's own scroll area under a fixed header to the focused widget. Call it inside the area, after
	///     its rows. The focus moves at the end of a frame, so this follows one frame later.
	/// </summary>
	public static void ScrollArea(ImGui gui)
	{
		ImRect rect = FocusedRect();
		ImRect view = gui.Layout.GetBoundsRect();
		bool inside = rect.X >= view.X && rect.Right <= view.Right && rect.Y < view.Top;

		ScrollToFocus(gui, inside && _focused != _scrolledAreaTo, gui.GetRowHeight() * _headerRows);
		_scrolledAreaTo = _focused;
	}

	/// <summary>A text field holds the keyboard while it is being typed in.</summary>
	public static bool Typing(ImGui gui)
	{
		return gui.GetActiveControl() != 0 && gui.ActiveControlIs(ImControlFlag.Draggable);
	}

	private static bool Before(ImRect a, ImRect b)
	{
		if (!Mathf.Approximately(a.Top, b.Top))
		{
			return a.Top > b.Top;
		}

		return a.X < b.X;
	}

	/// <summary>B while A holds a slider or a list only lets go of it.</summary>
	private static void CancelHold()
	{
		if (!Cancelled || _gripped == 0)
		{
			return;
		}

		_gripped = 0;
		Cancelled = false;
	}

	/// <summary>The widget nearest to where the focus was: where it goes when its own widget is no longer drawn.</summary>
	private static uint Closest(Vector2 point)
	{
		uint closest = 0;
		float best = float.MaxValue;

		foreach (KeyValuePair<uint, ImRect> candidate in _rects)
		{
			float distance = (candidate.Value.Center - point).sqrMagnitude;

			if (distance >= best)
			{
				continue;
			}

			closest = candidate.Key;
			best = distance;
		}

		return closest;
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

	private static void DrawFrame(ImGui gui)
	{
		if (!Active || !_rects.TryGetValue(_focused, out ImRect rect))
		{
			return;
		}

		Color32 colour = Holding ? Color.Style.Action.Resume : Color.Style.Surface.White;

		UiFocusFrame.Draw(gui, _focused, rect, colour, _acceptHeld);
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

	private static ImRect FocusedRect()
	{
		return _rects.TryGetValue(_focused, out ImRect rect) ? rect : default;
	}

	/// <summary>Where the game's menu directions lean: the stick counts here even where the menu axes leave it out.</summary>
	private static Vector2 GameLean()
	{
		GetMenuInput input = MenuInput();

		if (input == null)
		{
			return Vector2.zero;
		}

		return new Vector2(
			Held(input.GoRightInputAction) - Held(input.GoLeftInputAction),
			Held(input.GoUpInputAction) - Held(input.GoDownInputAction)
		);
	}

	/// <summary>The gamepad layout of the controller used last, or null while that is none.</summary>
	private static IGamepadTemplate Gamepad()
	{
		Controller controller = ReInput.controllers.GetLastActiveController();

		if (controller == null || controller.type != ControllerType.Joystick)
		{
			return null;
		}

		return controller.GetTemplate<IGamepadTemplate>();
	}

	/// <summary>The empty room between two spans, 0 when they overlap.</summary>
	private static float Gap(Vector2 first, Vector2 second)
	{
		return Mathf.Max(0f, Mathf.Max(second.x - first.y, first.x - second.y));
	}

	private static float Held(InputActionGroupScriptableObject group)
	{
		return group != null && group.IsAny() ? 1f : 0f;
	}

	/// <summary>Where a move onto <paramref name="next" /> lands: the entry of a column it comes into from outside.</summary>
	private static uint Landing(ImRect from, uint next)
	{
		Vector2 to = _rects[next].Center;

		foreach ((ImRect area, uint id) in _entries)
		{
			if (!area.Contains(to) || area.Contains(from.Center))
			{
				continue;
			}

			return id;
		}

		return next;
	}

	/// <summary>A held slider or list is let go once the focus leaves it or the mouse takes over.</summary>
	private static void LetGo()
	{
		if (Active && _focused == _gripped)
		{
			return;
		}

		_gripped = 0;
	}

	private static GetMenuInput MenuInput()
	{
		if (_menuInput != null)
		{
			return _menuInput;
		}

		GameObject manager = GameObject.Find("Rewired Input Manager");

		_menuInput = manager != null ? manager.GetComponent<GetMenuInput>() : null;

		return _menuInput;
	}

	private static void Move()
	{
		Vector2Int push = _nudged ? new Vector2Int(0, _push.y) : _push;

		if (push == Vector2Int.zero || !_rects.TryGetValue(_focused, out ImRect from))
		{
			return;
		}

		uint next = Nearest(from, push, _fences.Find(fence => fence.Contains(from.Center)));

		if (next == 0)
		{
			return;
		}

		_focused = Landing(from, next);
	}

	/// <summary>The widget the push reaches first. Inside a fence, only one inside it; a fence of zero size is none.</summary>
	private static uint Nearest(ImRect from, Vector2 push, ImRect fence)
	{
		uint nearest = 0;
		float best = float.MaxValue;

		foreach (KeyValuePair<uint, ImRect> candidate in _rects)
		{
			if (fence.W > 0f && !fence.Contains(candidate.Value.Center))
			{
				continue;
			}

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

	private static void ReadButtons(Player player)
	{
		if (!player.GetButton(Action.Menu_MenuAccept))
		{
			_armed = true;
		}

		_accept = _armed && player.GetButtonDown(Action.Menu_MenuAccept);
		_acceptHeld = _armed && player.GetButton(Action.Menu_MenuAccept);
		Cancelled = player.GetButtonDown(Action.Menu_MenuCancel);

		if (!_accept && !Cancelled)
		{
			return;
		}

		Active = true;
		CancelHold();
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

	private static void ReadY()
	{
		IGamepadTemplate gamepad = Gamepad();

		_yPressed = gamepad != null && gamepad.actionTopRow2.justPressed;
		_yHeld = gamepad != null && gamepad.actionTopRow2.value;
		Active = Active || _yPressed;
	}

	/// <summary>
	///     How far the push has to travel to reach <paramref name="to" />, edge to edge, or MaxValue if it lies
	///     behind. Edges rather than centers, so a wide card next door beats a narrow one diagonally below.
	/// </summary>
	private static float Score(ImRect from, ImRect to, Vector2 push)
	{
		Vector2 delta = to.Center - from.Center;

		if (Vector2.Dot(delta, push) <= 1f)
		{
			return float.MaxValue;
		}

		bool horizontal = Mathf.Abs(push.x) > Mathf.Abs(push.y);
		float along = Gap(Span(from, horizontal), Span(to, horizontal));
		float sideways = Gap(Span(from, !horizontal), Span(to, !horizontal));
		float offCenter = Mathf.Abs(push.x * delta.y - push.y * delta.x);
		float line = sideways > 0f ? _outOfLine : 0f;

		return line + along + sideways * _sidewaysWeight + offCenter * _centerWeight;
	}

	/// <summary>
	///     Scrolls so the focused widget is in view, a row clear of the lower edge and <paramref name="headRoom" /> of the upper, the
	///     way a console menu
	///     follows its cursor - only when the focus <paramref name="moved" />, so the right stick can scroll away
	///     from it. Runs inside the scroll area, like the window's content.
	/// </summary>
	private static void ScrollToFocus(ImGui gui, bool moved, float headRoom)
	{
		if (!moved || !Active || !_rects.TryGetValue(_focused, out ImRect rect))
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

		float over = rect.Top - (view.Top - headRoom);

		if (over <= 0f)
		{
			return;
		}

		gui.SetScrollOffset(new Vector2(offset.x, offset.y - over));
	}

	/// <summary>
	///     LB and RB of the controller used last. The game's menus have no action for them, so they are read off the
	///     controller's gamepad layout.
	/// </summary>
	private static int Shoulders()
	{
		IGamepadTemplate gamepad = Gamepad();

		if (gamepad == null)
		{
			return 0;
		}

		Active = Active || gamepad.leftShoulder1.justPressed || gamepad.rightShoulder1.justPressed;

		return (gamepad.rightShoulder1.justPressed ? 1 : 0) - (gamepad.leftShoulder1.justPressed ? 1 : 0);
	}

	/// <summary>Where the rect starts and ends on one axis, as x and y of the vector.</summary>
	private static Vector2 Span(ImRect rect, bool horizontal)
	{
		return horizontal ? new Vector2(rect.X, rect.X + rect.W) : new Vector2(rect.Y, rect.Y + rect.H);
	}

	/// <summary>Q and E: the keyboard's LB and RB.</summary>
	private static int TabKeys()
	{
		return (Input.GetKeyDown(KeyCode.E) ? 1 : 0) - (Input.GetKeyDown(KeyCode.Q) ? 1 : 0);
	}

	private static void TakeFocus(uint id)
	{
		if (!_takeNext)
		{
			return;
		}

		_takeNext = false;
		_focused = id;
	}
}
