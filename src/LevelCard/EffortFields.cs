using System;
using AuthorTimeHunting.RunBar;
using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.Util;
using Imui.Core;
using UnityEngine;

namespace AuthorTimeHunting.LevelCard;

/// <summary>
///     The attempts and the time spent on the level, each a big number in a field of its own. Under a limit what it is out of
///     stands small behind it, in the same color.
/// </summary>
public static class EffortFields
{
	/// <summary>How tall the fields are with the gap over them, in rows.</summary>
	public const float Rows = _gapRows + _labelRows + _numberRows + _padRows * 2f;

	private const string _attemptLabel = "ATTEMPT";

	private const string _timeLabel = "ON THIS LEVEL";

	/// <summary>What stands between a number and its limit.</summary>
	private const string _of = " of ";

	private const float _gapRows = 0.25f;

	private const float _labelRows = 0.65f;

	private const float _numberRows = 1.3f;

	private const float _padRows = 0.12f;

	/// <summary>How big each text is against the theme's, and at most against the height it stands in.</summary>
	private const float _labelSize = 0.65f;

	private const float _numberSize = 1.5f;

	private const float _limitSize = 0.9f;

	private const float _mostHeight = 0.9f;

	/// <summary>How far under the number's middle the limit's is, as a share of how much smaller it is, so both stand on one line.</summary>
	private const float _baseline = 0.34f;

	/// <summary>The share of the width the attempts have; the time is longer.</summary>
	private const float _attemptShare = 0.4f;

	private const float _radiusRows = 0.3f;

	public static void Draw(ImGui gui, RunHudView view, ImRect rect)
	{
		float gap = gui.Style.Layout.InnerSpacing;
		ImRect fields = new(rect.X, rect.Y, rect.W, rect.H * (1f - _gapRows / Rows));
		ImRect attempts = new(fields.X, fields.Y, (fields.W - gap) * _attemptShare, fields.H);
		ImRect time = new(attempts.Right + gap, fields.Y, fields.W - attempts.W - gap, fields.H);

		DrawField(gui, attempts, _attemptLabel, view.Attempts, AttemptColor(view.Attempts));
		DrawField(gui, time, _timeLabel, view.LevelDuration, Color.Style.Text.Strong);
	}

	/// <summary>Red on the level's last attempt, "3 of 3", as on the Start Banner.</summary>
	private static Color32 AttemptColor(string attempts)
	{
		string[] numbers = attempts.Split([_of], StringSplitOptions.None);
		bool last = numbers.Length == 2 && numbers[0] == numbers[1];

		return last ? Color.Style.Attempt.Last : Color.Style.Attempt.Number;
	}

	private static void DrawField(ImGui gui, ImRect field, string label, string value, Color32 color)
	{
		float row = field.H / (Rows - _gapRows);
		float pad = gui.Style.Layout.InnerSpacing * 1.5f;
		float text = gui.Style.Layout.TextSize;
		ImRect number = new(field.X + pad, field.Y + row * _padRows, field.W - pad * 2f, row * _numberRows);
		ImRect head = new(number.X, number.Top, number.W, row * _labelRows);

		gui.Canvas.Rect(field, Color.Style.Surface.Tile, row * _radiusRows);
		UiText.Draw(gui, label, UiText.Muted(gui), head, Mathf.Min(text * _labelSize, head.H * _mostHeight), 0f);
		DrawNumber(gui, number, value, color, Mathf.Min(text * _numberSize, number.H * _mostHeight));
	}

	/// <summary>"2" or "02:10", and small behind it " of 3" or " of 05:00". Both shrink together until they fit.</summary>
	private static void DrawNumber(ImGui gui, ImRect rect, string value, Color32 color, float size)
	{
		int split = value.IndexOf(_of, StringComparison.Ordinal);
		string number = WholeSeconds(split < 0 ? value : value.Substring(0, split));
		string limit = split < 0 ? "" : value.Substring(split);
		float limitSize = size * _limitSize / _numberSize;
		float wide = UiText.DigitsWidth(gui, number, size) + UiText.Width(gui, limit, limitSize);
		float fit = Mathf.Min(1f, rect.W / wide);

		size *= fit;
		limitSize *= fit;

		float left = rect.X + UiText.DigitsWidth(gui, number, size);
		ImRect rest = new(left, rect.Y - (size - limitSize) * _baseline, Mathf.Max(1f, rect.Right - left) + limitSize, rect.H);

		UiText.Digits(gui, number, color, rect, size, false);

		if (split < 0)
		{
			return;
		}

		string most = limit.Substring(_of.Length);
		float end = rest.X + UiText.Width(gui, limit, limitSize);

		UiText.Run(gui, _of, UiText.Muted(gui), rest, rest.X, limitSize);
		UiText.Run(gui, most, color, rest, end - UiText.Width(gui, most, limitSize), limitSize);
	}

	/// <summary>A time without its thousandths, which only flicker at this size.</summary>
	private static string WholeSeconds(string time)
	{
		return time.Split('.')[0];
	}
}
