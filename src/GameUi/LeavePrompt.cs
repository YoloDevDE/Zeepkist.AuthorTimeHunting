using System;
using AuthorTimeHunting.Commands;
using AuthorTimeHunting.Menu;
using AuthorTimeHunting.Service;
using AuthorTimeHunting.States.Ath;
using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.Util;
using Imui.Controls;
using Imui.Core;
using Imui.Style;
using UnityEngine;
using ZeepSDK.UI;
using Color = UnityEngine.Color;
using Logger = AuthorTimeHunting.Util.Logger;

namespace AuthorTimeHunting.GameUi;

/// <summary>
///     Asks before the game's own Quit leaves a hunt, in its pause menu and its race results, and says what becomes of
///     the run: it can be resumed later or ended for good.
/// </summary>
public class LeavePrompt : IZeepGUIDrawer
{
	private const string _windowTitle = "ATH Leave";

	private const ImWindowFlag _windowFlags = ImWindowFlag.NoResizing | ImWindowFlag.NoMoving |
	                                          ImWindowFlag.NoTitleBar | ImWindowFlag.NoCloseButton;

	/// <summary>How much of the menu's column the panel is wide.</summary>
	private const float _panelWidth = 0.7f;

	private const float _titleSize = 1.6f;

	private const float _ruleRows = 0.6f;

	/// <summary>The room above and below the text, in rows.</summary>
	private const float _textGap = 0.4f;

	/// <summary>How tall the row of buttons is, in rows.</summary>
	private const float _buttonRows = 1.6f;

	/// <summary>How much more room the panel leaves inside its edge than the menu's margin.</summary>
	private const float _padding = 1.5f;

	/// <summary>The room between the buttons and what the one under the pointer or the focus does, in rows.</summary>
	private const float _captionGap = 0.5f;

	/// <summary>How tall the line about the progress is, in rows, and how much bigger than the text its words are.</summary>
	private const float _progressRows = 1.6f;

	private const float _progressSize = 1.2f;

	/// <summary>How much bigger than the words around it the loud one is, and how far its second stroke sits beside the first.</summary>
	private const float _loudSize = 1.35f;

	private const float _boldShift = 0.06f;

	/// <summary>The space around the loud word, as a share of the text size: a font can measure a space at a text's end as nothing.</summary>
	private const float _wordGap = 0.35f;

	private const string _progressStart = "Your progress will";
	private const string _progressLoud = "NOT";
	private const string _progressEnd = "be lost.";

	private const string _stay = "Keep Playing";

	private const string _stayCaption = "Go on right where you are.";
	private const string _laterCaption = "Quits and keeps the hunt open: the ATH Menu asks if you want to resume it.";
	private const string _endCaption = "Hold to end the hunt for good and save it. The recap opens once you enter the ATH Menu.";

	private const string _overtimeCaption =
		"Overtime is your last chance: hold to end the hunt and save it. It cannot be resumed.";

	private const string _leaveCaption = "Hold to quit. Your hunt is in the ATH Menu under History.";

	private const string _overCaption = "Quits. Your hunt is in the ATH Menu under History.";

	private const string _giveUpCaption = "Hold to end the hunt for good and save it. Your opponent wins the duel.";

	private static readonly string _title = UiScreen.Spaced("LEAVE THE HUNT?");

	/// <summary>The frame the prompt closed in: the button that closed it must not reach the game's menu behind it.</summary>
	private int _closedFrame = -1;

	/// <summary>The question just opened: Keep Playing takes the focus.</summary>
	private bool _focus;

	private Action _leave;

	/// <summary>The player has said yes, so the game's own Quit goes through.</summary>
	private bool _leaving;

	/// <summary>The game's own menu the prompt lies over.</summary>
	private BaseUI _menu;

	private bool _mouseOverWindow;

	public bool Visible => _menu != null && _menu.IsOpen;

	/// <summary>Whether the prompt has the controller, up to the end of the frame it closed in.</summary>
	public bool OwnsController => Visible || Time.frameCount == _closedFrame;

	private static AthCtx Hunt
	{
		get
		{
			ModServices services = Plugin.Instance.Services;

			if (Developer.Developer.Photographing)
			{
				return services.AdjustUi.Sample?.Ctx;
			}

			return services.SoloRun?.Ctx ?? services.CommunityRun.Ctx;
		}
	}

	/// <summary>
	///     Asks over the game's menu, and leaves by <paramref name="leave" />. False when there is no hunt to ask
	///     for, or ATH's UI is hidden.
	/// </summary>
	public bool Ask(BaseUI menu, Action leave)
	{
		if (_leaving || Hunt == null || UiSwitch.Hidden)
		{
			return false;
		}

		_menu = menu;
		_leave = leave;
		_focus = true;
		UiFocus.Reset();

		return true;
	}

