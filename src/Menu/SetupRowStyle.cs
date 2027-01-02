using System;
using Imui.Core;

namespace AuthorTimeHunting.Menu;

/// <summary>A rule's row in Create Gamemode: with room, and the preset's value written under a changed one.</summary>
public class SetupRowStyle : IRuleRowStyle
{
	public T Row<T>(ImGui gui, T value, T standard, Func<T, string> name, Func<T> draw)
	{
		return SetupRows.Resettable(gui, value, standard, name(standard), draw);
	}
}
