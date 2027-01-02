using System.Collections.Generic;
using System.Linq;
using AuthorTimeHunting.Developer;
using AuthorTimeHunting.Hud;
using AuthorTimeHunting.QuickEdit;
using AuthorTimeHunting.RunBar;
using AuthorTimeHunting.Service;
using AuthorTimeHunting.States.Ath;
using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.Util;
using Imui.Controls;
using Imui.Core;
using UnityEngine;

namespace AuthorTimeHunting.GameUi;

/// <summary>
///     The finish in the middle of the screen, written straight over the race: the medal with its title, under them the times in
///     one column with the gaps behind them and a check on every medal reached. The titles and times all start on one line.
/// </summary>
public class FinishPanel(ModServices services) : HudElement("ATH Finish Panel", HudTarget.FinishPanel)
{
	private const string _you = "YOU";

	private const string _best = "PB";

	private const string _attempt = "Attempt";

	private const string _of = "of";

	private const string _result = "Result:";

	/// <summary>
	///     Sizes in rows: the panel's least width, the room around its parts, the column of the medals and YOU, and the gap between
	///     it and the times.
	/// </summary>
	private const float _widthRows = 17.5f;

	private const float _padRows = 0.9f;

	private const float _labelRows = 2.2f;

	private const float _gapRows = 0.9f;

	/// <summary>
	///     How tall the headline, the line under it, a time's row and the gap over the first one are, and the room a check takes,
	///     in rows.
	/// </summary>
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

	/// <summary>What a gap is at least as wide as, so the signs stand under each other, and the room before it beside a time, in rows.</summary>
	private const string _gapTemplate = "00.000";

	private const float _columnGapRows = 1.1f;

	/// <summary>How big a medal beside a time and the check behind it are, in rows.</summary>
	private const float _iconRows = 1.5f;

	/// <summary>How far down and to the right the shadow under everything written falls, in rows.</summary>
	private const float _shadowRows = 0.09f;

	/// <summary>How far under the screen's top the panel is, as a share of its height, where no Hunt Bar hangs over it.</summary>
	private const float _topShare = 0.13f;

	/// <summary>The dark brown of the shadow under the game's own texts.</summary>
	private static readonly Color32 _shadow = new(60, 24, 14, 255);

	private readonly UiFadeIn _fade = new(0f);

	/// <summary>A made-up finish to look at, or null for the one on the track.</summary>
	public FinishView Preview { get; set; }

	public override UiFadeIn OwnFade => _fade;

	public override HudWindow Window => Plugin.Instance.MyConfig.FinishPanelWindow;

	protected override float BaseScale => 1f;

	/// <summary>The finish to show: a made-up one, the one on the track, or an example while the HUD Editor sets the panel up.</summary>
	private FinishView View
	{
		get
		{
			if (services.HudPanel.Edits(HudTarget.FinishPanel))
			{
				return SampleFinish.Author();
			}

			return Preview ?? services.RaceTime.Finish;
		}
	}

	/// <summary>In the middle of the top, and under the Hunt Bar where that hangs there.</summary>
	public override ImRect? Dock(ImGui gui, Vector2 size)
	{
		ImRect screen = gui.Canvas.SafeScreenRect;
		float x = screen.Center.x - size.x * 0.5f + Window.OffsetX.Value;
		float y = screen.Top - TopGap(gui, screen) - size.y - Window.OffsetY.Value;

		return HudStack.OnScreen(gui, new ImRect(x, y, size.x, size.y));
	}

	/// <summary>The next finish fades in. One only covered for a moment is back at once.</summary>
	public override void Rest()
	{
		if (View != null)
		{
			return;
		}

		_fade.Restart();
	}

	public override bool Shows(RunHudView view)
	{
		if (!Plugin.Instance.MyConfig.ShowFinishPanel.Value || View == null)
		{
			return false;
		}

		return View != services.RaceTime.Finish || !IsCovered();
	}

