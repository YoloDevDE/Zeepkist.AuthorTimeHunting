using System;
using System.Collections.Generic;
using AuthorTimeHunting.RunBar;
using AuthorTimeHunting.Sound;
using AuthorTimeHunting.Util;
using Imui.Controls;
using Imui.Core;
using Imui.Style;
using UnityEngine;

namespace AuthorTimeHunting.UI.Toolkit;

/// <summary>
///     The pieces every ATH panel is built from: a medal counter, the run timeline, a label/value row, a button strip.
/// </summary>
public static class UiWidgets
{
	/// <summary>How big a heading is, as a multiple of the theme's text.</summary>
	public const float HeadingSize = 0.95f;

	/// <summary>How far a card's outline reaches past the card: its 2 px offset and its widest stroke.</summary>
	private const float _outlineRoom = 4f;

	/// <summary>
	///     A plain button, its symbol in the accent and its word side by side in the middle. It stands up under the
	///     pointer and sinks while held, like <see cref="IconTile" />.
	/// </summary>
	public static bool ActionButton(ImGui gui, ImRect rect, UiIcon icon, string label, Color32 accent, bool enabled)
	{
		if (!enabled)
		{
			DrawAction(gui, rect, icon, label, Color.Style.Surface.Track, Color.Style.Text.Muted, Color.Style.Text.Muted);

			return false;
		}

		uint id = gui.GetNextControlId();
		bool focused = UiFocus.Register(id, rect);
		bool clicked = gui.InvisibleButton(id, rect) || UiFocus.Accepted(id);
		float hover = UiMotion.Hover(id, gui.IsControlHovered(id) || focused);
		float press = UiMotion.Press(id, gui.IsControlActive(id));

		ImRect drawn = Lift(rect, hover, press);

		Outline(gui, drawn, drawn.H * 0.2f);
		DrawAction(gui, drawn, icon, label, Face(hover, press), accent, Color.Style.Text.Strong);

		return clicked;
	}

	/// <summary>A small Back button on the left of its own row. No row at all on a controller, where B goes back.</summary>
	public static bool Back(ImGui gui)
	{
		if (UiFocus.PadInUse)
		{
			return false;
		}

		ImRect row = UiMetrics.ButtonRow(gui);

		return BackButton(gui, new ImRect(row.X, row.Y, BackWidth(gui, row.H), row.H));
	}

	/// <summary>A plain Back button where the caller puts it, for the keyboard and the mouse only.</summary>
	public static bool BackButton(ImGui gui, ImRect rect)
	{
		if (UiFocus.PadInUse)
		{
			return false;
		}

		return ActionButton(gui, rect, UiIcon.Back, "Back", Color.Style.Action.Back, true);
	}

	/// <summary>How wide a Back button of this height is: its word and room for its symbol.</summary>
	public static float BackWidth(ImGui gui, float height)
	{
		return UiText.Width(gui, "Back", gui.Style.Layout.TextSize) + height * 2.2f;
	}

	/// <summary>A two column table for <see cref="Line" />s, its first column as wide as a label needs.</summary>
	public static void BeginLines(ImGui gui)
	{
		gui.BeginTable(2);
		gui.TableSetColumnWidth(0, UiMetrics.LabelWidth(gui.GetLayoutWidth()));
	}

	public static bool Button(ImGui gui, ImRect rect, string label)
	{
		uint id = gui.GetNextControlId();

		UiSounds.Add(id);

		return gui.Button(id, label.AsSpan(), rect);
	}

	/// <summary>
	///     The outlined face a plain button stands on, lifted under the pointer and sunk while held. Returns where
	///     the face ended up, which is where the button's content goes.
	/// </summary>
	public static ImRect ButtonFace(ImGui gui, ImRect rect, uint id, bool focused)
	{
		float hover = UiMotion.Hover(id, gui.IsControlHovered(id) || focused);
		float press = UiMotion.Press(id, gui.IsControlActive(id));

		ImRect drawn = Lift(rect, hover, press);

		Outline(gui, drawn, drawn.H * 0.2f);
		gui.Canvas.Rect(drawn, Face(hover, press), drawn.H * 0.2f);

		return drawn;
	}

