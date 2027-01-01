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
///     The finish in the middle of the screen, written straight over the race: the medal with its title, under them the times in
///     one column with the gaps behind them and a check on every medal reached. The titles and times all start on one line.
/// </summary>
public class FinishPanel(ModServices services) : IZeepGUIDrawer
{
	private const string _you = "YOU";

	private const string _attempt = "Attempt";

	private const string _of = "of";

	private const string _result = "Result:";

	/// <summary>
	///     Sizes in rows: the panel's least width without and with the medals' times, the room around its parts, the column of the
	///     medals and YOU, and the gap between it and the times.
	/// </summary>
	private const float _widthRows = 17.5f;

	private const float _widthWithTimesRows = 20f;

	private const float _padRows = 0.9f;

	private const float _labelRows = 2.2f;

	private const float _gapRows = 0.9f;

	/// <summary>How tall the headline, the line under it, a time's row and the gap over the first one are, and the room a check takes, in rows.</summary>
	private const float _headlineRows = 1.7f;

	private const float _lineRows = 1.5f;

	private const float _timeRows = 1.9f;

	private const float _partGapRows = 1f;

	private const float _checkRows = 1.9f;

	/// <summary>How big each text is, in rows.</summary>
	private const float _headlineSize = 1.25f;

	private const float _lineSize = 1f;

	/// <summary>The space between two words of the headline, in heights of its text.</summary>
	private const float _spaceShare = 0.28f;

	private const float _timeSize = 1.55f;

	/// <summary>How thick the line between the title and the times is, in rows.</summary>
	private const float _separatorRows = 0.07f;

	/// <summary>How big a medal beside a time and the check behind it are, in rows.</summary>
	private const float _iconRows = 1.5f;

	/// <summary>How far down and to the right the shadow under everything written falls, in rows.</summary>
	private const float _shadowRows = 0.09f;

	/// <summary>How far under the screen's top the panel is, as a share of its height, where no Hunt Bar hangs over it.</summary>
	private const float _topShare = 0.13f;

	/// <summary>The dark brown of the shadow under the game's own texts.</summary>
	private static readonly Color32 _shadow = new(60, 24, 14, 255);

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
		bool withTimes = Plugin.Instance.MyConfig.ShowFinishTimes.Value;
		float words = Mathf.Max(HeadlineWidth(gui, view), LineWidth(gui, view));
		float width = Mathf.Max(row * (withTimes ? _widthWithTimesRows : _widthRows), words + pad * 2f);
		float times = view.Rows.Count == 0 ? 0f : _partGapRows + _timeRows * view.Rows.Count;
		float line = view.Line == null ? 0f : _lineRows;
		float height = pad * 2f + row * (_headlineRows + line + times);
		ImRect panel = new(screen.Center.x - width * 0.5f, screen.Top - TopGap(gui, screen) - height, width, height);
		UiColumn body = new(new ImRect(panel.X + pad, panel.Y + pad, width - pad * 2f, height - pad * 2f), row);

		DrawHeadline(gui, body.Row(_headlineRows), view);

		if (view.Line != null)
		{
			Write(gui, view.Line, Color.HudStyle.Text.Default, body.Row(_lineRows), row * _lineSize, 0f);
		}

		if (view.Rows.Count == 0)
		{
			return;
		}

		DrawSeparator(gui, body.Row(_partGapRows));

		foreach (FinishRow time in view.Rows)
		{
			DrawTime(gui, body.Row(_timeRows), view, time, withTimes);
		}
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

	/// <summary>In one line: "Attempt 7 Result:" or "Attempt 3 of 5 Result:", the medal and what the attempt brought.</summary>
	private void DrawHeadline(ImGui gui, ImRect rect, FinishView view)
	{
		float icon = gui.GetRowHeight() * _iconRows;
		float x = rect.X;

		if (view.Attempt > 0)
		{
			x = Run(gui, _attempt, Color.HudStyle.Text.Strong, rect, x);
			x = Run(gui, view.Attempt.ToString(), Color.HudStyle.Text.Key, rect, x);
			x = Run(gui, AfterAttempt(view), Color.HudStyle.Text.Strong, rect, x);
		}

		DrawPicture(gui, new ImRect(x, rect.Center.y - icon * 0.5f, icon, icon), view);
		Run(gui, view.Title, view.TitleColor, rect, x + icon + Space(gui));
	}

