using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.Util;
using Imui.Controls;
using Imui.Core;
using Imui.Rendering;
using UnityEngine;

namespace AuthorTimeHunting.Cards;

/// <summary>
///     How a card looks, in the frame of a trophy's card: its name, its symbol in a glow, what it does, and how long it
///     counts at the bottom. Green is good, red is bad, and orange is both.
/// </summary>
public static class CardFace
{
	/// <summary>How much of a card is left to see once another one was picked.</summary>
	public const float Passed = 0.25f;

	/// <summary>The frame, the room inside it and the corners, against the card's width.</summary>
	private const float _border = 0.02f;

	private const float _pad = 0.07f;

	private const float _radius = 0.06f;

	/// <summary>How tall the name, the picture and the line with the levels are, against the card.</summary>
	private const float _nameShare = 0.1f;

	private const float _artShare = 0.34f;

	private const float _spanShare = 0.11f;

	private const float _symbolShare = 0.6f;

	private const float _tint = 0.16f;

	private const float _faceTint = 0.05f;

	/// <summary>How strongly the face lights up under the pointer, and how far the card rises.</summary>
	private const float _hoverTint = 0.12f;

	private const float _lift = 0.03f;

	/// <summary>How big the text is, against the width of its lines, and the smallest it may get to fit.</summary>
	private const float _textShare = 0.095f;

	private const float _smallest = 0.6f;

	/// <summary><paramref name="hover" /> and <paramref name="shown" /> go from 0 to 1: how lit and how opaque it is.</summary>
	public static void Draw(ImGui gui, ImRect rect, HuntCard card, int levels, float hover, float shown)
	{
		int firstVertex = gui.MeshBuffer.VerticesCount;

		Paint(gui, new ImRect(rect.X, rect.Y + rect.H * _lift * hover, rect.W, rect.H), card, card.Span(levels), hover);
		Fade(gui, firstVertex, shown);
	}

	public static Color32 Accent(HuntCard card)
	{
		if (card.Effect == CardEffect.DoubleCards)
		{
			return Color.Style.Status.Overtime;
		}

		return card.Good ? Color.Style.Status.Positive : Color.Style.Status.Bad;
	}

	private static void Paint(ImGui gui, ImRect rect, HuntCard card, string duration, float hover)
	{
		Color32 accent = Accent(card);
		Color32 back = Color.Style.Surface.Panel;
		float border = rect.W * _border * (1f + hover);
		float pad = rect.W * _pad;
		ImRect face = rect.WithPadding(border);
		ImRect inner = rect.WithPadding(rect.W * _border + pad);
		ImRect name = new(inner.X, inner.Top - rect.H * _nameShare, inner.W, rect.H * _nameShare);
		ImRect art = new(inner.X, name.Y - pad * 0.5f - rect.H * _artShare, inner.W, rect.H * _artShare);
		ImRect span = new(inner.X, inner.Y, inner.W, rect.H * _spanShare);

		back.a = 255;
		gui.Canvas.Rect(rect, accent, rect.W * _radius);
		gui.Canvas.Rect(face, back, rect.W * _radius * 0.7f);
		gui.Canvas.Rect(face, Faded(accent, _faceTint + _hoverTint * hover), rect.W * _radius * 0.7f);
		UiText.Centre(gui, card.Name, Color.Style.Text.Strong, name, UiText.Fit(gui, card.Name, name.H * 0.8f, name.W));
		DrawArt(gui, art, card.Icon, accent);
		DrawText(gui, new ImRect(inner.X, span.Top + pad, inner.W, art.Y - span.Top - pad * 2f), card.Text);
		gui.Canvas.Rect(span, Faded(accent, _tint), span.H * 0.5f);
		UiText.Centre(gui, duration, Color.Style.Text.Strong, span, UiText.Fit(gui, duration, span.H * 0.6f, span.W - pad * 2f));
	}

	private static void DrawArt(ImGui gui, ImRect rect, UiIcon icon, Color32 accent)
	{
		float side = rect.H * _symbolShare;

		gui.Canvas.Rect(rect, Faded(accent, _tint), rect.H * 0.08f);
		gui.Canvas.Circle(rect.Center, rect.H * 0.45f, Faded(accent, _tint));
		UiIcons.Draw(gui, new ImRect(rect.Center.x - side * 0.5f, rect.Center.y - side * 0.5f, side, side), icon, accent);
	}

	/// <summary>The words in the middle of their room, smaller when they need more of it.</summary>
	private static void DrawText(ImGui gui, ImRect room, string text)
	{
		float size = room.W * _textShare;
		float smallest = size * _smallest;

		while (size > smallest && UiCardText.Height(gui, text, room.W, size) > room.H)
		{
			size *= 0.95f;
		}

		float height = UiCardText.Height(gui, text, room.W, size);

		UiCardText.Draw(gui, text, new ImRect(room.X, room.Center.y - height * 0.5f, room.W, height), size,
			UiAlign.Centered);
	}

	/// <summary>Imui can only darken what it draws, so the alpha of every vertex drawn since is scaled.</summary>
	private static void Fade(ImGui gui, int firstVertex, float shown)
	{
		ImMeshBuffer buffer = gui.MeshBuffer;

		for (int index = firstVertex; index < buffer.VerticesCount && shown < 1f; index++)
		{
			buffer.Vertices[index].Color.a = (byte)(buffer.Vertices[index].Color.a * shown);
		}
	}

	private static Color32 Faded(Color32 color, float opacity)
	{
		color.a = (byte)(color.a * opacity);

		return color;
	}
}