	/// <summary>Without the Warning Frame: by default it has no back that one could go around.</summary>
	protected override void DrawBack(ImGui gui, ImRect rect, RunHudView view)
	{
		float radius = RunBarBand.Radius(gui);

		gui.Canvas.Rect(rect, UiWindow.Back(gui, Opacity), radius);
		QuickEditFrame.Draw(gui, rect, radius, HudTarget.FinishPanel);
	}

	protected override void DrawContent(ImGui gui, ImRect rect, RunHudView view, AthCtx ctx)
	{
		FinishView finish = View;
		float row = gui.GetRowHeight();
		List<FinishRow> rows = Shown(finish);
		UiColumn body = new(rect.WithPadding(row * _padRows), row);

		DrawHeadline(gui, body.Row(_headlineRows), finish);

		if (finish.Line != null)
		{
			Write(gui, finish.Line, Color.HudStyle.Text.Default, body.Row(_lineRows), row * _lineSize, 0f);
		}

		DrawSeparator(gui, body.Row(_partGapRows));

		foreach (FinishRow time in rows)
		{
			DrawTime(gui, body.Row(_timeRows), rows, time);
		}
	}

	/// <summary>It has nothing to click, so a click on it still reaches the game.</summary>
	protected override void DrawOnScreen(ImGui gui, ImRect rect, RunHudView view, AthCtx ctx)
	{
		DrawBack(gui, rect, view);
		DrawContent(gui, rect, view, ctx);
	}

	protected override Vector2 Size(ImGui gui, RunHudView view, AthCtx ctx)
	{
		FinishView finish = View;
		float row = gui.GetRowHeight();
		float pad = row * _padRows;
		List<FinishRow> rows = Shown(finish);
		float words = Mathf.Max(HeadlineWidth(gui, finish), LineWidth(gui, finish), TimesWidth(gui, rows));
		float line = finish.Line == null ? 0f : _lineRows;
		float times = _partGapRows + _timeRows * rows.Count;

		return new Vector2(Mathf.Max(row * _widthRows, words + pad * 2f), pad * 2f + row * (_headlineRows + line + times));
	}

	/// <summary>The attempt and the limit, red after the level's last one, as on the Start Banner.</summary>
	private static Color32 AttemptColor(FinishView view)
	{
		bool last = view.AttemptLimit > 0 && view.Attempt >= view.AttemptLimit;

		return last ? Color.HudStyle.Attempt.Last : Color.HudStyle.Attempt.Number;
	}

	/// <summary>The check of a medal reached, behind what ends at <paramref name="left" />.</summary>
	private static void DrawCheck(ImGui gui, ImRect words, float left, FinishRow time)
	{
		if (!time.Reached)
		{
			return;
		}

		float size = gui.GetRowHeight() * _iconRows;
		ImRect check = new(left + gui.GetRowHeight() * (_checkRows - _iconRows), words.Center.y - size * 0.5f, size, size);

		UiIcons.Draw(gui, Shadow(gui, check), UiIcon.Check, _shadow);
		UiIcons.Draw(gui, check, UiIcon.Check, Color.HudStyle.Split.Good);
	}

	/// <summary>Only the gap, its last digit at <paramref name="right" /> over your time's, and the signs under each other.</summary>
	private static void DrawGap(ImGui gui, ImRect words, float right, FinishRow time, string gap)
	{
		float size = gui.GetRowHeight() * _timeSize;
		string sign = time.Gap > 0d ? "+" : "-";
		float digits = Mathf.Max(UiText.DigitsWidth(gui, gap, size), UiText.DigitsWidth(gui, _gapTemplate, size));
		Color32 color = GapColor(time);

		WriteDigits(gui, gap, color, new ImRect(words.X, words.Y, right - words.X, words.H), size, true);
		Write(gui, sign, color, new ImRect(right - digits - size, words.Y, size, words.H), size, 1f);
		DrawCheck(gui, words, right, time);
	}

	/// <summary>A line between the title and the times.</summary>
	private static void DrawSeparator(ImGui gui, ImRect rect)
	{
		float thickness = gui.GetRowHeight() * _separatorRows;
		ImRect line = new(rect.X, rect.Center.y - thickness * 0.5f, rect.W, thickness);

		gui.Canvas.Rect(Shadow(gui, line), _shadow);
		gui.Canvas.Rect(line, Color.HudStyle.Text.Default);
	}