	public void OnZeepGUI(ImGui gui)
	{
		UiTheme.Read(gui);

		if (_menu == null)
		{
			return;
		}

		if (!_menu.IsOpen || Hunt == null || Input.GetKeyDown(KeyCode.Escape))
		{
			Close();
			return;
		}

		try
		{
			Draw(gui);
		}
		catch (Exception e)
		{
			Logger.LogError($"LeavePrompt: Draw failed, closing it: {e.Message}\n{e.StackTrace}");
			Close();
		}
	}

	/// <summary>The line centered, its one loud word bigger, bold and in a color of its own.</summary>
	private static void DrawProgress(ImGui gui, ImRect row)
	{
		float size = gui.Style.Layout.TextSize * _progressSize;
		float loud = size * _loudSize;
		float start = UiText.Width(gui, _progressStart, size) + size * _wordGap;
		float middle = UiText.Width(gui, _progressLoud, loud) + loud * _boldShift + size * _wordGap;
		float end = UiText.Width(gui, _progressEnd, size);
		float left = row.Center.x - (start + middle + end) * 0.5f;
		float room = row.W;
		ImRect word = new(left + start, row.Y, room, row.H);

		UiText.Draw(gui, _progressStart, Color.Style.Text.Strong, new ImRect(left, row.Y, room, row.H), size, 0f);
		UiText.Draw(gui, _progressLoud, Color.Style.Status.Positive, word, loud, 0f);
		UiText.Draw(
			gui,
			_progressLoud,
			Color.Style.Status.Positive,
			new ImRect(word.X + loud * _boldShift, word.Y, word.W, word.H),
			loud,
			0f
		);
		UiText.Draw(gui, _progressEnd, Color.Style.Text.Strong, new ImRect(word.X + middle, row.Y, room, row.H), size, 0f);
	}

	/// <summary>The caption, when the pointer or the controller's focus is on the button; null when not.</summary>
	private static string Pointed(ImGui gui, ImRect rect, string caption)
	{
		bool hovered = !UiFocus.Active && rect.Contains(gui.Input.MousePosition);

		return hovered || UiFocus.FocusedIn(rect) ? caption : null;
	}

	private void Close()
	{
		_menu = null;
		_closedFrame = Time.frameCount;
	}

	private void Draw(ImGui gui)
	{
		ImRect screen = UiScreen.Full(gui);
		ImStyleWindow previous = gui.Style.Window;

		gui.Style.Window.Box.BackColor = Color.clear;
		gui.Style.Window.Box.BorderThickness = 0f;
		gui.Style.Window.Box.BorderRadius = 0f;

		try
		{
			DrawWindow(gui, screen);
		}
		finally
		{
			gui.Style.Window = previous;
		}
	}

	/// <summary>The ways on side by side. Returns what the one pointed at does.</summary>
	private string DrawButtons(ImGui gui, ImRect row)
	{
		AthCtx hunt = Hunt;

		if (hunt.IsOver)
		{
			return DrawOver(gui, row);
		}

		if (hunt.LobbyMovesOn)
		{
			return DrawTwo(gui, row, "Leave", _leaveCaption, Leave);
		}

		if (Plugin.Instance.Services.Duel.IsRacing)
		{
			return DrawTwo(gui, row, "Give Up", _giveUpCaption, GiveUp);
		}

		return hunt.Overtime ? DrawTwo(gui, row, "End Hunt", _overtimeCaption, End) : DrawThree(gui, row);
	}

	/// <summary>
	///     The game dimmed, and on it one panel: the question, that nothing is lost, the ways on, and under them what the
	///     one under the pointer or the focus does.
	/// </summary>
	private void DrawContent(ImGui gui, ImRect screen)
	{
		if (UiFocus.Cancelled)
		{
			Close();
			return;
		}

		float margin = UiMetrics.Margin(gui);
		float pad = margin * _padding;
		float row = gui.GetRowHeight();
		float text = gui.Style.Layout.TextSize;
		float width = UiScreen.Width(screen) * _panelWidth;
		float height = row * (_titleSize + _ruleRows + _textGap * 2f + _progressRows + _buttonRows + _captionGap + 1f) + pad * 2f;

		ImRect panel = new(screen.Center.x - width * 0.5f, screen.Center.y - height * 0.5f, width, height);
		UiColumn column = new(panel.WithPadding(pad), row);

		gui.Canvas.Rect(screen, Color.Style.Surface.Backdrop);
		gui.Canvas.Rect(panel, Color.Style.Surface.Panel, margin * 0.5f);
		gui.Canvas.RectOutline(panel, Color.Style.Surface.Outline, 1f, margin * 0.5f);

		UiText.Centre(gui, _title, Color.Zeepkist.Medal.AuthorText, column.Row(_titleSize), text * _titleSize);
		UiScreen.Rule(gui, column.Row(_ruleRows), Color.Zeepkist.Medal.Author);
		column.Space(_textGap);
		DrawProgress(gui, column.Row(_progressRows));
		column.Space(_textGap);

		string caption = DrawButtons(gui, column.Row(_buttonRows));

		column.Space(_captionGap);
		UiText.Centre(gui, caption, Color.Style.Text.Default, column.Row(1f), UiText.Fit(gui, caption, text, column.Width));
		ButtonHints.Draw(gui, screen, null, _stay);
	}

