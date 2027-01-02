using System;
using Imui.Core;

namespace AuthorTimeHunting.Menu;

/// <summary>How a page draws the row of a rule around its control: the room, the mark of a changed one, the reset button.</summary>
public interface IRuleRowStyle
{
	/// <summary>
	///     Draws the row and returns the rule's value after this frame. <paramref name="standard" /> is what the reset button puts
	///     back, <paramref name="name" /> what a value is called.
	/// </summary>
	T Row<T>(ImGui gui, T value, T standard, Func<T, string> name, Func<T> draw);
}