	/// <summary>The time over yours, and the gap in brackets in a column of its own behind it.</summary>
	private static void DrawTimeAndGap(ImGui gui, ImRect words, float right, float gaps, FinishRow time)
	{
		float size = gui.GetRowHeight() * _timeSize;
		float end = right + gui.GetRowHeight() * _columnGapRows + gaps;

		WriteDigits(
			gui,
			TimeFormatter.FormatTime(time.Time),
			Color.HudStyle.Text.Default,
			new ImRect(words.X, words.Y, right - words.X, words.H),
			size,
			true
		);
		WriteDigits(gui, InBrackets(time), GapColor(time), new ImRect(right, words.Y, end - right, words.H), size, true);
		DrawCheck(gui, words, end, time);
	}

	private static Color32 GapColor(FinishRow time)
	{
		return time.Ahead ? Color.HudStyle.Split.Good : Color.HudStyle.Split.Bad;
	}

	private static float GapsWidth(ImGui gui, List<FinishRow> rows)
	{
		return rows.Max(time => UiText.DigitsWidth(gui, InBrackets(time), gui.GetRowHeight() * _timeSize));
	}

	private static float HeadlineWidth(ImGui gui, FinishView view)
	{
		float title = gui.GetRowHeight() * _iconRows + Space(gui) + RunWidth(gui, view.Title);

		float limit = view.AttemptLimit > 0 ? RunWidth(gui, _of) + RunWidth(gui, view.AttemptLimit.ToString()) : 0f;

		return RunWidth(gui, _attempt) + RunWidth(gui, view.Attempt.ToString()) + limit + RunWidth(gui, _result) + title;
	}

	private static string InBrackets(FinishRow time)
	{
		return $"({TimeFormatter.FormatDelta(time.Gap)})";
	}

	/// <summary>How much room the line under the headline takes, with some to spare, or rounding makes it shrink.</summary>
	private static float LineWidth(ImGui gui, FinishView view)
	{
		float size = gui.GetRowHeight() * _lineSize;

		return view.Line == null ? 0f : UiText.Width(gui, view.Line, size) + size;
	}

