using System;
using AuthorTimeHunting.RunBar;
using AuthorTimeHunting.Service;
using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.Util;
using Imui.Controls;
using Imui.Core;
using UnityEngine;
using ZeepSDK.UI;
using Logger = AuthorTimeHunting.Util.Logger;

namespace AuthorTimeHunting.GameUi;

/// <summary>
///     The finish in the middle of the screen, in the look of ATH's HUD: the medal with its title, under them the times in one
///     column with the gaps at the right edge, and what to press next. The titles, times and notes all start on one line.
/// </summary>
public class FinishPanel(ModServices services) : IZeepGUIDrawer
{
	private const string _you = "YOU";

	private const string _press = "Press";

	/// <summary>Sizes in rows: the panel's width, the room inside it, the big picture, and the gap between it and the words.</summary>
	private const float _widthRows = 14.5f;

	private const float _padRows = 0.9f;

	private const float _pictureRows = 2.4f;

	private const float _gapRows = 0.65f;

	/// <summary>How much of the big picture's room the flag of a hunt that is over takes.</summary>
	private const float _flagShare = 0.7f;

	/// <summary>How tall a time's row, the note and the prompt are, and the gaps between the parts, in rows.</summary>
	private const float _timeRows = 1.35f;

	private const float _noteRows = 1.2f;

	private const float _promptRows = 1.3f;

	private const float _partGapRows = 0.5f;

	/// <summary>How big each text is, in rows.</summary>
	private const float _titleSize = 1.5f;

	private const float _lineSize = 0.82f;

	private const float _timeSize = 1.05f;

	private const float _noteSize = 0.8f;

	private const float _promptSize = 0.82f;

	/// <summary>How far under the screen's top the panel is, as a share of its height, where no Hunt Bar hangs over it.</summary>
	private const float _topShare = 0.13f;

	private const float _opacity = 0.88f;

	private readonly UiFadeIn _fade = new(0f);

	public void OnZeepGUI(ImGui gui)
	{
		FinishView view = services.RaceTime.Finish;

		if (view == null || IsCovered())
		{
			return;
		}

		UiTheme.Read(gui);
		_fade.Begin(gui);

		try
		{
			Draw(gui, view);
		}
		catch (Exception e)
		{
			Logger.LogError($"FinishPanel: Draw failed: {e.Message}\n{e.StackTrace}");
		}
		finally
		{
			_fade.End(gui);
		}
	}

	/// <summary>The game's own menus and photo mode hide its texts at the finish, so they hide the panel too.</summary>
	private bool IsCovered()
	{
		PlayerManager manager = PlayerManager.Instance;

		return !GameStateObserver.IsRacing || GameStateObserver.IsGamePaused || services.Stay.ShowsResults
		       || manager == null || manager.currentMaster == null || manager.currentMaster.isPhotoMode;
	}

	private void Draw(ImGui gui, FinishView view)
	{
		float row = gui.GetRowHeight();
		float pad = row * _padRows;
		ImRect screen = gui.Canvas.SafeScreenRect;
		float width = row * _widthRows;
		float times = view.Rows.Count == 0 ? 0f : _partGapRows + _timeRows * view.Rows.Count;
		float height = pad * 2f + row * (_pictureRows + _partGapRows + times
		                                 + (view.Note == null ? 0f : _noteRows) + _promptRows);
		ImRect panel = new(screen.Center.x - width * 0.5f, screen.Top - TopGap(gui, screen) - height, width, height);
		UiColumn body = new(new ImRect(panel.X + pad, panel.Y + pad, width - pad * 2f, height - pad * 2f), row);

		gui.Canvas.Rect(panel, UiWindow.Back(gui, _opacity), RunBarBand.Radius(gui));
		DrawTitle(gui, body.Row(_pictureRows), view);
		body.Space(view.Rows.Count == 0 ? 0f : _partGapRows);

		foreach (FinishRow time in view.Rows)
		{
			DrawTime(gui, body.Row(_timeRows), time);
		}

		DrawNote(gui, body, view);

		ImRect line = body.Row(_partGapRows);

		gui.Canvas.Rect(new ImRect(line.X, line.Center.y, line.W, 1f), Color.Style.Surface.Track);
		DrawPrompt(gui, body.Row(_promptRows), view);
	}

	/// <summary>Under the Hunt Bar with its controls out, where that hangs in the middle of the top, so neither covers the other.</summary>
	private float TopGap(ImGui gui, ImRect screen)
	{
		PluginConfig config = Plugin.Instance.MyConfig;
		bool hangs = config.ShowRunBar.Value && config.RunBarLayout.Value == HudLayout.Horizontal
		                                     && config.RunBarVertical.Value == HudVertical.Top;
		float least = screen.H * _topShare;

		return hangs ? Mathf.Max(least, services.RunOverlay.Footprint.y + UiMetrics.Margin(gui)) : least;
	}

