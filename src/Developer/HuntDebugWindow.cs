using System;
using AuthorTimeHunting.Gamemodes;
using AuthorTimeHunting.Service;
using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.Util;
using Imui.Controls;
using Imui.Core;
using Imui.Style;
using UnityEngine;
using ZeepSDK.UI;
using Logger = AuthorTimeHunting.Util.Logger;

namespace AuthorTimeHunting.Developer;

/// <summary>
///     Hunt Debug, for Devmode: a window to move around with everything <see cref="HuntDebug" /> can do to the running hunt.
///     The dash and the X both fold it into a small button, which can be dragged anywhere and opens it again. Only its switch
///     in the settings takes it away.
/// </summary>
public class HuntDebugWindow(ModServices services) : IZeepGUIDrawer
{
	private const string _windowTitle = "Hunt Debug";

	private const float _widthFraction = 0.2f;

	private const float _minWidth = 380f;

	private const float _maxWidth = 520f;

	/// <summary>How tall the window is taken to be before it has been drawn once.</summary>
	private const float _fallbackRows = 22f;

	private static readonly TimeSpan _bigStep = TimeSpan.FromMinutes(5);

	private static readonly TimeSpan _smallStep = TimeSpan.FromMinutes(1);

	private readonly HuntDebug _debug = new(services);

	private readonly UiFoldedWindow _small = new("ATH Hunt Debug Folded", UiIcon.Sliders, 4.5f);

	private float _contentHeight;

	private bool _folded = true;

	private bool _mouseOver;

	public void OnZeepGUI(ImGui gui)
	{
		if (!Developer.ShowHuntDebug)
		{
			return;
		}

		UiTheme.Read(gui);

		try
		{
			Draw(gui);
		}
		catch (Exception e)
		{
			Logger.LogError($"HuntDebugWindow: Draw failed, closing it: {e.Message}\n{e.StackTrace}");
			Developer.SetShowHuntDebug(false);
		}
	}

	/// <summary>Opens the window itself, for the switch in the settings.</summary>
	public void Unfold()
	{
		_folded = false;
	}

	private static bool Button(ImGui gui, ImRect rect, UiIcon icon, string label, Color32 color, bool enabled)
	{
		return UiWidgets.IconButton(gui, rect, icon, label, color, enabled);
	}

	/// <summary>A name, and its count between a button for one less and one for one more.</summary>
	private static void DrawCount(ImGui gui, string label, int count, bool enabled, Action<int> add)
	{
		ImRect row = UiMetrics.ButtonRow(gui);
		Color32 color = enabled ? Color.Style.Text.Default : Color.Style.Text.Muted;

		UiText.Draw(gui, label, color, UiWidgets.Column(gui, row, 0, 2), gui.Style.Layout.TextSize, 0f);

		ImRect right = UiWidgets.Column(gui, row, 1, 2);

		UiText.Centre(
			gui,
			enabled ? count.ToString() : "-",
			color,
			UiWidgets.Column(gui, right, 1, 3),
			gui.Style.Layout.TextSize
		);

		if (Button(gui, UiWidgets.Column(gui, right, 0, 3), UiIcon.None, "-", Color.Style.Action.Stop, enabled))
		{
			add(-1);
		}

		if (!Button(gui, UiWidgets.Column(gui, right, 2, 3), UiIcon.None, "+", Color.Style.Action.Resume, enabled))
		{
			return;
		}

		add(1);
	}

	private void Draw(ImGui gui)
	{
		if (_folded)
		{
			_folded = !_small.Clicked(gui, "Debug");
			return;
		}

		DrawOpen(gui);
	}

	private void DrawClock(ImGui gui)
	{
		UiFields.Group(gui, "CLOCK   in minutes");

		ImRect row = UiMetrics.ButtonRow(gui);

		DrawStep(gui, UiWidgets.Column(gui, row, 0, 4), "-5", -_bigStep, Color.Style.Action.Stop);
		DrawStep(gui, UiWidgets.Column(gui, row, 1, 4), "-1", -_smallStep, Color.Style.Action.Stop);
		DrawStep(gui, UiWidgets.Column(gui, row, 2, 4), "+1", _smallStep, Color.Style.Action.Resume);
		DrawStep(gui, UiWidgets.Column(gui, row, 3, 4), "+5", _bigStep, Color.Style.Action.Resume);
	}

	private void DrawContent(ImGui gui)
	{
		DrawStatus(gui);
		DrawTimes(gui);
		DrawClock(gui);
		DrawMarks(gui);
		DrawLevel(gui);
		DrawStock(gui);
	}

	private void DrawLevel(ImGui gui)
	{
		UiFields.Group(gui, "LEVEL AND HUNT");

		ImRect row = UiMetrics.ButtonRow(gui);

		if (Button(gui, UiWidgets.Column(gui, row, 0, 2), UiIcon.Skip, "Next Level", Color.Style.Action.Skip, _debug.CanChange))
		{
			_debug.NextLevel();
		}

		if (Button(gui, UiWidgets.Column(gui, row, 1, 2), UiIcon.Warning, "Broken", Color.Style.Action.Broken, _debug.CanChange))
		{
			_debug.Broken();
		}

		row = UiMetrics.ButtonRow(gui);

		if (Button(
			    gui,
			    UiWidgets.Column(gui, row, 0, 2),
			    UiIcon.Repeat,
			    "Last Attempt",
			    Color.Style.Action.Pause,
			    _debug.HasAttemptLimit
		    ))
		{
			_debug.LastAttempt();
		}

		if (!Button(gui, UiWidgets.Column(gui, row, 1, 2), UiIcon.Flag, "End Hunt", Color.Style.Action.Stop, _debug.CanChange))
		{
			return;
		}

		_debug.EndHunt();
	}

