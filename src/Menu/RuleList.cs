using System.Collections.Generic;
using System.Linq;
using AuthorTimeHunting.UI.Toolkit;
using Imui.Controls;
using Imui.Core;
using UnityEngine;

namespace AuthorTimeHunting.Menu;

/// <summary>A gamemode's rules under their headings, each with a dot in front of it.</summary>
public static class RuleList
{
	/// <summary>The rules against the text size they are given.</summary>
	private const float _ruleSize = 0.92f;

	/// <summary>The room over a heading and over any other line, against the text size.</summary>
	private const float _headingGap = 0.7f;

	private const float _lineGap = 0.3f;

	/// <summary>How far a rule stands in from the edge, with its dot in that room.</summary>
	private const float _indent = 0.8f;

	private const float _dotSize = 0.13f;

	/// <summary>The smallest the text gets to fit all rules, against the theme's.</summary>
	private const float _smallest = 0.7f;

	/// <summary>How tall the rules come out <paramref name="width" /> wide.</summary>
	public static float Height(ImGui gui, IReadOnlyList<string> rules, float width, float size)
	{
		return rules.Sum(rule => GapOver(rule) * size
		                         + UiCardText.Height(gui, rule, width - Indent(rule, size), size * _ruleSize));
	}

	/// <summary>The rules from the top of <paramref name="rect" /> down.</summary>
	public static void Draw(ImGui gui, ImRect rect, IReadOnlyList<string> rules, float size, Color32 accent)
	{
		float top = rect.Top;

		foreach (string rule in rules)
		{
			float indent = Indent(rule, size);
			float height = UiCardText.Height(gui, rule, rect.W - indent, size * _ruleSize);

			top -= GapOver(rule) * size + height;
			DrawRule(gui, new ImRect(rect.X + indent, top, rect.W - indent, height), rule, size, accent);
		}
	}

	/// <summary>The same in text as big as all of them fit into <paramref name="rect" />, cut off where even the smallest does not.</summary>
	public static void DrawFitted(ImGui gui, ImRect rect, IReadOnlyList<string> rules, Color32 accent)
	{
		float size = gui.Style.Layout.TextSize;
		float smallest = size * _smallest;

		while (size > smallest && Height(gui, rules, rect.W, size) > rect.H)
		{
			size *= 0.95f;
		}

		gui.Canvas.PushClipRect(rect);

		try
		{
			Draw(gui, rect, rules, size, accent);
		}
		finally
		{
			gui.Canvas.PopClipRect();
		}
	}

	/// <summary>A rule with a dot in front of its first line, or a heading over the next ones.</summary>
	private static void DrawRule(ImGui gui, ImRect rect, string rule, float size, Color32 accent)
	{
		UiCardText.Draw(gui, rule, rect, size * _ruleSize, UiAlign.Left);

		if (UiCardText.IsHeading(rule))
		{
			return;
		}

		float line = UiText.LineHeight(gui, size * _ruleSize);

		gui.Canvas.Circle(new Vector2(rect.X - size * _indent * 0.5f, rect.Top - line * 0.5f), size * _dotSize, accent);
	}

	private static float Indent(string rule, float size)
	{
		return UiCardText.IsHeading(rule) ? 0f : size * _indent;
	}

	private static float GapOver(string rule)
	{
		return UiCardText.IsHeading(rule) ? _headingGap : _lineGap;
	}
}
