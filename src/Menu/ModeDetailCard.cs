using System.Collections.Generic;
using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.Util;
using Imui.Controls;
using Imui.Core;
using UnityEngine;

namespace AuthorTimeHunting.Menu;

/// <summary>
///     The card beside the menus' rows, in the look of a trophy's card: a frame in the mode's color, its name, a
///     picture, what the mode is about, its rules, and why it cannot start right now.
/// </summary>
public static class ModeDetailCard
{
	/// <summary>The shape of a real picture, as a level's thumbnail has it, and of the box around a symbol.</summary>
	private const float _pictureShape = 9f / 16f;

	private const float _symbolShape = 0.3f;

	/// <summary>How much of the area's height the picture keeps when long words need the rest.</summary>
	private const float _leastPicture = 0.25f;

	/// <summary>How much of the art box's height the symbol takes.</summary>
	private const float _symbolShare = 0.6f;

	/// <summary>How strongly the art box and each of the two circles in it are tinted with the mode's accent.</summary>
	private const float _tint = 0.16f;

	private const float _glow = 0.12f;

	/// <summary>How strongly the card itself is tinted with it.</summary>
	private const float _faceTint = 0.05f;

	private const float _titleSize = 1.4f;

	/// <summary>The smallest the text may get to fit all of it, against the theme's.</summary>
	private const float _smallest = 0.7f;

	/// <summary>The room over the blocker, against the text size.</summary>
	private const float _blockerGap = 0.7f;

	/// <summary>
	///     Draws the card from the top of <paramref name="area" /> down, as tall as its words need and never taller
	///     than the area. <paramref name="rules" /> are the ones the card lists, none where the page has them elsewhere;
	///     <paramref name="blocker" /> is null while the mode can start.
	/// </summary>
	public static void Draw(ImGui gui, ImRect area, ModeDetail detail, IReadOnlyList<string> rules, string blocker)
	{
		float pad = UiMetrics.Gap(gui);
		float border = Mathf.Max(3f, pad * 0.35f);
		float inset = pad + border;
		float width = area.W - inset * 2f;

		if (width <= 0f || area.H <= inset * 2f)
		{
			return;
		}

		float title = UiText.LineHeight(gui, gui.Style.Layout.TextSize * _titleSize);
		float free = area.H - title - inset * 2f - pad * 1.5f
		             - WordsHeight(gui, detail, rules, blocker, width, gui.Style.Layout.TextSize);
		float art = Mathf.Min(width * (detail.Picture == null ? _symbolShape : _pictureShape),
			Mathf.Max(free, area.H * _leastPicture));
		float room = area.H - title - art - inset * 2f - pad * 1.5f;
		float size = FittedSize(gui, detail, rules, blocker, width, room);
		float height = Mathf.Min(area.H, area.H - room + WordsHeight(gui, detail, rules, blocker, width, size));
		ImRect card = new(area.X, area.Top - height, area.W, height);
		ImRect inner = card.WithPadding(inset);
		ImRect name = new(inner.X, inner.Top - title, inner.W, title);
		ImRect picture = new(inner.X, name.Y - pad * 0.5f - art, inner.W, art);

		DrawFrame(gui, card, border, detail.Accent);
		UiText.Draw(gui, detail.Title.ToUpperInvariant(), Color.Style.Text.Strong, name,
			gui.Style.Layout.TextSize * _titleSize, 0.5f);
		DrawPicture(gui, picture, detail);
		gui.Canvas.PushClipRect(card);

		try
		{
			DrawWords(gui, new ImRect(inner.X, inner.Y, inner.W, picture.Y - pad - inner.Y), detail, rules, blocker, size);
		}
		finally
		{
			gui.Canvas.PopClipRect();
		}
	}

	private static void DrawFrame(ImGui gui, ImRect card, float border, Color32 accent)
	{
		float radius = border * 3f;
		ImRect face = card.WithPadding(border);
		Color32 back = Color.Style.Surface.Panel;

		back.a = 255;
		gui.Canvas.Rect(card, accent, radius);
		gui.Canvas.Rect(face, back, radius * 0.7f);
		gui.Canvas.Rect(face, Faded(accent, _faceTint), radius * 0.7f);
	}

	/// <summary>The mode's own picture, else its symbol in a glow of its accent.</summary>
	private static void DrawPicture(ImGui gui, ImRect rect, ModeDetail detail)
	{
		if (detail.Picture != null)
		{
			UiThumbnail.DrawCover(gui, rect, detail.Picture, 0f);
			return;
		}

		float side = rect.H * _symbolShare;

		gui.Canvas.Rect(rect, Faded(detail.Accent, _tint), rect.H * 0.08f);
		gui.Canvas.Circle(rect.Center, rect.H * 0.48f, Faded(detail.Accent, _glow));
		gui.Canvas.Circle(rect.Center, rect.H * 0.42f, Faded(detail.Accent, _glow));
		detail.Symbol(new ImRect(rect.Center.x - side * 0.5f, rect.Center.y - side * 0.5f, side, side),
			Color.Style.Surface.White);
	}

	/// <summary>The text size, made smaller until the words fit into <paramref name="room" />.</summary>
	private static float FittedSize(ImGui gui, ModeDetail detail, IReadOnlyList<string> rules, string blocker, float width,
		float room)
	{
		float size = gui.Style.Layout.TextSize;
		float smallest = size * _smallest;

		while (size > smallest && WordsHeight(gui, detail, rules, blocker, width, size) > room)
		{
			size *= 0.95f;
		}

		return size;
	}

	/// <summary>How tall <see cref="DrawWords" /> comes out.</summary>
	private static float WordsHeight(ImGui gui, ModeDetail detail, IReadOnlyList<string> rules, string blocker, float width,
		float size)
	{
		float height = UiCardText.Height(gui, detail.Description, width, size) + RuleList.Height(gui, rules, width, size);

		if (blocker == null)
		{
			return height;
		}

		return height + _blockerGap * size + UiCardText.Height(gui, Warning(blocker), width, size);
	}

	/// <summary>The description in the middle, the rules at the left under their headings, and the blocker.</summary>
	private static void DrawWords(ImGui gui, ImRect rect, ModeDetail detail, IReadOnlyList<string> rules, string blocker,
		float size)
	{
		float top = rect.Top - UiCardText.Height(gui, detail.Description, rect.W, size);

		UiCardText.Draw(gui, detail.Description, rect, size, UiAlign.Justified);

		RuleList.Draw(gui, new ImRect(rect.X, rect.Y, rect.W, top - rect.Y), rules, size, detail.Accent);
		top -= RuleList.Height(gui, rules, rect.W, size);

		if (blocker == null)
		{
			return;
		}

		top -= _blockerGap * size;
		UiCardText.Draw(gui, Warning(blocker), new ImRect(rect.X, rect.Y, rect.W, top - rect.Y), size, UiAlign.Centered);
	}

	private static string Warning(string blocker)
	{
		return $"**{blocker}|warning**";
	}

	private static Color32 Faded(Color32 colour, float opacity)
	{
		colour.a = (byte)(colour.a * opacity);

		return colour;
	}
}