	private void DrawMark(ImGui gui, ImRect rect, UiIcon icon, string label, HuntMark mark)
	{
		if (!Button(gui, rect, icon, label, Color.Style.Action.Pause, _debug.Has(mark)))
		{
			return;
		}

		_debug.GoTo(mark);
	}

	private void DrawMarks(ImGui gui)
	{
		UiFields.Group(gui, "ABOUT TO HAPPEN   sets the clock 3 seconds before it");

		ImRect row = UiMetrics.ButtonRow(gui);

		DrawMark(gui, UiWidgets.Column(gui, row, 0, 2), UiIcon.Hourglass, "Half Time", HuntMark.HalfTime);
		DrawMark(gui, UiWidgets.Column(gui, row, 1, 2), UiIcon.Warning, "Low Time", HuntMark.LowTime);
		row = UiMetrics.ButtonRow(gui);
		DrawMark(gui, UiWidgets.Column(gui, row, 0, 2), UiIcon.Skull, "Final Skip", HuntMark.FinalSkip);
		DrawMark(gui, UiWidgets.Column(gui, row, 1, 2), UiIcon.Stopwatch, "Last Minute", HuntMark.LastMinute);
		row = UiMetrics.ButtonRow(gui);
		DrawMark(gui, UiWidgets.Column(gui, row, 0, 2), UiIcon.Alarm, "Last 10 Seconds", HuntMark.LastTenSeconds);
		DrawMark(gui, UiWidgets.Column(gui, row, 1, 2), UiIcon.Fire, "Overtime", HuntMark.Overtime);
	}

	private void DrawOpen(ImGui gui)
	{
		float width = UiMetrics.Width(gui, _widthFraction, _minWidth, _maxWidth);
		float height = UiMetrics.WindowHeight(gui, _contentHeight, _fallbackRows);
		ImRect rect = ImWindowPlacement.PlaceAutoSized(gui, _windowTitle.AsSpan(), width, height, ImWindowAnchor.MiddleLeft);
		bool open = true;
		ImStyleWindow style = UiWindow.Translucent(gui);
		bool began = gui.BeginWindow(_windowTitle, ref open, ref _mouseOver, rect, ImWindowFlag.NoResizing);

		gui.Style.Window = style;

		if (!began)
		{
			return;
		}

		try
		{
			open &= !UiTitleDash.Clicked(gui, rect);
			_contentHeight = UiBlock.Draw(gui, UiMetrics.ColumnWidth(gui), () => DrawContent(gui));
		}
		finally
		{
			gui.EndWindow();
		}

		if (open)
		{
			return;
		}

		_folded = true;
		_small.TakeCorner(rect);
	}

	private void DrawStatus(ImGui gui)
	{
		if (!_debug.CanChange)
		{
			UiText.Paragraph(
				gui,
				"No hunt to change: your own while a level is played, or a multiplayer hunt you host. Not a duel.",
				Color.Style.Status.Warning
			);
			return;
		}

		string clock = TimeFormatter.FormatDuration((int)Math.Max(0d, _debug.Clock.TotalMilliseconds));

		UiText.Paragraph(gui, $"{_debug.Name}  -  {clock}  -  Level {_debug.LevelNumber}", Color.Style.Text.Strong);
	}

	private void DrawStep(ImGui gui, ImRect rect, string label, TimeSpan by, Color32 color)
	{
		if (!Button(gui, rect, UiIcon.None, label, color, _debug.CanSetClock))
		{
			return;
		}

		_debug.MoveClock(by);
	}

	private void DrawStock(ImGui gui)
	{
		UiFields.Group(gui, "LIVES, SKIPS AND CARDS");
		DrawCount(gui, "Lives", _debug.Ctx?.LivesLeft ?? 0, _debug.HasLives, _debug.AddLife);
		DrawCount(gui, "Free Skips", _debug.Ctx?.AvaiableFreeSkips ?? 0, _debug.HasFreeSkips, _debug.AddFreeSkip);

		ImRect row = UiMetrics.ButtonRow(gui);

		if (Button(
			    gui,
			    UiWidgets.Column(gui, row, 0, 2),
			    UiIcon.Layers,
			    "Good Card",
			    Color.Style.Status.Positive,
			    _debug.HasCards
		    ))
		{
			_debug.DealCards(true);
		}

		if (!Button(
			    gui,
			    UiWidgets.Column(gui, row, 1, 2),
			    UiIcon.LayersFull,
			    "Bad Card",
			    Color.Style.Status.Bad,
			    _debug.HasCards
		    ))
		{
			return;
		}

		_debug.DealCards(false);
	}

	private void DrawTime(ImGui gui, ImRect rect, string label, HuntMedal medal, Color32 color)
	{
		float time = _debug.TimeFor(medal);

		if (!Button(gui, rect, UiIcon.None, label, color, _debug.CanFinish && time > 0f))
		{
			return;
		}

		_debug.Finish(time);
	}

	private void DrawTimes(ImGui gui)
	{
		UiFields.Group(gui, "GIVE A TIME   like a real finish, but GTR gets none");

		ImRect row = UiMetrics.ButtonRow(gui);

		DrawTime(gui, UiWidgets.Column(gui, row, 0, 4), "WR", HuntMedal.WorldRecord, MedalColours.Of(HuntMedal.WorldRecord));
		DrawTime(gui, UiWidgets.Column(gui, row, 1, 4), "Author", HuntMedal.Author, Color.Zeepkist.Medal.Author);
		DrawTime(gui, UiWidgets.Column(gui, row, 2, 4), "Gold", HuntMedal.Gold, Color.Zeepkist.Medal.Gold);
		DrawTime(gui, UiWidgets.Column(gui, row, 3, 4), "Miss", HuntMedal.Bronze, Color.Style.Action.Broken);
	}
}