	/// <summary>
	///     One choice on a fullscreen menu: its symbol, what it does, and a line saying what that means, on a tile the
	///     whole of which is the button. Under the pointer it grows, lights its edge in the accent and points onward.
	/// </summary>
	public static bool Card(ImGui gui, ImRect rect, UiIcon icon, string title, string caption, Color32 accent, bool enabled)
	{
		if (!enabled)
		{
			DrawCard(
				gui,
				rect,
				icon,
				title,
				caption,
				Color.Style.Surface.Track,
				Color.Style.Text.Muted,
				Color.Style.Text.Muted,
				0f
			);

			return false;
		}

		return CardButton(gui, rect, icon, title, caption, accent, false);
	}

	/// <summary>One of <paramref name="count" /> cards side by side, a <see cref="UiMetrics.Gap" /> apart.</summary>
	public static ImRect CardColumn(ImGui gui, ImRect row, int index, int count)
	{
		float gap = UiMetrics.Gap(gui);
		float width = (row.W - gap * (count - 1)) / count;

		return new ImRect(row.X + index * (width + gap), row.Y, width, row.H);
	}

	public static ImRect Cell(ImRect row, ReadOnlySpan<float> weights, int column)
	{
		float offset = 0f;

		for (int i = 0; i < column; i++)
		{
			offset += weights[i];
		}

		return new ImRect(row.X + row.W * offset, row.Y, row.W * weights[column], row.H);
	}

	public static bool Clickable(ImGui gui, ImRect row)
	{
		uint id = gui.GetNextControlId();
		bool focused = UiFocus.Register(id, row);
		bool clicked = gui.InvisibleButton(id, row) || UiFocus.Accepted(id);

		if (gui.IsControlHovered(id) || focused)
		{
			gui.Canvas.Rect(row, Color.Style.Surface.Track, row.H * 0.2f);
		}

		return clicked;
	}

	public static ImRect Column(ImGui gui, ImRect row, int index, int count)
	{
		float gap = gui.Style.Layout.InnerSpacing;
		float width = (row.W - gap * (count - 1)) / count;

		return new ImRect(row.X + index * (width + gap), row.Y, width, row.H);
	}

	/// <summary>The flat face of a plain button that cannot be pressed right now.</summary>
	public static void DisabledFace(ImGui gui, ImRect rect)
	{
		gui.Canvas.Rect(rect, Color.Style.Surface.Track, rect.H * 0.2f);
	}

	/// <summary>A plain button that is only its symbol, in the accent. It stands up and sinks like the others.</summary>
	public static bool GlyphButton(ImGui gui, ImRect rect, UiIcon icon, Color32 accent, bool enabled)
	{
		if (!enabled)
		{
			DisabledFace(gui, rect);
			UiIcons.Draw(gui, Glyph(rect), icon, Color.Style.Text.Muted);

			return false;
		}

		uint id = gui.GetNextControlId();
		bool focused = UiFocus.Register(id, rect);
		bool clicked = gui.InvisibleButton(id, rect) || UiFocus.Accepted(id);
		ImRect drawn = ButtonFace(gui, rect, id, focused);

		UiIcons.Draw(gui, Glyph(drawn), icon, accent);

		return clicked;
	}

	public static void Heading(ImGui gui, ImRect rect, string text)
	{
		UiText.Draw(gui, text, Color.Style.Text.Section, rect, gui.Style.Layout.TextSize * HeadingSize, 0f);
	}

	public static bool IconButton(ImGui gui, ImRect rect, UiIcon icon, string label, Color32 accent)
	{
		return IconButton(gui, rect, icon, label, accent, true);
	}

	public static bool IconButton(ImGui gui, ImRect rect, UiIcon icon, string label, Color32 accent, bool enabled)
	{
		if (!enabled)
		{
			DrawDisabled(gui, rect, icon, label);
			return false;
		}

		uint id = gui.GetNextControlId();

		UiFocus.Register(id, rect);

		ImStyleButton previous = gui.Style.Button;

		gui.Style.Button.Normal.BackColor = accent;
		gui.Style.Button.Hovered.BackColor = Lighten(accent, 1.35f);
		gui.Style.Button.Pressed.BackColor = Lighten(accent, 0.75f);
		gui.Style.Button.Normal.FrontColor = Color.Style.Surface.White;
		gui.Style.Button.Hovered.FrontColor = Color.Style.Surface.White;
		gui.Style.Button.Pressed.FrontColor = Color.Style.Surface.White;

		bool pressed;

		try
		{
			pressed = gui.Button(id, ReadOnlySpan<char>.Empty, rect) || UiFocus.Accepted(id);
		}
		finally
		{
			gui.Style.Button = previous;
		}

		DrawIconLabel(gui, rect, icon, label, Color.Style.Surface.White);

		return pressed;
	}

