using System;
using Imui.Controls;
using Imui.Core;

namespace AuthorTimeHunting.UI.Toolkit;

/// <summary>
///     The list of a dropdown the controller has open: A opens it, up and down mark an option, A takes that one and B
///     closes the list without a change.
/// </summary>
public static class UiPadList
{
	/// <summary>What <see cref="MarkedIn" /> says of a list the controller has not open.</summary>
	private const int _none = -1;

	/// <summary>The dropdown whose list is open, or 0.</summary>
	private static uint _open;

	private static int _marked;

	/// <summary>Whether a list is open, so B closes it and goes nowhere.</summary>
	public static bool IsOpen => _open != 0 && UiFocus.Holds(_open);

	/// <summary>The option marked in this dropdown's list, or -1 while the controller has it not open.</summary>
	public static int MarkedIn(uint id)
	{
		return _open == id ? _marked : _none;
	}

	/// <summary>
	///     Reads the controller for a dropdown, before it is drawn. <paramref name="step" /> says where a push leads from
	///     an option.
	/// </summary>
	/// <returns>The option A took, else <paramref name="chosen" />.</returns>
	public static int Follow(ImGui gui, uint id, int chosen, Func<int, int, int> step)
	{
		bool held = UiFocus.Holds(id);

		if (_open == id && !held)
		{
			Close(gui, id);
			return chosen;
		}

		if (!UiFocus.Accepted(id))
		{
			_marked = held ? step(_marked, UiFocus.HeldStep(id)) : _marked;
			return chosen;
		}

		if (!held)
		{
			Open(gui, id, chosen);
			return chosen;
		}

		Close(gui, id);

		return _marked;
	}

	private static void Open(ImGui gui, uint id, int chosen)
	{
		_open = id;
		_marked = chosen;
		UiFocus.Grip(id);
		Show(gui, id, true);
	}

	private static void Close(ImGui gui, uint id)
	{
		_open = 0;
		UiFocus.Release(id);
		Show(gui, id, false);
	}

	/// <summary>Imui keeps whether a dropdown is open under its id.</summary>
	private static void Show(ImGui gui, uint id, bool open)
	{
		gui.BeginScope<ImDropdownState>(id).Open = open;
		gui.EndScope<ImDropdownState>();
	}
}
