using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using AuthorTimeHunting.Share;
using AuthorTimeHunting.UI.Toolkit;
using Imui.Controls;
using Imui.Core;
using UnityEngine;

namespace AuthorTimeHunting.RunBar;

/// <summary>
///     The rule code on the Hunt Bar's tab: always there, with a button that copies it once the Hunt Controls are out.
///     How far they are out is <c>ease</c>, from 0 to 1.
/// </summary>
public static class RunBarCode
{
	/// <summary>How big the code is, as a multiple of the theme's text.</summary>
	private const float _textSize = 0.7f;

	/// <summary>How big the copy button is, in rows.</summary>
	private const float _copyRows = 1.1f;

	/// <summary>One word of a code, or one typed number like "-T47". A line only breaks between them.</summary>
	private static readonly Regex _word = new("-?[A-Z]?[^-A-Z]+|.");

	/// <summary>
	///     The code in lines no wider than <paramref name="width" />, unless a single word is. None while it is
	///     switched off, or for a player in a lobby hunt, who has no code.
	/// </summary>
	public static List<string> Lines(ImGui gui, RunHudView view, float width)
	{
		if (!Plugin.Instance.MyConfig.ShowRunBarCode.Value || view.RuleCode == null)
		{
			return [];
		}

		List<string> lines = [];

		foreach (Match word in _word.Matches(view.RuleCode))
		{
			AddWord(gui, lines, word.Value, width);
		}

		return lines;
	}

	/// <summary>How much room the code takes with the copy button at its right.</summary>
	public static Vector2 BesideSize(ImGui gui, List<string> lines, float ease)
	{
		if (lines.Count == 0)
		{
			return Vector2.zero;
		}

		Vector2 text = TextSize(gui, lines);

		return new Vector2(text.x + CopyRoom(gui) * ease, Mathf.Max(text.y, CopySize(gui) * ease));
	}

	/// <summary>How much room the code takes with the copy button under it.</summary>
	public static Vector2 StackedSize(ImGui gui, List<string> lines, float ease)
	{
		if (lines.Count == 0)
		{
			return Vector2.zero;
		}

		Vector2 text = TextSize(gui, lines);

		return new Vector2(text.x, text.y + CopyRoom(gui) * ease);
	}

	/// <summary>The code with the copy button at its right, both centered in <paramref name="area" />.</summary>
	public static void DrawBeside(ImGui gui, ImRect area, RunHudView view, List<string> lines, float ease)
	{
		if (lines.Count == 0)
		{
			return;
		}

		Vector2 text = TextSize(gui, lines);
		ImRect place = RunBarBand.Centered(area, text.x + CopyRoom(gui) * ease, text.y);
		float copy = CopySize(gui);

		DrawLines(gui, new ImRect(place.X, place.Y, text.x, text.y), lines);
		DrawCopy(gui, area, new ImRect(place.X + text.x + CopyRoom(gui) - copy, area.Center.y - copy * 0.5f, copy, copy),
			view, ease);
	}

	/// <summary>The code with the copy button under it, both centered in <paramref name="area" />.</summary>
	public static void DrawStacked(ImGui gui, ImRect area, RunHudView view, List<string> lines, float ease)
	{
		if (lines.Count == 0)
		{
			return;
		}

		Vector2 text = TextSize(gui, lines);
		ImRect place = RunBarBand.Centered(area, text.x, text.y + CopyRoom(gui) * ease);
		float copy = CopySize(gui);

		DrawLines(gui, new ImRect(place.X, place.Top - text.y, text.x, text.y), lines);
		DrawCopy(gui, area, new ImRect(area.Center.x - copy * 0.5f, place.Top - text.y - CopyRoom(gui), copy, copy),
			view, ease);
	}

	private static void AddWord(ImGui gui, List<string> lines, string word, float width)
	{
		if (lines.Count == 0 || UiText.Width(gui, lines[lines.Count - 1] + word, FontSize(gui)) > width)
		{
			lines.Add(word);
			return;
		}

		lines[lines.Count - 1] += word;
	}

	private static void DrawLines(ImGui gui, ImRect rect, List<string> lines)
	{
		float height = rect.H / lines.Count;

		for (int line = 0; line < lines.Count; line++)
		{
			UiText.Centre(gui, lines[line], UiText.Default(gui),
				new ImRect(rect.X, rect.Top - height * (line + 1), rect.W, height), FontSize(gui));
		}
	}

	/// <summary>The copy button, only as much of it as lies in <paramref name="area" />. Not there while fully in.</summary>
	private static void DrawCopy(ImGui gui, ImRect area, ImRect button, RunHudView view, float ease)
	{
		if (ease <= 0f)
		{
			return;
		}

		gui.Canvas.PushClipRect(area);

		try
		{
			if (UiWidgets.GlyphButton(gui, button, UiIcon.Copy, UiText.Default(gui), true))
			{
				RuleCodeClipboard.Copy(view.RuleCode);
			}
		}
		finally
		{
			gui.Canvas.PopClipRect();
		}
	}

	private static Vector2 TextSize(ImGui gui, List<string> lines)
	{
		float size = FontSize(gui);

		return new Vector2(lines.Max(line => UiText.Width(gui, line, size)) + 1f,
			lines.Count * UiText.LineHeight(gui, size));
	}

	private static float FontSize(ImGui gui)
	{
		return gui.Style.Layout.TextSize * _textSize;
	}

	private static float CopySize(ImGui gui)
	{
		return gui.GetRowHeight() * _copyRows;
	}

	/// <summary>The copy button and the gap between it and the code.</summary>
	private static float CopyRoom(ImGui gui)
	{
		return CopySize(gui) + gui.Style.Layout.InnerSpacing;
	}
}