	/// <summary>The same as <see cref="MedalCount" />, with one of ATH's own icons where the medal would be.</summary>
	public static void IconCount(ImGui gui, ImRect rect, UiIcon icon, int count, Color32 colour)
	{
		float iconSize = Mathf.Min(rect.H, rect.W * 0.5f);
		ImRect iconRect = rect.TakeLeft(iconSize, gui.Style.Layout.InnerSpacing, out ImRect countRect);

		Color32 tint = count == 0 ? UiText.Muted(gui) : colour;

		UiIcons.Draw(gui, iconRect, icon, tint);

		UiText.Draw(gui, UiNumbers.Text(count), tint, countRect, gui.Style.Layout.TextSize * 1.5f, 0f);
	}

	/// <summary>
	///     A button that is its symbol over a word: the shape carries it at a glance and the word settles which one
	///     it was.
	/// </summary>
	public static bool IconTile(ImGui gui, ImRect rect, UiIcon icon, string label, Color32 accent, bool enabled)
	{
		if (!enabled)
		{
			DrawTile(gui, rect, icon, label, Color.Style.Surface.Track, Color.Style.Text.Muted);

			return false;
		}

		uint id = gui.GetNextControlId();
		bool focused = UiFocus.Register(id, rect);
		bool clicked = gui.InvisibleButton(id, rect) || UiFocus.Accepted(id);
		float hover = UiMotion.Hover(id, gui.IsControlHovered(id) || focused);
		float press = UiMotion.Press(id, gui.IsControlActive(id));

		ImRect drawn = Lift(rect, hover, press);

		Outline(gui, drawn, drawn.H * 0.16f);
		DrawTile(gui, drawn, icon, label, Shade(accent, hover, press), Color.Style.Surface.White);

		return clicked;
	}

	public static void Line(ImGui gui, string label, string value, Color32 valueColour)
	{
		gui.TableNextRow();
		gui.TableNextColumn();
		gui.Text(label.AsSpan(), UiText.Muted(gui));
		gui.TableNextColumn();
		gui.Text(value.AsSpan(), valueColour);
	}

	/// <summary>The game's own medal, or a dot in its color where the mod has not got a copy of the art yet.</summary>
	public static void Medal(ImGui gui, ImRect rect, Texture2D medal, Color32 tint)
	{
		if (medal == null)
		{
			gui.Canvas.Circle(rect.Center, Mathf.Min(rect.W, rect.H) * 0.3f, tint);

			return;
		}

		gui.Image(medal, Square(rect), true);
	}

	public static void MedalCount(ImGui gui, ImRect rect, Texture2D medal, int count, Color32 colour)
	{
		float iconSize = Mathf.Min(rect.H, rect.W * 0.5f);
		ImRect icon = rect.TakeLeft(iconSize, gui.Style.Layout.InnerSpacing, out ImRect countRect);

		Color32 tint = count == 0 ? Color.Style.Text.Muted : colour;

		Medal(gui, icon, medal, tint);

		UiText.Draw(gui, UiNumbers.Text(count), tint, countRect, gui.Style.Layout.TextSize * 1.5f, 0f);
	}

	/// <summary>
	///     An entry of a menu column, as a console menu lists them: the name in capitals, lit by a bar with an accent
	///     edge while <paramref name="selected" />. A pointer only hovers while the controller is not driving, so a
	///     mouse left resting on a row does not fight the focus. A row that <paramref name="leadsOn" /> to another
	///     column takes right as a press too; one that starts a hunt does not.
	/// </summary>
	public static CardState MenuRow(ImGui gui, ImRect rect, string label, Color32 accent, bool selected, bool leadsOn)
	{
		uint id = gui.GetNextControlId();
		bool focused = UiFocus.Register(id, rect);
		bool clicked = gui.InvisibleButton(id, rect) || UiFocus.Accepted(id) || (leadsOn && UiFocus.Advanced(id));
		bool hovered = focused || (!UiFocus.Active && gui.IsControlHovered(id));
		float hover = UiMotion.Hover(id, hovered);

		DrawMenuRow(gui, rect, label, accent, selected ? 1f : hover * 0.5f);

		if (clicked)
		{
			return CardState.Pressed;
		}

		return hovered ? CardState.Hovered : CardState.Idle;
	}

