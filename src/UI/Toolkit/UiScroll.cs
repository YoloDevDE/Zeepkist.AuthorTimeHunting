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

	/// <summary>How many text lines a second the right stick scrolls, leaned all the way.</summary>
	private const float _stickLines = 45f;

	/// <summary>How far the right stick has to lean before it scrolls.</summary>
	private const float _deadZone = 0.2f;

	/// <summary>Call inside the scroll area, before it ends. Only a wheel turned over <paramref name="area" /> counts.</summary>
	public static void Wheel(ImGui gui, ImRect area)
	{
		ImMouseEvent wheel = gui.Input.MouseEvent;

		if (wheel.Type != ImMouseEventType.Scroll || !area.Contains(gui.Input.MousePosition))
		{
			return;
		}

		float line = gui.TextDrawer.GetLineHeightFromFontSize(gui.Style.Layout.TextSize);
		Vector2 offset = gui.GetScrollOffset();

		gui.SetScrollOffset(new Vector2(offset.x, offset.y + wheel.Delta.y * line * _extraLines));
	}

	/// <summary>Whether the scroll area this is called in holds more than it shows, so it can scroll.</summary>
	public static bool CanScroll(ImGui gui)
	{
		return (gui.GetCurrentScope<ImScrollState>().State & ImScrollStateFlag.VerScrollable) != 0;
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
