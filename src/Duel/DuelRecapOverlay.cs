using System;
using AuthorTimeHunting.Menu;
using AuthorTimeHunting.Recap;
using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.Util;
using Imui.Controls;
using Imui.Core;
using UnityEngine;
using ZeepSDK.UI;
using Logger = AuthorTimeHunting.Util.Logger;

namespace AuthorTimeHunting.Duel;

/// <summary>
///     The recap of a duel, the same for both players: what each of them did side by side, then level by level and
///     on two timelines. Each player's own recap opens from here.
/// </summary>
public class DuelRecapOverlay(MedalArt medals, RecapOverlay recap) : IZeepGUIDrawer
{
	/// <summary>How tall a line is, in heights of the text.</summary>
	private const float _lineHeight = 1.8f;

	private const float _titleSize = 1.6f;

	private const float _standingSize = 1.2f;

	private const float _headerLines = 4.6f;

	private const float _buttonRows = 1.5f;

	private const int _buttons = 3;

	private readonly DuelLevelTable _levels = new(medals);

	private readonly DuelRecapCard _ownCard = new(medals, false);

	private readonly DuelRecapCard _rivalCard = new(medals, true);

	private readonly DuelScreen _screen = new("ATH Duel Recap");

	private string _title;

	private DuelRecapView _view;

	/// <summary>Whether it is up, the recap of one player opened from it included.</summary>
	public bool Visible => _view != null;

	public void Hide()
	{
		_view = null;
	}

	public void OnZeepGUI(ImGui gui)
	{
		UiTheme.Read(gui);

		if (!Visible || recap.Visible)
		{
			return;
		}

		if (Input.GetKeyDown(KeyCode.Escape))
		{
			Hide();
			return;
		}

		try
		{
			_screen.Draw(gui, Color.Style.Surface.Shade, screen => DrawContent(gui, screen));
		}
		catch (Exception e)
		{
			Logger.LogError($"DuelRecapOverlay: Draw failed, closing it: {e.Message}\n{e.StackTrace}");
			Hide();
		}
	}

	public void Show(DuelRecapView view)
	{
		_view = view;
		_title = UiScreen.Spaced(view.Title);
		UiFocus.Reset();
	}

	private void DrawButtons(ImGui gui, ImRect row)
	{
		if (UiWidgets.ActionButton(
			    gui,
			    UiWidgets.Column(gui, row, 0, _buttons),
			    UiIcon.Trophy,
			    "Your Recap",
			    _view.OwnColor,
			    true
		    ))
		{
			recap.ShowPast(_view.Own);
			return;
		}

		if (UiWidgets.ActionButton(
			    gui,
			    UiWidgets.Column(gui, row, 1, _buttons),
			    UiIcon.Eye,
			    $"Recap of {_view.Rival.PlayerName}",
			    _view.RivalColor,
			    true
		    ))
		{
			recap.ShowPast(_view.Rival);
			return;
		}

		if (!UiWidgets.ActionButton(
			    gui,
			    UiWidgets.Column(gui, row, 2, _buttons),
			    UiIcon.People,
			    _view.WayBack,
			    Color.Style.Status.Positive,
			    true
		    ))
		{
			return;
		}

		Hide();
	}

	private void DrawContent(ImGui gui, ImRect screen)
	{
		float margin = UiMetrics.Margin(gui);
		float line = gui.Style.Layout.TextSize * _lineHeight;
		float width = UiScreen.Wide(screen);
		float left = screen.Center.x - width * 0.5f;
		ImRect buttons = new(left, screen.Y + ButtonHints.Height(gui) + margin, width, gui.GetRowHeight() * _buttonRows);
		ImRect players = new(left, screen.Top - line * (_headerLines + DuelRecapCard.Lines), width, line * DuelRecapCard.Lines);
		float bottom = buttons.Top + margin * 2f;

		DrawHeader(gui, new UiColumn(screen, line));
		_ownCard.Draw(gui, UiWidgets.CardColumn(gui, players, 0, 2), _view.Own, _view.OwnColor, _view.OwnWon, line);
		_rivalCard.Draw(gui, UiWidgets.CardColumn(gui, players, 1, 2), _view.Rival, _view.RivalColor, _view.RivalWon, line);
		_levels.Draw(gui, new ImRect(left, bottom, width, players.Y - margin - bottom), _view, line);
		DrawButtons(gui, buttons);
		ButtonHints.Draw(gui, screen, null, UiFocus.PadInUse ? null : "Close");
	}

	private void DrawHeader(ImGui gui, UiColumn header)
	{
		float text = gui.Style.Layout.TextSize;

		header.Space(1f);
		UiText.Centre(gui, _title, _view.TitleColor, header.Row(_titleSize), text * _titleSize);
		UiText.Centre(gui, _view.Standing, Color.Style.Text.Strong, header.Row(_standingSize), text * _standingSize);
	}
}