	/// <summary>
	///     One gamemode on the Play page, in the same raised block as <see cref="Card" />. The chosen one is filled
	///     with the accent, keeps its edge lit and wears a check. <paramref name="symbol" /> draws into the square it
	///     is given, in the color it is given.
	/// </summary>
	public static bool ModeCard(
		ImGui gui,
		ImRect rect,
		Action<ImRect, Color32> symbol,
		string title,
		string tagline,
		Color32 accent,
		bool chosen
	)
	{
		uint id = gui.GetNextControlId();
		bool focused = UiFocus.Register(id, rect);
		bool clicked = gui.InvisibleButton(id, rect) || UiFocus.Accepted(id);
		float hover = UiMotion.Hover(id, gui.IsControlHovered(id) || focused);
		float press = UiMotion.Press(id, gui.IsControlActive(id));
		float lit = chosen ? 1f : hover;

		ImRect drawn = Grow(rect, hover, press);

		gui.Canvas.RectOutline(
			new ImRect(drawn.X - 2f, drawn.Y - 2f, drawn.W + 4f, drawn.H + 4f),
			Color32.Lerp(Color.Style.Surface.Outline, accent, lit),
			1f + 2f * lit,
			drawn.H * 0.1f
		);

		if (chosen)
		{
			DrawModeCard(
				gui,
				drawn,
				symbol,
				title,
				tagline,
				Shade(accent, hover, press),
				Color.Style.Surface.White,
				Color.Style.Surface.White,
				true
			);

			return clicked;
		}

		DrawModeCard(gui, drawn, symbol, title, tagline, Face(hover, press), accent, Color.Style.Text.Strong, false);

		return clicked;
	}

	/// <summary>The piece of a row that starts <paramref name="distance" /> from its left edge, or from its right one.</summary>
	public static ImRect Piece(ImRect row, float distance, float width, bool fromRight)
	{
		float x = fromRight ? row.Right - distance - width : row.X + distance;

		return new ImRect(x, row.Y, width, row.H);
	}

	/// <summary>The same tile filled with its accent: the one choice on a menu that says "start here".</summary>
	public static bool PrimaryCard(ImGui gui, ImRect rect, UiIcon icon, string title, string caption, Color32 accent)
	{
		return CardButton(gui, rect, icon, title, caption, accent, true);
	}

	/// <summary>A hairline across the layout with room above and below it, so what follows reads as its own section.</summary>
	public static void Rule(ImGui gui)
	{
		ImRect band = gui.AddLayoutRectWithSpacing(gui.GetLayoutWidth(), gui.Style.Layout.Spacing * 2f);

		gui.Canvas.Rect(new ImRect(band.X, band.Center.y - 0.5f, band.W, 1f), Color.Style.Text.Muted);
	}

	/// <summary>
	///     The hour, left to right, one block per stretch already spent, the rest of it empty, with a notch after
	///     every minute. <paramref name="minute" /> is how much of the hour one minute is.
	/// </summary>
	public static void Timeline(ImGui gui, ImRect rect, IReadOnlyList<TimelineSegment> segments, float minute)
	{
		float radius = rect.H * 0.5f;

		gui.Canvas.Rect(rect, Color.Style.Surface.Track, radius);
		gui.Canvas.PushRectMask(rect, radius);

		try
		{
			Segments(gui, rect, segments);
			Notches(gui, rect, minute);
		}
		finally
		{
			gui.Canvas.PopRectMask();
		}
	}

	/// <summary>The same hour standing up: top to bottom, the notches across it.</summary>
	public static void TimelineDown(ImGui gui, ImRect rect, IReadOnlyList<TimelineSegment> segments, float minute)
	{
		float radius = rect.W * 0.5f;

		gui.Canvas.Rect(rect, Color.Style.Surface.Track, radius);
		gui.Canvas.PushRectMask(rect, radius);

		try
		{
			SegmentsDown(gui, rect, segments);
			NotchesDown(gui, rect, minute);
		}
		finally
		{
			gui.Canvas.PopRectMask();
		}
	}