	/// <summary>Nothing of a hunt that is over can be lost any more, so a click leaves it.</summary>
	private string DrawOver(ImGui gui, ImRect row)
	{
		ImRect leave = UiWidgets.Column(gui, row, 0, 2);
		string caption = Pointed(gui, leave, _overCaption) ?? _stayCaption;

		if (UiWidgets.IconButton(gui, leave, UiIcon.Exit, "Leave", Color.Style.Action.Stop))
		{
			Leave();
		}

		DrawStay(gui, UiWidgets.Column(gui, row, 1, 2));

		return caption;
	}

	private void DrawStay(ImGui gui, ImRect rect)
	{
		Focus();

		if (!UiWidgets.IconButton(gui, rect, UiIcon.Play, _stay, Color.Style.Action.Resume))
		{
			return;
		}

		Close();
	}

	private string DrawThree(ImGui gui, ImRect row)
	{
		ImRect later = UiWidgets.Column(gui, row, 1, 3);
		ImRect end = UiWidgets.Column(gui, row, 0, 3);
		string caption = Pointed(gui, later, _laterCaption) ?? Pointed(gui, end, _endCaption) ?? _stayCaption;

		if (UiHold.Button(
			    gui,
			    end,
			    "Hold End Hunt to end the hunt",
			    () => UiWidgets.IconButton(gui, end, UiIcon.Stop, "End Hunt", Color.Style.Action.Stop)
		    ))
		{
			End();
		}

		if (UiWidgets.IconButton(gui, later, UiIcon.Hourglass, "Resume Later", Color.Style.Action.Skip))
		{
			Leave();
		}

		DrawStay(gui, UiWidgets.Column(gui, row, 2, 3));

		return caption;
	}

	/// <summary>A multiplayer hunt or one in overtime cannot be resumed: there is only staying or leaving, and that is held.</summary>
	private string DrawTwo(ImGui gui, ImRect row, string label, string leaveCaption, Action leaveHunt)
	{
		ImRect leave = UiWidgets.Column(gui, row, 0, 2);
		string caption = Pointed(gui, leave, leaveCaption) ?? _stayCaption;

		if (UiHold.Button(
			    gui,
			    leave,
			    $"Hold {label} to leave the hunt",
			    () => UiWidgets.IconButton(gui, leave, UiIcon.Exit, label, Color.Style.Action.Stop)
		    ))
		{
			leaveHunt();
		}

		DrawStay(gui, UiWidgets.Column(gui, row, 1, 2));

		return caption;
	}

	private void DrawWindow(ImGui gui, ImRect screen)
	{
		bool open = true;

		if (!gui.BeginWindow(_windowTitle, ref open, ref _mouseOverWindow, screen, _windowFlags))
		{
			return;
		}

		UiFocus.Begin(gui);

		try
		{
			DrawContent(gui, screen);
		}
		finally
		{
			UiFocus.End(gui);
			gui.EndWindow();
		}
	}

	/// <summary>Saves and ends the run before it is left, and keeps its recap for the ATH Menu.</summary>
	private void End()
	{
		AthRequests.Stop();
		Plugin.Instance.Services.Recap.Postpone();
		Leave();
	}

	/// <summary>Puts the focus on Keep Playing, the choice on the right, and plays the question's sound, once as it opens.</summary>
	private void Focus()
	{
		if (!_focus)
		{
			return;
		}

		_focus = false;
		UiFocus.FocusNext();
		Plugin.Instance.Services.Sounds.Question();
	}

	private void GiveUp()
	{
		Plugin.Instance.Services.Duel.Controls.GiveUp();
		Plugin.Instance.Services.Recap.Postpone();
		Leave();
	}

	private void Leave()
	{
		Close();
		Plugin.Instance.Services.Break.Hide();
		Logger.LogInfo("LeavePrompt: The player leaves the hunt.");
		_leaving = true;

		try
		{
			_leave();
		}
		finally
		{
			_leaving = false;
		}
	}
}
