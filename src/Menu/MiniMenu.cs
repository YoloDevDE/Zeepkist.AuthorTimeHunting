using System;
using AuthorTimeHunting.History;
using AuthorTimeHunting.RunBar;
using AuthorTimeHunting.States;
using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.Util;
using Imui.Controls;
using Imui.Core;
using Imui.Style;
using UnityEngine;
using ZeepSDK.UI;
using Logger = AuthorTimeHunting.Util.Logger;

namespace AuthorTimeHunting.Menu;

/// <summary>
///     The ATH Menu in a window that leaves the level in view: the same pages as tabs, opened from the menu bar. The
///     Hunt Recap is shown in it too, and its Back leads here.
/// </summary>
public class MiniMenu : IZeepGUIDrawer
{
	private const string _windowTitle = "ATH";

	private const string _endRunLabel = "End Run";

	private const float _widthFraction = 0.62f;
	private const float _heightFraction = 0.7f;
	private const float _minWidth = 560f;
	private const float _minHeight = 420f;

	/// <summary>Three columns: four would leave a card too narrow for its tagline.</summary>
	private const int _modeColumns = 3;

	/// <summary>How tall the five run buttons are, in rows.</summary>
	private const float _runTileRows = 2.2f;

	private const ImWindowFlag _windowFlags = ImWindowFlag.NoResizing;

	private static readonly AthMenuPage[] _tabs =
		[AthMenuPage.Root, AthMenuPage.Play, AthMenuPage.History, AthMenuPage.Settings];

	private readonly HistoryPage _history = new();

	private readonly PlayPage _play = new(_modeColumns);

	private readonly SettingsPage _settings = new();

	private bool _mouseOverWindow;

	private AthMenuPage _page;

	/// <summary>Whether the menu is open. The recap opens the window on its own.</summary>
	public bool Visible { get; set; }

	public void OnZeepGUI(ImGui gui)
	{
		UiTheme.Read(gui);

		if (!Visible && !Plugin.Instance.Services.Results.Visible)
		{
			return;
		}

		UiFont.Push(gui);

		try
		{
			Draw(gui);
		}
		catch (Exception e)
		{
			Logger.LogError($"MiniMenu: Draw failed, closing it: {e.Message}\n{e.StackTrace}");
			Close();
		}
		finally
		{
			UiFont.Pop(gui);
		}
	}

	private void Close()
	{
		Visible = false;
		Plugin.Instance.Services.Results.Close();
	}

	private void Draw(ImGui gui)
	{
		ImRect screen = gui.Canvas.SafeScreenRect;
		float width = Mathf.Min(Mathf.Max(screen.W * _widthFraction, _minWidth), screen.W);
		float height = Mathf.Min(Mathf.Max(screen.H * _heightFraction, _minHeight), screen.H);

		ImRect rect = new(screen.Left + (screen.W - width) * 0.5f, screen.Bottom + (screen.H - height) * 0.5f, width,
			height);

		bool open = true;

		ImStyleWindow style = UiWindow.Translucent(gui);
		bool began = gui.BeginWindow(_windowTitle, ref open, ref _mouseOverWindow, rect, _windowFlags);

		gui.Style.Window = style;

		if (!began)
		{
			return;
		}

		try
		{
			DrawContent(gui);
		}
		finally
		{
			gui.EndWindow();
		}

		if (!open)
		{
			Close();
		}
	}

	private void DrawContent(ImGui gui)
	{
		ResultsScreen results = Plugin.Instance.Services.Results;

		if (results.Visible)
		{
			DrawRecap(gui, results);

			return;
		}

		DrawTabs(gui);
		DrawBody(gui);
	}

	/// <summary>The recap under a Back that leaves it for the menu, on the page it was opened from.</summary>
	private void DrawRecap(ImGui gui, ResultsScreen results)
	{
		if (UiWidgets.Back(gui))
		{
			results.Close();
			Visible = true;

			return;
		}

		results.Draw(gui);
	}

	private void DrawTabs(ImGui gui)
	{
		ImRect row = UiMetrics.ButtonRow(gui);

		for (int i = 0; i < _tabs.Length; i++)
		{
			DrawTab(gui, UiWidgets.Column(gui, row, i, _tabs.Length), _tabs[i]);
		}
	}

	/// <summary>The page on screen carries the accent, the others stay grey.</summary>
	private void DrawTab(ImGui gui, ImRect rect, AthMenuPage page)
	{
		Color32 accent = page == _page ? Color.Style.Action.Skip : Color.Style.Action.Restart;

		if (!UiWidgets.IconButton(gui, rect, TabIcon(page), TabLabel(page), accent))
		{
			return;
		}

		Open(page);
	}