	/// <summary>
	///     A plain button with its symbol and word on the left and a value on the right, such as what pressing it
	///     would cost.
	/// </summary>
	public static bool ValueButton(
		ImGui gui,
		ImRect rect,
		UiIcon icon,
		string label,
		string value,
		Color32 valueColour,
		Action<ImRect> badge,
		bool enabled
	)
	{
		if (!enabled)
		{
			DrawValue(gui, rect, icon, label, value, Color.Style.Surface.Track, Color.Style.Text.Muted, valueColour, badge);

			return false;
		}

		uint id = gui.GetNextControlId();
		bool focused = UiFocus.Register(id, rect);
		bool clicked = gui.InvisibleButton(id, rect) || UiFocus.Accepted(id);
		float hover = UiMotion.Hover(id, gui.IsControlHovered(id) || focused);
		float press = UiMotion.Press(id, gui.IsControlActive(id));

		ImRect drawn = Lift(rect, hover, press);

		Outline(gui, drawn, drawn.H * 0.2f);
		DrawValue(gui, drawn, icon, label, value, Face(hover, press), Color.Style.Text.Strong, valueColour, badge);

		return clicked;
	}

	private static bool CardButton(ImGui gui, ImRect rect, UiIcon icon, string title, string caption, Color32 accent, bool filled)
	{
		uint id = gui.GetNextControlId();
		bool focused = UiFocus.Register(id, rect);
		bool clicked = gui.InvisibleButton(id, rect) || UiFocus.Accepted(id);
		float hover = UiMotion.Hover(id, gui.IsControlHovered(id) || focused);
		float press = UiMotion.Press(id, gui.IsControlActive(id));

		ImRect drawn = Grow(rect, hover, press);

		gui.Canvas.RectOutline(
			new ImRect(drawn.X - 2f, drawn.Y - 2f, drawn.W + 4f, drawn.H + 4f),
			Color32.Lerp(Color.Style.Surface.Outline, accent, hover),
			1f + 2f * hover,
			drawn.H * 0.1f
		);

		if (filled)
		{
			DrawCard(
				gui,
				drawn,
				icon,
				title,
				caption,
				Shade(accent, hover, press),
				Color.Style.Surface.White,
				Color.Style.Surface.White,
				hover
			);

			return clicked;
		}

		DrawCard(gui, drawn, icon, title, caption, Face(hover, press), accent, Color.Style.Text.Strong, hover);

		return clicked;
	}

	/// <summary>Symbol and word as one group, centered. A word too long for the button shrinks rather than overlap.</summary>
	private static void DrawAction(
		ImGui gui,
		ImRect rect,
		UiIcon icon,
		string label,
		Color32 back,
		Color32 glyphColour,
		Color32 front
	)
	{
		float size = Mathf.Min(gui.Style.Layout.TextSize * 1.1f, rect.H * 0.42f);
		float glyph = rect.H * 0.48f;
		float gap = rect.H * 0.15f;
		float pad = rect.H * 0.25f;
		float text = Mathf.Max(0f, Mathf.Min(UiText.Width(gui, label, size), rect.W - pad * 2f - glyph - gap));
		float x = rect.X + (rect.W - glyph - gap - text) * 0.5f;

		gui.Canvas.Rect(rect, back, rect.H * 0.2f);
		UiIcons.Draw(gui, new ImRect(x, rect.Y + (rect.H - glyph) * 0.5f, glyph, glyph), icon, glyphColour);
		UiText.Draw(gui, label, front, new ImRect(x + glyph + gap, rect.Y, text, rect.H), size, 0f);
	}

	/// <summary>
	///     A raised block: the accent as a stripe down the left edge, the symbol beside it, the title in capitals with
	///     the caption under it, and a pointer at the right edge that shows as <paramref name="hover" /> rises.
	/// </summary>
	private static void DrawCard(
		ImGui gui,
		ImRect rect,
		UiIcon icon,
		string title,
		string caption,
		Color32 back,
		Color32 accent,
		Color32 front,
		float hover
	)
	{
		float radius = rect.H * 0.1f;
		float stripe = Mathf.Max(4f, rect.H * 0.06f);
		float pad = rect.H * 0.12f;
		float glyph = Mathf.Min(rect.H * 0.4f, rect.W * 0.15f);
		float pointer = rect.H * 0.16f;
		float left = rect.X + stripe + pad;
		float wordsLeft = left + glyph + pad;

		gui.Canvas.Rect(rect, back, radius);
		DrawCardEdges(gui, rect, accent, stripe, radius);
		UiIcons.Draw(gui, new ImRect(left, rect.Center.y - glyph * 0.5f, glyph, glyph), icon, accent);
		DrawCardWords(
			gui,
			new ImRect(wordsLeft, rect.Y + pad, rect.Right - pad * 1.5f - pointer - wordsLeft, rect.H - pad * 2f),
			title,
			caption,
			front,
			Color32.Lerp(front, back, 0.35f)
		);

		if (hover <= 0f)
		{
			return;
		}

		Color32 lit = new(accent.r, accent.g, accent.b, (byte)(accent.a * hover));
		float reach = pad * 0.5f * (1f - hover);

		UiIcons.Draw(
			gui,
			new ImRect(rect.Right - pad - pointer - reach, rect.Center.y - pointer * 0.5f, pointer, pointer),
			UiIcon.Play,
			lit
		);
	}

