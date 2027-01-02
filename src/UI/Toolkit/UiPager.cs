using System;
using AuthorTimeHunting.Util;
using Imui.Controls;
using Imui.Core;
using UnityEngine;

namespace AuthorTimeHunting.UI.Toolkit;

/// <summary>The page a long list stands on, and the buttons under it that turn to another.</summary>
public class UiPager
{
	private const int _columns = 3;

	private readonly int _perPage;

	private int _page;

	public UiPager(int perPage)
	{
		_perPage = perPage;
	}

	/// <summary>How many rows of the list come before the page.</summary>
	public int First => _page * _perPage;

	/// <summary>Previous and Next with the page between them, only when <paramref name="count" /> rows need more than one page.</summary>
	public void Draw(ImGui gui, int count)
	{
		int pages = Math.Max(1, (count + _perPage - 1) / _perPage);

		_page = Math.Min(_page, pages - 1);

		if (pages == 1)
		{
			return;
		}

		gui.AddSpacing(UiMetrics.Gap(gui));

		ImRect row = UiMetrics.ButtonRow(gui);

		if (UiWidgets.IconButton(
			    gui,
			    UiWidgets.Column(gui, row, 0, _columns),
			    UiIcon.Back,
			    "Previous",
			    Color.Style.Action.Restart,
			    _page > 0
		    ))
		{
			_page--;
		}

		UiText.Centre(
			gui,
			$"Page {_page + 1} of {pages}",
			Color.Style.Text.Muted,
			UiWidgets.Column(gui, row, 1, _columns),
			gui.Style.Layout.TextSize
		);

		if (UiWidgets.IconButton(
			    gui,
			    UiWidgets.Column(gui, row, 2, _columns),
			    UiIcon.Skip,
			    "Next",
			    Color.Style.Action.Restart,
			    _page < pages - 1
		    ))
		{
			_page++;
		}
	}

	/// <summary>Turns to the page the row stands on.</summary>
	public void Show(int row)
	{
		_page = Math.Max(0, row) / _perPage;
	}
}