	private static UiIcon TabIcon(AthMenuPage page)
	{
		return page switch
		{
			AthMenuPage.Play => UiIcon.Play,
			AthMenuPage.History => UiIcon.Hourglass,
			AthMenuPage.Settings => UiIcon.Sliders,
			_ => UiIcon.Flag
		};
	}

	private static string TabLabel(AthMenuPage page)
	{
		return page switch
		{
			AthMenuPage.Play => "Play",
			AthMenuPage.History => "History",
			AthMenuPage.Settings => "Settings",
			_ => "Home"
		};
	}

	/// <summary>A tab always opens its page fresh: History reads the records again, Play shows the gamemodes.</summary>
	private void Open(AthMenuPage page)
	{
		_play.Reset();
		_history.Refresh();
		_page = page;
	}

	/// <summary>The rest of the window, scrolling on its own so the tabs stay put.</summary>
	private void DrawBody(ImGui gui)
	{
		ImRect body = gui.AddLayoutRect(gui.GetLayoutWidth(), Mathf.Max(gui.GetLayoutHeight(), gui.GetRowHeight()));

		gui.Layout.Push(ImAxis.Vertical, body);

		try
		{
			DrawScrollable(gui, body);
		}
		finally
		{
			gui.Layout.Pop();
		}
	}

	private void DrawScrollable(ImGui gui, ImRect body)
	{
		gui.BeginScrollable();

		try
		{
			DrawPage(gui);
			UiScroll.Wheel(gui, body);
		}
		finally
		{
			gui.EndScrollable();
		}
	}

	private void DrawPage(ImGui gui)
	{
		switch (_page)
		{
			case AthMenuPage.Play:
				DrawPlay(gui);
				return;
			case AthMenuPage.History:
				DrawHistory(gui);
				return;
			case AthMenuPage.Settings:
				DrawSettings(gui);
				return;
			default:
				DrawHome(gui);
				return;
		}
	}

	/// <summary>The run's five buttons while a hunt is on, Quickstart otherwise, and the way to the full menu.</summary>
	private void DrawHome(ImGui gui)
	{
		DrawRunOrQuickstart(gui);
		DrawFullMenu(gui);
	}

	private void DrawRunOrQuickstart(ImGui gui)
	{
		IHuntRun run = Plugin.Instance.Services.RunOverlay.ActiveRun;
		RunHudView view = RunHudView.ForFrame(run);

		if (view != null)
		{
			DrawRunControls(gui, run, view);

			return;
		}

		DrawQuickstart(gui);
	}

	private static void DrawRunControls(ImGui gui, IHuntRun run, RunHudView view)
	{
		float height = gui.GetRowHeight() * _runTileRows;

		ControlPanel.ResumeRow(gui, run, view);

		ImRect row = gui.AddLayoutRectWithSpacing(gui.GetLayoutWidth(), height);

		ControlPanel.Buttons(gui, ControlPanel.Centred(gui, row, height), run, view, _endRunLabel);
	}

	/// <summary>Held, not clicked, like the big menu's Quickstart.</summary>
	private void DrawQuickstart(ImGui gui)
	{
		ImRect row = UiMetrics.ButtonRow(gui);

		if (!UiHold.Button(gui, row, "Hold Quickstart to start a hunt", UiHold.StartSeconds,
			    () => UiWidgets.IconButton(gui, row, UiIcon.Play, "Quickstart", Color.Style.Action.Resume)))
		{
			return;
		}

		Visible = false;
		Plugin.Instance.Services.Menu.Quickstart();
	}

	private void DrawFullMenu(ImGui gui)
	{
		if (!UiWidgets.IconButton(gui, UiMetrics.ButtonRow(gui), UiIcon.Info, "Open Full Menu",
			    Color.Style.Action.Restart))
		{
			return;
		}

		Visible = false;
		Plugin.Instance.Services.Menu.Visible = true;
	}

	/// <summary>The gamemodes, with a Back over the pages behind them: the window has none of its own.</summary>
	private void DrawPlay(ImGui gui)
	{
		if (_play.CanGoBack && UiWidgets.Back(gui))
		{
			_play.GoBack();
			return;
		}

		if (!_play.Draw(gui))
		{
			return;
		}

		Visible = false;
		_play.Start();
	}

	/// <summary>A past run's recap opens in this window, and its Back leads to the History tab.</summary>
	private void DrawHistory(ImGui gui)
	{
		RunReportView picked = _history.Draw(gui);

		if (picked == null)
		{
			return;
		}

		Plugin.Instance.Services.Results.Show(picked, false);
	}

	private void DrawSettings(ImGui gui)
	{
		if (!_settings.Draw(gui))
		{
			return;
		}

		Open(AthMenuPage.History);
	}
}