	/// <summary>The stripe down the left and a darker band along the bottom, both clipped to the tile's rounded corners.</summary>
	private static void DrawCardEdges(ImGui gui, ImRect rect, Color32 accent, float stripe, float radius)
	{
		gui.Canvas.PushRectMask(rect, radius);

		try
		{
			gui.Canvas.Rect(new ImRect(rect.X, rect.Y, rect.W, rect.H * 0.3f), new Color32(0, 0, 0, 48));
			gui.Canvas.Rect(new ImRect(rect.X, rect.Y, stripe, rect.H), accent);
		}
		finally
		{
			gui.Canvas.PopRectMask();
		}
	}

	/// <summary>
	///     Title and up to two lines of caption as one block, centered in the height they are given. A title too wide
	///     for the tile shrinks to fit.
	/// </summary>
	private static void DrawCardWords(
		ImGui gui,
		ImRect words,
		string title,
		string caption,
		Color32 titleColour,
		Color32 captionColour
	)
	{
		string upper = title.ToUpperInvariant();
		float titleSize = UiText.Fit(gui, upper, gui.Style.Layout.TextSize * 1.25f, words.W);

		float captionSize = gui.Style.Layout.TextSize * 0.9f;
		float gap = gui.Style.Layout.InnerSpacing;
		float head = UiText.LineHeight(gui, titleSize);
		float body = Mathf.Min(UiText.LineHeight(gui, captionSize) * 2f, Mathf.Max(0f, words.H - head - gap));
		float top = words.Center.y + (head + gap + body) * 0.5f;

		UiText.Draw(gui, upper, titleColour, new ImRect(words.X, top - head, words.W, head), titleSize, 0f);
		UiText.Wrapped(gui, caption, captionColour, new ImRect(words.X, top - head - gap - body, words.W, body), captionSize);
	}

	private static void DrawDisabled(ImGui gui, ImRect rect, UiIcon icon, string label)
	{
		gui.Canvas.Rect(rect, Color.Style.Surface.Track, rect.H * 0.2f);
		DrawIconLabel(gui, rect, icon, label, Color.Style.Text.Muted);
	}

	/// <summary>
	///     The icon at the left of a button and its label in the room right of it, centered there and shrunk to fit,
	///     so a narrow button never draws the two over each other.
	/// </summary>
	private static void DrawIconLabel(ImGui gui, ImRect rect, UiIcon icon, string label, Color32 colour)
	{
		float inset = rect.H * 0.25f;
		ImRect words = new(rect.X + rect.H, rect.Y, rect.W - rect.H - inset, rect.H);

		UiIcons.Draw(gui, new ImRect(rect.X + inset, rect.Y + inset, rect.H - inset * 2f, rect.H - inset * 2f), icon, colour);
		UiText.Centre(gui, label, colour, words, UiText.Fit(gui, label, gui.Style.Layout.TextSize, words.W));
	}

	/// <summary>A menu row lit to <paramref name="light" />: 1 is the selected row, a hovered one gets half of it.</summary>
	private static void DrawMenuRow(ImGui gui, ImRect rect, string label, Color32 accent, float light)
	{
		float edge = Mathf.Max(3f, rect.H * 0.08f);
		float pad = rect.H * 0.35f;
		Color32 bar = Color.Style.Surface.TileHovered;
		ImRect words = new(rect.X + edge + pad, rect.Y, rect.W - edge - pad * 2f, rect.H);

		gui.Canvas.Rect(rect, new Color32(bar.r, bar.g, bar.b, (byte)(bar.a * light)));
		gui.Canvas.Rect(new ImRect(rect.X, rect.Y, edge, rect.H), new Color32(accent.r, accent.g, accent.b, (byte)(255 * light)));
		UiText.Draw(
			gui,
			label.ToUpperInvariant(),
			Color32.Lerp(Color.Style.Text.Muted, Color.Style.Text.Strong, light),
			words,
			gui.Style.Layout.TextSize * 1.05f,
			0f
		);
	}

