using System.Collections.Generic;
using System.Linq;
using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.UI.Views;
using AuthorTimeHunting.Util;
using Imui.Controls;
using Imui.Core;
using UnityEngine;

namespace AuthorTimeHunting.UI.Screens;

/// <summary>
///     The card beside the Play page's gamemodes, as a console game shows the mode under its cursor: a picture, the
///     name, what the mode is about, its rules, and why it cannot start right now.
/// </summary>
public static class ModeDetailCard
{
	/// <summary>The picture is as wide as the card, in the shape of a level thumbnail.</summary>
	private const float _pictureShape = 9f / 16f;

	/// <summary>How much of the picture's height the placeholder's symbol takes.</summary>
	private const float _symbolShare = 0.55f;

	/// <summary>How strongly the placeholder picture is tinted with the mode's accent.</summary>
	private const byte _tint = 56;

	/// <summary>
	///     Draws the card from the top of <paramref name="area" /> down, as tall as its words need and never taller
	///     than the area. <paramref name="blocker" /> is null while the mode can start.
	/// </summary>
	public static void Draw(ImGui gui, ImRect area, ModeDetail detail, string blocker)
	{
		float pad = UiMetrics.Gap(gui);
		float width = area.W - pad * 2f;

		if (width <= 0f || area.H <= pad * 2f)
		{
			return;
		}

		List<(string Text, float Size, Color32 Colour)> blocks = Blocks(gui, detail, blocker);
		float picture = width * _pictureShape;
		float words = blocks.Sum(block => BlockHeight(gui, block.Text, block.Size, width));
		float height = Mathf.Min(area.H, picture + words + pad * 3f);
		ImRect card = new(area.X, area.Top - height, area.W, height);
		float radius = pad * 0.6f;

		gui.Canvas.Rect(card, Color.Style.Surface.Panel, radius);
		gui.Canvas.RectOutline(card, detail.Accent, 2f, radius);
		gui.Canvas.PushClipRect(card);

		try
		{
			DrawInside(gui, card.WithPadding(pad), picture, detail, blocks);
		}
		finally
		{
			gui.Canvas.PopClipRect();
		}
	}

	/// <summary>The words under the picture, top to bottom: name, description, one line per rule, the blocker.</summary>
	private static List<(string Text, float Size, Color32 Colour)> Blocks(ImGui gui, ModeDetail detail,
		string blocker)
	{
		float text = gui.Style.Layout.TextSize;
		List<(string Text, float Size, Color32 Colour)> blocks =
		[
			(detail.Title.ToUpperInvariant(), text * 1.4f, Color.Style.Text.Strong),
			(detail.Description, text, Color.Style.Text.Default)
		];

		blocks.AddRange(detail.Rules.Select(rule => ($"- {rule}", text * 0.9f, Color.Style.Text.Muted)));

		if (blocker != null)
		{
			blocks.Add((blocker, text, Color.Style.Status.Warning));
		}

		return blocks;
	}

	private static void DrawInside(ImGui gui, ImRect inner, float pictureHeight, ModeDetail detail,
		List<(string Text, float Size, Color32 Colour)> blocks)
	{
		float pad = UiMetrics.Gap(gui);
		ImRect picture = new(inner.X, inner.Top - pictureHeight, inner.W, pictureHeight);
		float top = picture.Y - pad;

		DrawPicture(gui, picture, detail);

		foreach ((string text, float size, Color32 colour) in blocks)
		{
			float height = UiText.WrappedHeight(gui, text, size, inner.W);

			UiText.Wrapped(gui, text, colour, new ImRect(inner.X, top - height, inner.W, height), size);
			top -= BlockHeight(gui, text, size, inner.W);
		}
	}

	/// <summary>The mode's own picture, else a placeholder: the mode's symbol on its tinted accent.</summary>
	private static void DrawPicture(ImGui gui, ImRect rect, ModeDetail detail)
	{
		if (detail.Picture != null)
		{
			gui.Image(detail.Picture, rect);

			return;
		}

		float radius = rect.H * 0.06f;
		float side = rect.H * _symbolShare;
		Color32 accent = detail.Accent;

		gui.Canvas.Rect(rect, Color.Style.Surface.Track, radius);
		gui.Canvas.Rect(rect, new Color32(accent.r, accent.g, accent.b, _tint), radius);
		detail.Symbol(new ImRect(rect.Center.x - side * 0.5f, rect.Center.y - side * 0.5f, side, side),
			Color.Style.Surface.White);
	}

	/// <summary>A block's lines and the room under it.</summary>
	private static float BlockHeight(ImGui gui, string text, float size, float width)
	{
		return UiText.WrappedHeight(gui, text, size, width) + gui.Style.Layout.InnerSpacing;
	}
}
