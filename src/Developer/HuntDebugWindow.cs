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

	private const string _foldedTitle = "ATH Hunt Debug Folded";

	private const string _foldedLabel = "Debug";

	private const ImWindowFlag _foldedFlags =
		ImWindowFlag.NoTitleBar | ImWindowFlag.NoCloseButton | ImWindowFlag.NoMovingAndResizing;

	private const float _widthFraction = 0.2f;

	private const float _minWidth = 380f;

	private const float _maxWidth = 520f;

	/// <summary>How tall the window is taken to be before it has been drawn once, and how wide the small button is, in rows.</summary>
	private const float _fallbackRows = 22f;

	private const float _foldedRows = 4.5f;

	/// <summary>How far the small button has to be pulled before it is dragged and not clicked, in pixels.</summary>
	private const float _dragStart = 6f;

	private static readonly TimeSpan _bigStep = TimeSpan.FromMinutes(5);

	private static readonly TimeSpan _smallStep = TimeSpan.FromMinutes(1);

	private readonly HuntDebug _debug = new(services);

	private float _contentHeight;

	/// <summary>The upper left corner of the small button. Null until the window was folded or the button dragged.</summary>
	private Vector2? _corner;

	private bool _dragged;

	private bool _folded = true;

	/// <summary>Where on the small button the pointer holds it, or null while it does not.</summary>
	private Vector2? _grip;

	private bool _mouseOver;

	private Vector2 _pressedAt;

	/// <summary>Whether the small button was dragged to a place of its own, which folding then keeps.</summary>
	private bool _settled;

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

	private void Draw(ImGui gui)
	{
		if (_folded)
		{
			DrawFolded(gui);
			return;
		}

		DrawOpen(gui);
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

		Fold(rect);
	}

	/// <summary>The small button takes the window's upper left corner, unless it was dragged somewhere before.</summary>
	private void Fold(ImRect window)
	{
		_folded = true;

		if (_settled)
		{
			return;
		}

		_corner = new Vector2(window.X, window.Top);
	}

	private void DrawFolded(ImGui gui)
	{
		ImRect screen = gui.Canvas.SafeScreenRect;
		float width = gui.GetRowHeight() * _foldedRows + gui.Style.Window.ContentPadding.Horizontal;
		float height = UiMetrics.ButtonHeight(gui) + gui.Style.Window.ContentPadding.Vertical + 1f;
		Vector2 corner = _corner ?? new Vector2(screen.X + UiMetrics.Margin(gui), screen.Center.y);

		corner.x = Mathf.Clamp(corner.x, screen.X, screen.Right - width);
		corner.y = Mathf.Clamp(corner.y, screen.Y + height, screen.Top);

		ImRect rect = new(corner.x, corner.y - height, width, height);

		Drag(gui.Input.MousePosition, rect, corner);

		bool open = true;
		ImStyleWindow style = UiWindow.Translucent(gui);
		bool began = gui.BeginWindow(_foldedTitle, ref open, ref _mouseOver, rect, _foldedFlags);

		gui.Style.Window = style;

		if (!began)
		{
			return;
		}

		try
		{
			DrawUnfold(gui);
		}
		finally
		{
			gui.EndWindow();
		}
	}

	private void DrawUnfold(ImGui gui)
	{
		if (!UiWidgets.IconButton(gui, UiMetrics.ButtonRow(gui), UiIcon.Sliders, _foldedLabel, Color.Style.Action.Skip)
		    || _dragged)
		{
			return;
		}

		_folded = false;
	}

	/// <summary>The button follows the pointer that holds it. A press let go without pulling stays a click.</summary>
	private void Drag(Vector2 pointer, ImRect rect, Vector2 corner)
	{
		if (Input.GetMouseButtonDown(0) && rect.Contains(pointer))
		{
			_grip = corner - pointer;
			_pressedAt = pointer;
			_dragged = false;
			return;
		}

		if (_grip == null)
		{
			return;
		}

		_dragged = _dragged || Vector2.Distance(pointer, _pressedAt) >= _dragStart;

		if (_dragged)
		{
			_corner = pointer + _grip.Value;
			_settled = true;
		}

		if (Input.GetMouseButton(0))
		{
			return;
		}

		_grip = null;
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

	private void DrawStatus(ImGui gui)
	{
		if (!_debug.CanChange)
		{
			UiText.Paragraph(gui,
				"No hunt to change: your own while a level is played, or a multiplayer hunt you host. Not a duel.",
				Color.Style.Status.Warning);
			return;
		}

		string clock = TimeFormatter.FormatDuration((int)Math.Max(0d, _debug.Clock.TotalMilliseconds));

		UiText.Paragraph(gui, $"{_debug.Name}  -  {clock}  -  Level {_debug.LevelNumber}", Color.Style.Text.Strong);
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

	private void DrawTime(ImGui gui, ImRect rect, string label, HuntMedal medal, Color32 color)
	{
		float time = _debug.TimeFor(medal);

		if (!Button(gui, rect, UiIcon.None, label, color, _debug.CanFinish && time > 0f))
		{
			return;
		}

		_debug.Finish(time);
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

	private void DrawStep(ImGui gui, ImRect rect, string label, TimeSpan by, Color32 color)
	{
		if (!Button(gui, rect, UiIcon.None, label, color, _debug.CanSetClock))
		{
			return;
		}

		_debug.MoveClock(by);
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

	private void DrawMark(ImGui gui, ImRect rect, UiIcon icon, string label, HuntMark mark)
	{
		if (!Button(gui, rect, icon, label, Color.Style.Action.Pause, _debug.Has(mark)))
		{
			return;
		}

		_debug.GoTo(mark);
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

		if (Button(gui, UiWidgets.Column(gui, row, 0, 2), UiIcon.Repeat, "Last Attempt", Color.Style.Action.Pause,
			    _debug.HasAttemptLimit))
		{
			_debug.LastAttempt();
		}

		if (!Button(gui, UiWidgets.Column(gui, row, 1, 2), UiIcon.Flag, "End Hunt", Color.Style.Action.Stop, _debug.CanChange))
		{
			return;
		}

		_debug.EndHunt();
	}

	private void DrawStock(ImGui gui)
	{
		UiFields.Group(gui, "LIVES, SKIPS AND CARDS");
		DrawCount(gui, "Lives", _debug.Ctx?.LivesLeft ?? 0, _debug.HasLives, _debug.AddLife);
		DrawCount(gui, "Free Skips", _debug.Ctx?.AvaiableFreeSkips ?? 0, _debug.HasFreeSkips, _debug.AddFreeSkip);

		ImRect row = UiMetrics.ButtonRow(gui);

		if (Button(gui, UiWidgets.Column(gui, row, 0, 2), UiIcon.Layers, "Good Card", Color.Style.Status.Positive,
			    _debug.HasCards))
		{
			_debug.DealCards(true);
		}

		if (!Button(gui, UiWidgets.Column(gui, row, 1, 2), UiIcon.LayersFull, "Bad Card", Color.Style.Status.Bad,
			    _debug.HasCards))
		{
			return;
		}

		_debug.DealCards(false);
	}

	/// <summary>A name, and its count between a button for one less and one for one more.</summary>
	private static void DrawCount(ImGui gui, string label, int count, bool enabled, Action<int> add)
	{
		ImRect row = UiMetrics.ButtonRow(gui);
		Color32 color = enabled ? Color.Style.Text.Default : Color.Style.Text.Muted;

		UiText.Draw(gui, label, color, UiWidgets.Column(gui, row, 0, 2), gui.Style.Layout.TextSize, 0f);

		ImRect right = UiWidgets.Column(gui, row, 1, 2);

		UiText.Centre(gui, enabled ? count.ToString() : "-", color, UiWidgets.Column(gui, right, 1, 3),
			gui.Style.Layout.TextSize);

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

	private static bool Button(ImGui gui, ImRect rect, UiIcon icon, string label, Color32 color, bool enabled)
	{
		return UiWidgets.IconButton(gui, rect, icon, label, color, enabled);
	}
}