	/// <summary>
	///     The stripe and band of <see cref="DrawCard" />, the symbol beside the stripe, the name in capitals with the
	///     tagline under it, and a check in the top right corner of the chosen one.
	/// </summary>
	private static void DrawModeCard(
		ImGui gui,
		ImRect rect,
		Action<ImRect, Color32> symbol,
		string title,
		string tagline,
		Color32 back,
		Color32 accent,
		Color32 front,
		bool chosen
	)
	{
		float radius = rect.H * 0.1f;
		float stripe = Mathf.Max(4f, rect.H * 0.06f);
		float pad = rect.H * 0.16f;
		float side = rect.H - pad * 2f;
		float check = rect.H * 0.2f;

		gui.Canvas.Rect(rect, back, radius);
		DrawCardEdges(gui, rect, accent, stripe, radius);

		ImRect inner = new(rect.X + stripe + pad, rect.Y + pad, rect.W - stripe - pad * 2f - check, side);
		ImRect glyph = inner.TakeLeft(side, pad, out ImRect words);

		symbol(glyph, accent);
		DrawCardWords(gui, words, title, tagline, front, Color32.Lerp(front, back, 0.35f));

		if (!chosen)
		{
			return;
		}

		UiIcons.Draw(
			gui,
			new ImRect(rect.Right - pad * 0.6f - check, rect.Top - pad * 0.6f - check, check, check),
			UiIcon.Check,
			front
		);
	}

	private static void DrawTile(ImGui gui, ImRect rect, UiIcon icon, string label, Color32 back, Color32 front)
	{
		float pad = rect.H * 0.12f;

		// The caption is a share of the tile as well as of the theme, so that a smaller tile keeps
		// its symbol. Sized off the theme alone, a tile half the height gave the fixed line of text
		// most of the room and left the icon a sliver.
		float labelSize = Mathf.Min(gui.Style.Layout.TextSize * 0.75f, rect.H * 0.26f);

		gui.Canvas.Rect(rect, back, rect.H * 0.16f);

		ImRect inner = new(rect.X + pad, rect.Y + pad, rect.W - pad * 2f, rect.H - pad * 2f);
		ImRect glyph = inner.TakeTop(inner.H - UiText.LineHeight(gui, labelSize), 0f, out ImRect caption);

		UiIcons.Draw(gui, glyph, icon, front);
		UiText.Centre(gui, label, front, caption, labelSize);
	}

	/// <summary>The icon and label on the left, the value on the right with <paramref name="badge" /> drawn behind it.</summary>
	private static void DrawValue(
		ImGui gui,
		ImRect rect,
		UiIcon icon,
		string label,
		string value,
		Color32 back,
		Color32 front,
		Color32 valueColour,
		Action<ImRect> badge
	)
	{
		float size = Mathf.Min(gui.Style.Layout.TextSize * 0.95f, rect.H * 0.5f);
		float glyph = rect.H * 0.5f;
		float pad = rect.H * 0.3f;
		float gap = rect.H * 0.2f;
		ImRect inner = new(rect.X + pad, rect.Y, rect.W - pad * 2f, rect.H);

		gui.Canvas.Rect(rect, back, rect.H * 0.2f);
		UiIcons.Draw(gui, new ImRect(inner.X, rect.Y + (rect.H - glyph) * 0.5f, glyph, glyph), icon, front);
		UiText.Draw(gui, label, front, new ImRect(inner.X + glyph + gap, rect.Y, inner.W - glyph - gap, rect.H), size, 0f);
		UiText.Draw(gui, value, valueColour, new ImRect(inner.X, rect.Y, inner.W - glyph - gap, rect.H), size, 1f);
		badge(new ImRect(inner.Right - glyph, rect.Y + (rect.H - glyph) * 0.5f, glyph, glyph));
	}

	/// <summary>The three states of a plain button, as one color: resting, lit, pushed in.</summary>
	private static Color32 Face(float hover, float press)
	{
		Color32 lit = Color32.Lerp(Color.Style.Surface.Button, Color.Style.Surface.ButtonHovered, hover);

		return Color32.Lerp(lit, Color.Style.Surface.ButtonPressed, press);
	}

