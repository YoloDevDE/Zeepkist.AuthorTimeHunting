using System;
using AuthorTimeHunting.RunBar;
using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.Util;
using Imui.Core;
using UnityEngine;

namespace AuthorTimeHunting.LevelCard;

/// <summary>"Attempt 3 of 5" on the left and the time spent on the level on the right, in one line.</summary>
public static class EffortRow
{
	/// <summary>How tall the line is, in rows.</summary>
	public const float Rows = 1.2f;

	private const string _attempt = "Attempt ";

	/// <summary>What stands between a number and its limit.</summary>
	private const string _of = " of ";

	/// <summary>How big the numbers are against the theme's text.</summary>
	private const float _numberSize = 1.2f;

	public static void Draw(ImGui gui, RunHudView view, ImRect row)
	{
		float text = gui.Style.Layout.TextSize;
		float size = text * _numberSize;
		string[] numbers = Parts(view.Attempts);
		Color32 color = AttemptColor(numbers);
		float x = UiText.Run(gui, _attempt, Color.Style.Text.Muted, row, row.X, text);

		x = UiText.Run(gui, numbers[0], color, row, x, size);

		if (numbers.Length == 2)
		{
			x = UiText.Run(gui, _of, Color.Style.Text.Muted, row, x, text);
			UiText.Run(gui, numbers[1], color, row, x, size);
		}

		DrawTime(gui, Parts(view.LevelDuration), row);
	}

	/// <summary>Red on the level's last attempt, "3 of 3", as on the Start Banner.</summary>
	private static Color32 AttemptColor(string[] numbers)
	{
		bool last = numbers.Length == 2 && numbers[0] == numbers[1];

		return last ? Color.Style.Attempt.Last : Color.Style.Attempt.Number;
	}

	/// <summary>"02:10", or "02:10 of 05:00" on a level with a time limit.</summary>
	private static void DrawTime(ImGui gui, string[] times, ImRect row)
	{
		float text = gui.Style.Layout.TextSize;
		string limit = times.Length == 2 ? _of + times[1] : "";
		ImRect time = new(row.X, row.Y, row.W - UiText.Width(gui, limit, text), row.H);

		UiText.Right(gui, limit, Color.Style.Text.Muted, row, text);
		UiText.Digits(gui, times[0], Color.Style.Text.Yours, time, text * _numberSize, true);
	}

	private static string[] Parts(string value)
	{
		return value.Split([_of], StringSplitOptions.None);
	}
}