	private static float HeadlineWidth(ImGui gui, FinishView view)
	{
		float title = gui.GetRowHeight() * _iconRows + Space(gui) + RunWidth(gui, view.Title);

		if (view.Attempt == 0)
		{
			return title;
		}

		return RunWidth(gui, _attempt) + RunWidth(gui, view.Attempt.ToString()) + RunWidth(gui, AfterAttempt(view)) + title;
	}

	/// <summary>What follows the attempt's number: "Result:", or "of 5 Result:" under a limit.</summary>
	private static string AfterAttempt(FinishView view)
	{
		return view.AttemptLimit > 0 ? $"{_of} {view.AttemptLimit} {_result}" : _result;
	}

	/// <summary>How much room the line under the headline takes, with some to spare, or rounding makes it shrink.</summary>
	private static float LineWidth(ImGui gui, FinishView view)
	{
		float size = gui.GetRowHeight() * _lineSize;

		return view.Line == null ? 0f : UiText.Width(gui, view.Line, size) + size;
	}

	/// <summary>One word of the headline. Returns where the next one starts.</summary>
	private static float Run(ImGui gui, string text, Color32 color, ImRect rect, float x)
	{
		float size = gui.GetRowHeight() * _headlineSize;
		float width = RunWidth(gui, text);

		// Room to spare, or rounding makes the text shrink.
		Write(gui, text, color, new ImRect(x, rect.Y, width + size, rect.H), size, 0f);

		return x + width;
	}

	/// <summary>How much room a word of the headline takes, the space behind it included.</summary>
	private static float RunWidth(ImGui gui, string text)
	{
		return UiText.Width(gui, text, gui.GetRowHeight() * _headlineSize) + Space(gui);
	}

	private static float Space(ImGui gui)
	{
		return gui.GetRowHeight() * _headlineSize * _spaceShare;
	}

	private void DrawPicture(ImGui gui, ImRect rect, FinishView view)
	{
		if (view.Picture == null)
		{
			UiIcons.Draw(gui, rect, UiIcon.Flag, view.TitleColor);
			return;
		}

		UiWidgets.Medal(gui, rect, services.Medals.Of(view.Picture.Value), Color.HudStyle.Surface.White);
	}

	private void DrawTime(ImGui gui, ImRect rect, FinishView view, FinishRow time, bool withTimes)
	{
		float row = gui.GetRowHeight();
		ImRect label = new(rect.X, rect.Y, row * _labelRows, rect.H);

		if (time.Medal == null)
		{
			DrawYours(gui, label, Words(gui, rect), TimeFormatter.FormatTime(time.Time));
			return;
		}

		UiWidgets.Medal(gui, RunBarBand.Centered(label, row * _iconRows, row * _iconRows), services.Medals.Of(time.Medal.Value),
			Color.HudStyle.Surface.White);

		if (withTimes)
		{
			DrawMedalTime(gui, Words(gui, rect), view, time);
			return;
		}

		DrawGap(gui, Words(gui, rect), view, time);
	}

	/// <summary>
	///     Only how far off a medal you are, written out like a time, with a check once it is reached. The sign stands left of
	///     where the times start, so the digits line up with your own time.
	/// </summary>
	private static void DrawGap(ImGui gui, ImRect words, FinishView view, FinishRow time)
	{
		float size = gui.GetRowHeight() * _timeSize;
		string sign = time.Gap > 0d ? "+" : "-";
		string gap = TimeFormatter.FormatTime(Math.Abs(time.Gap));
		Color32 color = GapColor(view, time);

		Write(gui, sign, color, new ImRect(words.X - size, words.Y, size, words.H), size, 1f);
		WriteDigits(gui, gap, color, words, size, false);
		DrawCheck(gui, words, words.X + UiText.Width(gui, gap, size), view, time);
	}