	/// <summary>The square in the middle of a glyph button its symbol is drawn in.</summary>
	private static ImRect Glyph(ImRect rect)
	{
		float size = Mathf.Min(rect.W, rect.H) * 0.6f;

		return new ImRect(rect.Center.x - size * 0.5f, rect.Center.y - size * 0.5f, size, size);
	}

	/// <summary>
	///     The tile under the pointer grows a little around its middle, and the one being held shrinks back. It grows
	///     the same amount on every side, and never past its rect with its outline, so a wide card stays in its column.
	/// </summary>
	private static ImRect Grow(ImRect rect, float hover, float press)
	{
		float inset = _outlineRoom + rect.H * (0.05f * (1f - hover) + 0.04f * press);

		return rect.WithPadding(inset);
	}

	/// <summary>The button under the pointer stands up, and the one being held sinks past where it started.</summary>
	private static ImRect Lift(ImRect rect, float hover, float press)
	{
		float rise = rect.H * (0.03f * hover - 0.02f * press);

		return new ImRect(rect.X, rect.Y + rise, rect.W, rect.H);
	}

	private static Color32 Lighten(Color32 colour, float factor)
	{
		return new Color32(
			(byte)Mathf.Clamp(colour.r * factor, 0f, 255f),
			(byte)Mathf.Clamp(colour.g * factor, 0f, 255f),
			(byte)Mathf.Clamp(colour.b * factor, 0f, 255f),
			colour.a
		);
	}

	/// <summary>A dark hairline where each minute ends, so how much is spent and how much is left can be counted.</summary>
	private static void Notches(ImGui gui, ImRect rect, float minute)
	{
		if (minute <= 0f)
		{
			return;
		}

		for (int passed = 1; passed * minute < 1f; passed++)
		{
			gui.Canvas.Rect(new ImRect(rect.X + rect.W * passed * minute, rect.Y, 1f, rect.H), Color.Style.Surface.Shade);
		}
	}

	private static void NotchesDown(ImGui gui, ImRect rect, float minute)
	{
		if (minute <= 0f)
		{
			return;
		}

		for (int passed = 1; passed * minute < 1f; passed++)
		{
			gui.Canvas.Rect(new ImRect(rect.X, rect.Top - rect.H * passed * minute, rect.W, 1f), Color.Style.Surface.Shade);
		}
	}

	/// <summary>A hairline behind the fill, drawn as a rect one pixel bigger on every side.</summary>
	private static void Outline(ImGui gui, ImRect rect, float radius)
	{
		gui.Canvas.Rect(new ImRect(rect.X - 1f, rect.Y - 1f, rect.W + 2f, rect.H + 2f), Color.Style.Surface.Outline, radius);
	}

	private static void Segments(ImGui gui, ImRect rect, IReadOnlyList<TimelineSegment> segments)
	{
		float hairline = Mathf.Max(1f, rect.H * 0.12f);
		float x = rect.X;

		foreach (TimelineSegment segment in segments)
		{
			float width = rect.W * Mathf.Clamp01(segment.Fraction);
			x += width;

			if (width <= 0f)
			{
				continue;
			}

			gui.Canvas.Rect(new ImRect(x - width, rect.Y, Mathf.Max(1f, width - hairline), rect.H), segment.Colour);
		}
	}

	private static void SegmentsDown(ImGui gui, ImRect rect, IReadOnlyList<TimelineSegment> segments)
	{
		float hairline = Mathf.Max(1f, rect.W * 0.12f);
		float y = rect.Top;

		foreach (TimelineSegment segment in segments)
		{
			float height = rect.H * Mathf.Clamp01(segment.Fraction);
			y -= height;

			if (height <= 0f)
			{
				continue;
			}

			float drawn = Mathf.Max(1f, height - hairline);

			gui.Canvas.Rect(new ImRect(rect.X, y + height - drawn, rect.W, drawn), segment.Colour);
		}
	}

	/// <summary>The same three states for a button whose fill is its accent.</summary>
	private static Color32 Shade(Color32 accent, float hover, float press)
	{
		Color32 lit = Color32.Lerp(accent, Lighten(accent, 1.35f), hover);

		return Color32.Lerp(lit, Lighten(accent, 0.75f), press);
	}

	private static ImRect Square(ImRect rect)
	{
		float size = Mathf.Min(rect.W, rect.H);

		return new ImRect(rect.X + (rect.W - size) * 0.5f, rect.Y + (rect.H - size) * 0.5f, size, size);
	}
}
