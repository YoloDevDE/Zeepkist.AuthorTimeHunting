using System;
using System.Collections.Generic;
using AuthorTimeHunting.UI.Toolkit;
using Imui.Core;

namespace AuthorTimeHunting.Menu;

/// <summary>A rule's row in Quick Edit: close together, with only a button at a changed one that puts the gamemode's own back.</summary>
public class QuickRowStyle : IRuleRowStyle
{
	public T Row<T>(ImGui gui, T value, T standard, Func<T, string> name, Func<T> draw)
	{
		T drawn = value;
		bool reset = UiFields.Resettable(gui, !EqualityComparer<T>.Default.Equals(value, standard), () => drawn = draw());

		return reset ? standard : drawn;
	}
}