	/// <summary>Your own time, with YOU in your chat color.</summary>
	private static void DrawYours(ImGui gui, ImRect label, ImRect words, string time)
	{
		float row = gui.GetRowHeight();
		Write(gui, _you, PlayerManager.Instance.GetChatColor(), label, row * _headlineSize, 0.5f);
		WriteDigits(gui, time, Color.HudStyle.Text.Default, words, row * _timeSize, false);
	}

	/// <summary>A medal's time and how far off it you are: all green with a check once it is reached.</summary>
	private static void DrawMedalTime(ImGui gui, ImRect words, FinishView view, FinishRow time)
	{
		float row = gui.GetRowHeight();
		ImRect numbers = new(words.X, words.Y, words.W - row * _checkRows, words.H);

		WriteDigits(gui, TimeFormatter.FormatTime(time.Time),
			time.Reached ? view.Ahead : Color.HudStyle.Text.Default, numbers, row * _timeSize, false);
		WriteDigits(gui, TimeFormatter.FormatDelta(time.Gap), GapColor(view, time), numbers, row * _timeSize, true);
		DrawCheck(gui, words, numbers.Right, view, time);
	}

	private static Color32 GapColor(FinishView view, FinishRow time)
	{
		return time.Reached ? view.Ahead : view.Behind;
	}

	/// <summary>The check of a medal reached, behind what ends at <paramref name="left" />.</summary>
	private static void DrawCheck(ImGui gui, ImRect words, float left, FinishView view, FinishRow time)
	{
		if (!time.Reached)
		{
			return;
		}

		float size = gui.GetRowHeight() * _iconRows;
		ImRect check = new(left + gui.GetRowHeight() * (_checkRows - _iconRows), words.Center.y - size * 0.5f, size, size);

		UiIcons.Draw(gui, Shadow(gui, check), UiIcon.Check, _shadow);
		UiIcons.Draw(gui, check, UiIcon.Check, view.Ahead);
	}

	/// <summary>A line between the title and the times.</summary>
	private static void DrawSeparator(ImGui gui, ImRect rect)
	{
		float thickness = gui.GetRowHeight() * _separatorRows;
		ImRect line = new(rect.X, rect.Center.y - thickness * 0.5f, rect.W, thickness);

		gui.Canvas.Rect(Shadow(gui, line), _shadow);
		gui.Canvas.Rect(line, Color.HudStyle.Text.Default);
	}

	/// <summary>A text over its shadow.</summary>
	private static void Write(ImGui gui, string text, Color32 color, ImRect rect, float size, float alignX)
	{
		UiText.Draw(gui, text, _shadow, Shadow(gui, rect), size, alignX);
		UiText.Draw(gui, text, color, rect, size, alignX);
	}

	/// <summary>A time or a gap over its shadow.</summary>
	private static void WriteDigits(ImGui gui, string text, Color32 color, ImRect rect, float size, bool right)
	{
		UiText.Digits(gui, text, _shadow, Shadow(gui, rect), size, right);
		UiText.Digits(gui, text, color, rect, size, right);
	}

	private static ImRect Shadow(ImGui gui, ImRect rect)
	{
		float offset = gui.GetRowHeight() * _shadowRows;

		return new ImRect(rect.X + offset, rect.Y - offset, rect.W, rect.H);
	}

	/// <summary>The part of a row right of the pictures, where every title, time and note starts.</summary>
	private static ImRect Words(ImGui gui, ImRect rect)
	{
		float left = gui.GetRowHeight() * (_labelRows + _gapRows);

		return new ImRect(rect.X + left, rect.Y, rect.W - left, rect.H);
	}
}