	/// <summary>How wide the widest time is. All of them end where it does.</summary>
	private static float NumbersWidth(ImGui gui, List<FinishRow> rows)
	{
		return rows.Max(time => UiText.DigitsWidth(gui, TimeFormatter.FormatTime(time.Time), gui.GetRowHeight() * _timeSize));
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

	private static ImRect Shadow(ImGui gui, ImRect rect)
	{
		float offset = gui.GetRowHeight() * _shadowRows;

		return new ImRect(rect.X + offset, rect.Y - offset, rect.W, rect.H);
	}

	/// <summary>Your best time only where its setting wants it.</summary>
	private static List<FinishRow> Shown(FinishView view)
	{
		bool best = Plugin.Instance.MyConfig.ShowFinishBest.Value;

		return view.Rows.Where(row => best || row.Kind != FinishRowKind.Best).ToList();
	}

	private static float Space(ImGui gui)
	{
		return gui.GetRowHeight() * _headlineSize * _spaceShare;
	}

	/// <summary>How much room the times take, with a check behind them.</summary>
	private static float TimesWidth(ImGui gui, List<FinishRow> rows)
	{
		float row = gui.GetRowHeight();
		float times = row * (_labelRows + _gapRows + _checkRows) + NumbersWidth(gui, rows);

		if (rows.Count == 1 || Plugin.Instance.MyConfig.FinishFormat.Value != FinishFormat.TimesAndGaps)
		{
			return times;
		}

		return times + row * _columnGapRows + GapsWidth(gui, rows);
	}

	/// <summary>The part of a row right of the pictures, where every title, time and note starts.</summary>
	private static ImRect Words(ImGui gui, ImRect rect)
	{
		float left = gui.GetRowHeight() * (_labelRows + _gapRows);

		return new ImRect(rect.X + left, rect.Y, rect.W - left, rect.H);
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

	/// <summary>In one line: "Attempt 7 Result:" or "Attempt 3 of 5 Result:", the medal and what the attempt brought.</summary>
	private void DrawHeadline(ImGui gui, ImRect rect, FinishView view)
	{
		float icon = gui.GetRowHeight() * _iconRows;
		float x = rect.X;

		x = Run(gui, _attempt, Color.HudStyle.Text.Strong, rect, x);
		x = Run(gui, view.Attempt.ToString(), AttemptColor(view), rect, x);

		if (view.AttemptLimit > 0)
		{
			x = Run(gui, _of, Color.HudStyle.Text.Strong, rect, x);
			x = Run(gui, view.AttemptLimit.ToString(), AttemptColor(view), rect, x);
		}

		x = Run(gui, _result, Color.HudStyle.Text.Strong, rect, x);

		UiWidgets.Medal(
			gui,
			new ImRect(x, rect.Center.y - icon * 0.5f, icon, icon),
			services.Medals.Of(view.Picture),
			Color.HudStyle.Surface.White
		);
		Run(gui, view.Title, view.TitleColor, rect, x + icon + Space(gui));
	}

	/// <summary>The medal, PB, or YOU in your chat color.</summary>
	private void DrawLabel(ImGui gui, ImRect label, FinishRow time)
	{
		float row = gui.GetRowHeight();

		switch (time.Kind)
		{
			case FinishRowKind.Yours:
				Write(gui, _you, PlayerManager.Instance.GetChatColor(), label, row * _headlineSize, 0.5f);
				break;
			case FinishRowKind.Best:
				Write(gui, _best, Color.HudStyle.Text.Default, label, row * _headlineSize, 0.5f);
				break;
			default:
				UiWidgets.Medal(
					gui,
					RunBarBand.Centered(label, row * _iconRows, row * _iconRows),
					services.Medals.Of(time.Medal),
					Color.HudStyle.Surface.White
				);
				break;
		}
	}

	private void DrawTime(ImGui gui, ImRect rect, List<FinishRow> rows, FinishRow time)
	{
		DrawLabel(gui, new ImRect(rect.X, rect.Y, gui.GetRowHeight() * _labelRows, rect.H), time);

		ImRect words = Words(gui, rect);

		if (time.Kind == FinishRowKind.Yours)
		{
			WriteDigits(
				gui,
				TimeFormatter.FormatTime(time.Time),
				Color.HudStyle.Text.Yours,
				words,
				gui.GetRowHeight() * _timeSize,
				false
			);
			return;
		}

		float numbers = words.X + NumbersWidth(gui, rows);

		switch (Plugin.Instance.MyConfig.FinishFormat.Value)
		{
			case FinishFormat.ShortGaps:
				DrawGap(gui, words, numbers, time, TimeFormatter.FormatGap(time.Gap, true));
				break;
			case FinishFormat.SpacedGaps:
				DrawGap(gui, words, numbers, time, TimeFormatter.FormatGap(time.Gap, false));
				break;
			default:
				DrawTimeAndGap(gui, words, numbers, GapsWidth(gui, rows), time);
				break;
		}
	}

	/// <summary>The game's own menus and photo mode hide its texts at the finish, so they hide the panel too.</summary>
	private bool IsCovered()
	{
		PlayerManager manager = PlayerManager.Instance;

		return !GameStateObserver.IsRacing || GameStateObserver.IsGamePaused || services.Stay.ShowsResults || manager == null ||
		       manager.currentMaster == null || manager.currentMaster.isPhotoMode;
	}

	/// <summary>Under the Hunt Bar with its controls out, where that hangs in the middle of the top, so neither covers the other.</summary>
	private float TopGap(ImGui gui, ImRect screen)
	{
		PluginConfig config = Plugin.Instance.MyConfig;
		bool hangs = config.ShowRunBar.Value && config.RunBarLayout.Value == HudLayout.Horizontal &&
		             config.RunBarVertical.Value == HudVertical.Top;
		float least = screen.H * _topShare;

		return hangs ? Mathf.Max(least, services.RunOverlay.Footprint.y + UiMetrics.Margin(gui)) : least;
	}
}
