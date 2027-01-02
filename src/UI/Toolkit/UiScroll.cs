using Imui.Controls;
using Imui.Core;
using Imui.IO.Events;
using Rewired;
using UnityEngine;

namespace AuthorTimeHunting.UI.Toolkit;

/// <summary>
///     A faster mouse wheel for the menus' scroll areas. Imui moves half a text line per notch, which takes a lot of
///     wheel to cross a page; this puts a few lines on top. On a controller the right stick scrolls, like a console
///     menu.
/// </summary>
public static class UiScroll
{
	/// <summary>The text lines a notch adds to Imui's own half line.</summary>
	private const float _extraLines = 3f;

	/// <summary>Imui's own half line a notch, for a list Imui does not scroll.</summary>
	private const float _imuiLines = 0.5f;

	/// <summary>How many text lines a second the right stick scrolls, leaned all the way.</summary>
	private const float _stickLines = 45f;

	/// <summary>How far the right stick has to lean before it scrolls.</summary>
	private const float _deadZone = 0.2f;

	/// <summary>How much of an area's height one step of <see cref="Down" /> is, so nothing is left out between two pictures.</summary>
	private const float _stepShare = 0.7f;

	/// <summary>The last frame a page's own scroll area had something to scroll.</summary>
	private static int _areaScrolledAt = -1;

	/// <summary>How many steps down every area is held, for the pictures of the Screenshot Tour. 0 leaves them alone.</summary>
	public static int Down { get; set; }

	/// <summary>The wheel, the right stick and the focus, for a page with a scroll area of its own. Call it inside, after its rows.</summary>
	public static void Area(ImGui gui, ImRect wheelArea)
	{
		Wheel(gui, wheelArea);
		UiFocus.ScrollArea(gui);
		_areaScrolledAt = CanScroll(gui) ? Time.frameCount : _areaScrolledAt;

		if (!UiFocus.Active)
		{
			return;
		}

		Stick(gui);
	}

	/// <summary>How wide the vertical bar is with its margins.</summary>
	public static float BarWidth(ImGui gui)
	{
		return (int)(gui.Style.Scroll.Size + gui.Style.Scroll.VMargin.Horizontal);
	}

	/// <summary>Whether the scroll area this is called in, or one a page has in it, holds more than it shows.</summary>
	public static bool CanScroll(ImGui gui)
	{
		return _areaScrolledAt == Time.frameCount ||
		       (gui.GetCurrentScope<ImScrollState>().State & ImScrollStateFlag.VerScrollable) != 0;
	}

	/// <summary>
	///     How far the wheel and the right stick move a list this frame, down positive, for a list painted on the
	///     canvas outside any Imui window. The wheel is read from Unity, as Imui only gets it over a window, and moves
	///     as far as it does in a menu's scroll area.
	/// </summary>
	public static float Pull(ImGui gui)
	{
		float line = gui.TextDrawer.GetLineHeightFromFontSize(gui.Style.Layout.TextSize);
		float lean = RightStick();
		float pull = -Input.mouseScrollDelta.y * line * (_extraLines + _imuiLines);

		if (Mathf.Abs(lean) >= _deadZone)
		{
			pull -= lean * line * _stickLines * Time.unscaledDeltaTime;
		}

		return pull;
	}

	/// <summary>
	///     The width of the scroll area as if its vertical bar showed, whether it does or not. Content as wide as the
	///     whole area makes Imui add a horizontal bar beside the vertical one, which takes height, which drops the
	///     vertical bar, and so on every frame: the page shakes.
	/// </summary>
	public static float SteadyWidth(ImGui gui)
	{
		if ((gui.GetCurrentScope<ImScrollState>().State & ImScrollStateFlag.VerBarVisible) != 0)
		{
			return gui.GetLayoutWidth();
		}

		return gui.GetLayoutWidth() - BarWidth(gui);
	}

	/// <summary>
	///     Scrolls by the right stick of the controller used last, faster the further it leans. Call inside the scroll
	///     area, before it ends, on a screen that has the controller.
	/// </summary>
	public static void Stick(ImGui gui)
	{
		float lean = RightStick();

		if (Mathf.Abs(lean) < _deadZone)
		{
			return;
		}

		float line = gui.TextDrawer.GetLineHeightFromFontSize(gui.Style.Layout.TextSize);
		Vector2 offset = gui.GetScrollOffset();

		gui.SetScrollOffset(new Vector2(offset.x, offset.y - lean * line * _stickLines * Time.unscaledDeltaTime));
	}

	/// <summary>Call inside the scroll area, before it ends. Only a wheel turned over <paramref name="area" /> counts.</summary>
	public static void Wheel(ImGui gui, ImRect area)
	{
		ImMouseEvent wheel = gui.Input.MouseEvent;

		if (Down > 0)
		{
			gui.SetScrollOffset(new Vector2(0f, area.H * _stepShare * Down));
			return;
		}

		if (wheel.Type != ImMouseEventType.Scroll || !area.Contains(gui.Input.MousePosition))
		{
			return;
		}

		float line = gui.TextDrawer.GetLineHeightFromFontSize(gui.Style.Layout.TextSize);
		Vector2 offset = gui.GetScrollOffset();

		gui.SetScrollOffset(new Vector2(offset.x, offset.y + wheel.Delta.y * line * _extraLines));
	}

	/// <summary>How far the right stick leans up, -1 to 1. 0 when the controller used last is no gamepad.</summary>
	private static float RightStick()
	{
		if (!ReInput.isReady)
		{
			return 0f;
		}

		Controller controller = ReInput.controllers.GetLastActiveController();

		if (controller == null || controller.type != ControllerType.Joystick)
		{
			return 0f;
		}

		IGamepadTemplate gamepad = controller.GetTemplate<IGamepadTemplate>();

		return gamepad == null ? 0f : gamepad.rightStick.value.y;
	}
}