	private void DrawTitle(ImGui gui, ImRect rect, FinishView view)
	{
		float row = gui.GetRowHeight();
		ImRect words = Words(gui, rect);

		DrawPicture(gui, new ImRect(rect.X, rect.Y, rect.H, rect.H), view);

		if (view.Line == null)
		{
			UiText.Draw(gui, view.Title, view.TitleColor, words, row * _titleSize, 0f);
			return;
		}

		ImRect title = new(words.X, words.Y + words.H * 0.4f, words.W, words.H * 0.6f);
		ImRect line = new(words.X, words.Y, words.W, words.H * 0.4f);

		UiText.Draw(gui, view.Title, view.TitleColor, title, row * _titleSize, 0f);
		UiText.Draw(gui, view.Line, view.LineColor, line, row * _lineSize, 0f);
	}

	private void DrawPicture(ImGui gui, ImRect rect, FinishView view)
	{
		if (view.Picture == null)
		{
			UiIcons.Draw(gui, RunBarBand.Centered(rect, rect.H * _flagShare, rect.H * _flagShare), UiIcon.Flag, view.TitleColor);
			return;
		}

		UiWidgets.Medal(gui, rect, services.Medals.Of(view.Picture.Value), Color.Style.Surface.White);
	}

	private void DrawTime(ImGui gui, ImRect rect, FinishRow time)
	{
		float row = gui.GetRowHeight();
		ImRect label = new(rect.X, rect.Y, row * _pictureRows, rect.H);
		ImRect words = Words(gui, rect);
		Color32 color = time.Medal == null ? Color.Style.Text.Yours : Color.Style.Text.Strong;

		UiText.Digits(gui, TimeFormatter.FormatTime(time.Time), color, words, row * _timeSize, false);

		if (time.Medal == null)
		{
			UiText.Centre(gui, _you, color, label, row * _lineSize);
			return;
		}

		UiWidgets.Medal(gui, RunBarBand.Centered(label, row, row), services.Medals.Of(time.Medal.Value),
			Color.Style.Surface.White);
		UiText.Digits(gui, TimeFormatter.FormatDelta(time.Gap),
			time.Gap <= 0d ? Color.Style.Status.Positive : Color.Style.Status.Overtime, words, row * _timeSize, true);
	}

	private static void DrawNote(ImGui gui, UiColumn body, FinishView view)
	{
		if (view.Note == null)
		{
			return;
		}

		UiText.Draw(gui, view.Note, Color.Style.Status.Positive, Words(gui, body.Row(_noteRows)), gui.GetRowHeight() * _noteSize,
			0f);
	}

	/// <summary>"Press", the key on a cap of its own, and what it does, centered as one line.</summary>
	private static void DrawPrompt(ImGui gui, ImRect rect, FinishView view)
	{
		float row = gui.GetRowHeight();
		float size = row * _promptSize;

		if (view.Key == null)
		{
			UiText.Centre(gui, view.Next, Color.Style.Text.Default, rect, UiText.Fit(gui, view.Next, size, rect.W));
			return;
		}

		float gap = row * 0.3f;
		float press = UiText.Width(gui, _press, size);
		float cap = Mathf.Max(row, UiText.Width(gui, view.Key, size) + gap * 2f);
		float next = UiText.Width(gui, view.Next, size) + 1f;
		float x = rect.Center.x - (press + cap + next + gap * 2f) * 0.5f;
		ImRect key = new(x + press + gap, rect.Center.y - row * 0.5f, cap, row);

		UiText.Draw(gui, _press, Color.Style.Text.Default, new ImRect(x, rect.Y, press + 1f, rect.H), size, 0f);
		gui.Canvas.Rect(key, Color.Style.Text.Key, row * 0.2f);
		UiText.Centre(gui, view.Key, Color.black, key, size);
		UiText.Draw(gui, view.Next, Color.Style.Text.Default, new ImRect(key.Right + gap, rect.Y, next, rect.H), size, 0f);
	}

	/// <summary>The part of a row right of the pictures, where every title, time and note starts.</summary>
	private static ImRect Words(ImGui gui, ImRect rect)
	{
		float left = gui.GetRowHeight() * (_pictureRows + _gapRows);

		return new ImRect(rect.X + left, rect.Y, rect.W - left, rect.H);
	}
}
