using System;
using System.Linq;
using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.Util;
using Imui.Controls;
using Imui.Core;
using Imui.Rendering;
using UnityEngine;

namespace AuthorTimeHunting.Trophies;

/// <summary>
///     One trophy of the collection as a trading card: a frame in its tier's color, its name, its symbol big in the
///     art box, the tier with a gem the way a card shows its rarity, a tag with where to earn it, how, and how often. One
///     not earned yet is pale; a mythic one not earned yet shows its back. Drawn small in the collection's grid and
///     big beside it, where the art grows more than the text. A run's recap draws the trophies it earned on the same card, with
///     what the run did in place of how to earn it.
/// </summary>
public static class TrophyCard
{
	/// <summary>A card's height against its width, as a trading card has it.</summary>
	private const float _aspect = 1.4f;

	/// <summary>How wide a card is, in rows.</summary>
	private const float _widthRows = 5.6f;

	/// <summary>The card's rows top down, in lines of its text. The text box takes what the rows and the art leave.</summary>
	private const float _titleLines = 1.16f;

	private const float _typeLines = 0.85f;
	private const float _tagLines = 0.74f;

	/// <summary>How much of a run trophy's text box its number takes.</summary>
	private const float _valueLines = 1.1f;

	private const float _footLines = 0.9f;

	/// <summary>The room over the tags and under them.</summary>
	private const float _gapLines = 0.15f;

	/// <summary>How fast the text grows with the card: at 1 as much as the card, less makes it finer on a big one.</summary>
	private const float _textGrowth = 0.6f;

	/// <summary>
	///     The art's share of the card's height: in the grid, small enough that a second row of tags leaves room for the
	///     text, and on a card <see cref="_bigScale" /> times as wide.
	/// </summary>
	private const float _artShare = 0.2f;

	private const float _bigArtShare = 0.34f;

	private const float _bigScale = 3f;

	/// <summary>How big the symbol is in the art box, against its height.</summary>
	private const float _symbolSize = 0.74f;

	private const float _tagSize = 0.65f;

	private const float _tagPadding = 0.9f;

	/// <summary>How big the tag with the minimum target is beside the others.</summary>
	private const float _goalTagScale = 0.9f;

	/// <summary>How far a card under the pointer or the focus rises, against its height.</summary>
	private const float _lift = 0.025f;

	/// <summary>How bright a card not earned yet is drawn.</summary>
	private const float _pale = 0.5f;

	/// <summary>
	///     The text of how to earn it against the card's text: in the grid, on a card <see cref="_bigScale" /> times as
	///     wide, and how small it may get to fit.
	/// </summary>
	private const float _howToSize = 0.6f;

	private const float _bigHowToSize = 0.72f;

	private const float _smallestHowTo = 0.5f;

	/// <summary>Sizes against the card's text: a run trophy's number, how often one was earned, and the rest of the foot.</summary>
	private const float _valueSize = 1.3f;

	private const float _countSize = 0.85f;

	private const float _footSize = 0.65f;

	/// <summary>How far a run's trophy rises into its place as it comes, against its height.</summary>
	private const float _rise = 0.08f;

	/// <summary>How much of the art box the symbol keeps when the levels' pictures stand beside it.</summary>
	private const float _symbolShare = 0.4f;

	/// <summary>How big the question mark on a card's back is, against its height.</summary>
	private const float _markShare = 0.39f;

	/// <summary>How much bigger a run's trophy under the pointer or the focus stands over the others.</summary>
	private const float _zoom = 1.8f;

	/// <summary>What the back of an earned mythic says while Reveal Mythics is off, and when it can be turned over.</summary>
	private const string _earnedSecret = "Earned - ???";

	private const string _turnNote = "Press to turn it over";

	private static readonly Vector2[] _gem = new Vector2[4];

	/// <summary>
	///     The card in the grid, rising under the pointer or the focus. <paramref name="record" /> is null for a trophy
	///     not earned yet. Says whether the pointer or the focus is on it.
	/// </summary>
	public static bool Draw(ImGui gui, ImRect rect, TrophyKind kind, TrophyRecord record, bool fresh)
	{
		uint id = gui.GetNextControlId();
		bool focused = UiFocus.Register(id, rect);

		gui.InvisibleButton(id, rect);

		bool pointed = focused || (!UiFocus.Active && gui.IsControlHovered(id));
		float hover = UiMotion.Hover(id, pointed);

		Paint(gui, new ImRect(rect.X, rect.Y + rect.H * _lift * hover, rect.W, rect.H), kind, record, fresh, hover);

		return pointed;
	}

	/// <summary>
	///     A trophy the run earned, fading and rising into its place with <paramref name="appear" />, and rising
	///     under the pointer or the focus. Says whether it was pressed or is pointed at.
	/// </summary>
	public static CardState DrawAward(ImGui gui, ImRect rect, RunAward award, float appear)
	{
		uint id = gui.GetNextControlId();
		bool focused = UiFocus.Register(id, rect);
		bool pressed = gui.InvisibleButton(id, rect) || UiFocus.Accepted(id);
		bool pointed = focused || (!UiFocus.Active && gui.IsControlHovered(id));
		float hover = UiMotion.Hover(id, pointed);
		float rise = rect.H * (_lift * hover - _rise * (1f - appear));
		int firstVertex = gui.MeshBuffer.VerticesCount;

		PaintAward(gui, new ImRect(rect.X, rect.Y + rise, rect.W, rect.H), award, hover);
		FadeIn(gui, firstVertex, appear);

		if (pressed)
		{
			return CardState.Pressed;
		}

		return pointed ? CardState.Hovered : CardState.Idle;
	}

	/// <summary>
	///     A run's trophy that only shows, coming in by <paramref name="appear" />: no pointer or focus takes it. This is
	///     the moment it is handed out, so a mythic shows its face too.
	/// </summary>
	public static void DrawStill(ImGui gui, ImRect rect, RunAward award, float appear)
	{
		float rise = -rect.H * _rise * (1f - appear);
		int firstVertex = gui.MeshBuffer.VerticesCount;

		PaintFace(gui, new ImRect(rect.X, rect.Y + rise, rect.W, rect.H), award, 0f);
		FadeIn(gui, firstVertex, appear);
	}

	public static float Height(ImGui gui)
	{
		return Width(gui) * _aspect;
	}

	/// <summary>The card big, as large as fits into <paramref name="area" />, at its top. Nothing to press.</summary>
	public static void Show(ImGui gui, ImRect area, TrophyKind kind, TrophyRecord record, bool fresh)
	{
		float width = Mathf.Min(area.W, area.H / _aspect);
		float height = width * _aspect;

		Paint(gui, new ImRect(area.Center.x - width * 0.5f, area.Top - height, width, height), kind, record, fresh, 0f);
	}

	/// <summary>
	///     A run's trophy under the pointer or the focus, big over <paramref name="anchor" />, its card, and over
	///     everything else on screen, with all of its text: what the run did and how to earn it. A hidden mythic shows its
	///     back until <paramref name="turned" />, from 0 to 1, has turned it over.
	/// </summary>
	public static void ShowAward(ImGui gui, ImRect anchor, RunAward award, float turned)
	{
		float width = anchor.W * _zoom;
		float text = TextSize(gui, width);
		bool back = award.Kind.Hidden && turned < 0.5f;
		ImRect card = Placed(gui, anchor, width, back ? width * _aspect : ZoomedHeight(gui, award, width, text));

		gui.Canvas.PushOrder(gui.Canvas.GetOrder() + 1);
		gui.Canvas.PushNoClipRect();
		gui.Canvas.PushNoRectMask();

		try
		{
			int firstVertex = gui.MeshBuffer.VerticesCount;

			PaintZoomed(gui, card, award, text, back);
			Squeeze(gui, firstVertex, card.Center.x, award.Kind.Hidden ? Mathf.Abs(1f - 2f * turned) : 1f);
		}
		finally
		{
			gui.Canvas.PopRectMask();
			gui.Canvas.PopClipRect();
			gui.Canvas.PopOrder();
		}
	}

	public static float Width(ImGui gui)
	{
		return gui.GetRowHeight() * _widthRows;
	}

	/// <summary>How tall the art is on a card of <paramref name="width" />: it takes the room the finer text leaves.</summary>
	private static float ArtHeight(ImGui gui, float width)
	{
		return width * _aspect * Mathf.Lerp(_artShare, _bigArtShare, Bigness(gui, width));
	}

	/// <summary>0 for a card of the grid, 1 for one <see cref="_bigScale" /> times as wide.</summary>
	private static float Bigness(ImGui gui, float width)
	{
		return Mathf.InverseLerp(1f, _bigScale, width / Width(gui));
	}

	/// <summary>
	///     The art box: the tier's color as a glow behind the trophy's symbol or its sticker, or the trophy's own
	///     picture.
	/// </summary>
	private static void DrawArt(ImGui gui, ImRect rect, TrophyKind kind, Color32 tier, float radius)
	{
		Texture2D picture = kind.Art?.Texture;

		if (picture != null)
		{
			DrawPicture(gui, rect, picture);
			return;
		}

		float size = Mathf.Min(rect.W, rect.H);
		float side = size * _symbolSize;
		ImRect square = new(rect.Center.x - side * 0.5f, rect.Center.y - side * 0.5f, side, side);

		gui.Canvas.Rect(rect, Faded(tier, 0.14f), radius);
		gui.Canvas.Circle(rect.Center, size * 0.48f, Faded(tier, 0.1f));
		gui.Canvas.Circle(rect.Center, size * 0.42f, Faded(tier, 0.1f));

		if (kind.Sticker != null)
		{
			UiWidgets.Medal(gui, square, Plugin.Instance.Services.Medals.Of(kind.Sticker.Value), Color.Style.Surface.White);
			return;
		}

		UiIcons.Draw(gui, square, kind.Icon, tier);
	}

	/// <summary>The art box of a run's trophy: its symbol, and the pictures of the levels it was earned on beside it.</summary>
	private static void DrawAwardArt(ImGui gui, ImRect rect, RunAward award, Color32 tier, float pad)
	{
		if (award.LevelUids.Count == 0)
		{
			DrawArt(gui, rect, award.Kind, tier, pad);
			return;
		}

		ImRect symbol = new(rect.X, rect.Y, rect.W * _symbolShare, rect.H);
		ImRect pictures = new(symbol.Right + pad * 0.5f, rect.Y, rect.W - symbol.W - pad * 0.5f, rect.H);

		DrawArt(gui, symbol, award.Kind, tier, pad);
		AwardsPanel.DrawPictures(gui, pictures, award.LevelUids, pad);
	}

	/// <summary>The back of a mythic card nobody may read: its frame, a question mark and <paramref name="note" />.</summary>
	private static void DrawBack(ImGui gui, ImRect card, float text, float hover, string note)
	{
		Color32 tier = TrophyCatalog.ColorOf(TrophyTier.Mythic);
		ImRect face = DrawFrame(gui, card, Faded(tier, 0.7f), hover);

		gui.Canvas.Rect(face.WithPadding(face.W * 0.08f), Faded(tier, 0.08f), face.W * 0.05f);
		DrawGem(gui, face.Center + Vector2.up * face.H * 0.08f, face.W * 0.32f, Faded(tier, 0.25f));
		UiText.Centre(
			gui,
			"?",
			tier,
			new ImRect(face.X, face.Center.y - face.H * 0.1f, face.W, face.H * 0.36f),
			face.H * _markShare
		);
		UiText.Centre(
			gui,
			note,
			Color.Style.Text.Muted,
			new ImRect(face.X, face.Y + face.H * 0.06f, face.W, face.H * 0.1f),
			text * 0.75f
		);
	}

	private static void DrawFace(
		ImGui gui,
		ImRect card,
		float text,
		TrophyKind kind,
		TrophyRecord record,
		bool fresh,
		float hover
	)
	{
		float opacity = record == null ? _pale : 1f;
		Color32 tier = Faded(TrophyCatalog.ColorOf(kind.Tier), opacity);
		ImRect face = DrawFrame(gui, card, tier, hover);
		float pad = card.W * 0.05f;
		UiColumn column = new(face.WithPadding(pad), text);

		UiText.Draw(gui, kind.Title, Faded(Color.Style.Text.Strong, opacity), column.Row(_titleLines), text * 0.85f, 0.5f);
		DrawArt(gui, column.Row(ArtHeight(gui, card.W) / text), kind, tier, pad);
		DrawType(gui, column.Row(_typeLines), text, kind.Tier, tier);
		DrawTags(gui, column, text, kind, Mathf.Max(opacity, 0.8f));

		ImRect rest = column.Rest();
		ImRect foot = new(rest.X, rest.Y, rest.W, text * _footLines);

		int firstVertex = gui.MeshBuffer.VerticesCount;

		DrawHowTo(gui, new ImRect(rest.X, foot.Top, rest.W, rest.H - foot.H), card.W, kind.CardText);
		FadeIn(gui, firstVertex, Mathf.Max(opacity, 0.8f));
		DrawFoot(gui, foot, text, record, fresh);
	}

	/// <summary>How often it was earned, and NEW or when it was earned last; or that it is still to earn.</summary>
	private static void DrawFoot(ImGui gui, ImRect rect, float text, TrophyRecord record, bool fresh)
	{
		if (record == null)
		{
			UiText.Centre(gui, "Not earned yet", Faded(Color.Style.Text.Muted, 0.8f), rect, text * 0.75f);
			return;
		}

		ImRect count = new(rect.X, rect.Y, rect.W * 0.4f, rect.H);
		ImRect when = new(count.Right, rect.Y, rect.W - count.W, rect.H);

		UiText.Draw(gui, $"{UiNumbers.Text(record.Count)}x", Color.Style.Text.Strong, count, text * _countSize, 0f);

		if (fresh)
		{
			DrawNew(gui, when, text);
			return;
		}

		UiText.Draw(gui, record.LastEarned.ToString("yyyy-MM-dd"), Color.Style.Text.Muted, when, text * _footSize, 1f);
	}

	/// <summary>The frame in the tier's color and the dark face inside it. Returns the face.</summary>
	private static ImRect DrawFrame(ImGui gui, ImRect card, Color32 tier, float hover)
	{
		float radius = card.W * 0.06f;
		float border = Mathf.Max(3f, card.W * 0.025f);
		ImRect face = card.WithPadding(border);
		Color32 back = Color.Style.Surface.Panel;

		back.a = 255;
		gui.Canvas.Rect(card, tier, radius);
		gui.Canvas.Rect(face, back, radius * 0.7f);
		gui.Canvas.Rect(face, Faded(tier, 0.06f), radius * 0.7f);

		if (hover <= 0f)
		{
			return face;
		}

		gui.Canvas.RectOutline(card.WithPadding(-border * hover), Faded(tier, 0.6f * hover), border, radius + border);

		return face;
	}

	/// <summary>A diamond standing on its point, <paramref name="size" /> from its middle to each corner.</summary>
	private static void DrawGem(ImGui gui, Vector2 center, float size, Color32 colour)
	{
		_gem[0] = center + Vector2.up * size;
		_gem[1] = center + Vector2.right * size * 0.75f;
		_gem[2] = center + Vector2.down * size;
		_gem[3] = center + Vector2.left * size * 0.75f;
		gui.Canvas.ConvexFill(_gem, colour);
	}

	/// <summary>The slowest target it can be earned with, the medal behind the words.</summary>
	private static void DrawGoalTag(ImGui gui, UiColumn column, float size, TrophyKind kind, float opacity)
	{
		if (kind.MinimumTarget == null)
		{
			return;
		}

		ImRect row = column.Row(_tagLines);
		float height = row.H * _goalTagScale;
		float medal = height * 0.85f;
		float text = size * _goalTagScale;
		float words = TagWidth(gui, TrophyKind.MinimumTargetTag, text);
		float shrink = Mathf.Min(1f, (row.W - medal) / words);
		float width = words * shrink + medal;
		ImRect tag = new(row.Center.x - width * 0.5f, row.Center.y - height * 0.5f, width, height);

		DrawTag(gui, tag, "", Faded(MedalColours.Of(kind.MinimumTarget.Value), opacity), text);
		UiText.Centre(
			gui,
			TrophyKind.MinimumTargetTag,
			Faded(MedalColours.Of(kind.MinimumTarget.Value), opacity),
			new ImRect(tag.X, tag.Y, width - medal, height),
			text * shrink
		);
		UiWidgets.Medal(
			gui,
			new ImRect(tag.Right - medal - text * 0.3f, row.Center.y - medal * 0.5f, medal, medal),
			Plugin.Instance.Services.Medals.Of(kind.MinimumTarget.Value),
			Faded(Color.Style.Surface.White, opacity)
		);
	}

	/// <summary>How to earn it, broken into lines and made smaller until all of it fits.</summary>
	private static void DrawHowTo(ImGui gui, ImRect rect, float width, string howTo)
	{
		if (string.IsNullOrEmpty(howTo) || gui.Canvas.Cull(rect))
		{
			return;
		}

		float size = HowToSize(gui, width);
		float smallest = TextSize(gui, width) * _smallestHowTo;

		while (size > smallest && UiCardText.Height(gui, howTo, rect.W, size) > rect.H)
		{
			size *= 0.92f;
		}

		UiCardText.Draw(gui, howTo, rect, size, UiAlign.Justified);
	}

	/// <summary>NEW in a red pill at the right of the foot.</summary>
	private static void DrawNew(ImGui gui, ImRect rect, float text)
	{
		float size = text * 0.7f;
		float width = UiText.Width(gui, "NEW", size) + size;
		ImRect pill = new(rect.Right - width, rect.Center.y - size * 0.7f, width, size * 1.4f);

		gui.Canvas.Rect(pill, Color.Style.Status.Alert, pill.H * 0.5f);
		UiText.Centre(gui, "NEW", Color.Style.Surface.White, pill, size);
	}

	/// <summary>The picture as large as fits in the art box, in the middle of it, its shape kept.</summary>
	private static void DrawPicture(ImGui gui, ImRect rect, Texture2D picture)
	{
		float scale = Mathf.Min(rect.W / picture.width, rect.H / picture.height);
		float width = picture.width * scale;
		float height = picture.height * scale;

		gui.Image(picture, new ImRect(rect.Center.x - width * 0.5f, rect.Center.y - height * 0.5f, width, height));
	}

	private static void DrawTag(ImGui gui, ImRect rect, string tag, Color32 colour, float size)
	{
		float height = rect.H * 0.92f;
		ImRect back = new(rect.X, rect.Center.y - height * 0.5f, rect.W, height);

		gui.Canvas.Rect(back, Faded(colour, 0.18f), height * 0.3f);
		UiText.Centre(gui, tag, colour, rect, size);
	}

	/// <summary>
	///     The tags with where it can be earned, side by side in the middle of a row, and the target it needs in a row
	///     under them. A stat is no trophy and has none.
	/// </summary>
	private static void DrawTags(ImGui gui, UiColumn column, float text, TrophyKind kind, float opacity)
	{
		column.Space(_gapLines);

		if (kind.Tier == TrophyTier.Stats)
		{
			return;
		}

		ImRect row = column.Row(_tagLines);
		float size = text * _tagSize;
		float gap = size * 0.4f;
		float whole = kind.Tags.Sum(tag => TagWidth(gui, tag, size)) + gap * (kind.Tags.Count - 1);
		float shrink = Mathf.Min(1f, row.W / whole);
		float x = row.Center.x - whole * shrink * 0.5f;

		foreach (string tag in kind.Tags)
		{
			float width = TagWidth(gui, tag, size) * shrink;

			DrawTag(gui, new ImRect(x, row.Y, width, row.H), tag, Faded(Color.Style.Text.Tag, opacity), size * shrink);
			x += width + gap * shrink;
		}

		DrawGoalTag(gui, column, size, kind, opacity);
		column.Space(_gapLines);
	}

	/// <summary>The tier on the left and its gem on the right, the way a card shows how rare it is.</summary>
	private static void DrawType(ImGui gui, ImRect rect, float text, TrophyTier tier, Color32 colour)
	{
		float gem = rect.H * 0.28f;

		gui.Canvas.Rect(new ImRect(rect.X, rect.Y, rect.W, 1f), Faded(colour, 0.5f));
		UiText.Draw(
			gui,
			tier.ToString().ToUpperInvariant(),
			colour,
			new ImRect(rect.X, rect.Y, rect.W - gem * 3f, rect.H),
			text * 0.7f,
			0f
		);
		DrawGem(gui, new Vector2(rect.Right - gem, rect.Center.y), gem, colour);
	}

	/// <summary>Text broken into lines, centered, in a row exactly as tall as it comes out.</summary>
	private static void DrawWords(ImGui gui, UiColumn column, float line, string words, float size, Color32 colour)
	{
		float height = UiText.WrappedHeight(gui, words, size, column.Width);

		if (height <= 0f)
		{
			return;
		}

		ImTextSettings settings = new(size, 0.5f, 0f, true);

		gui.Text(words.AsSpan(), in settings, colour, column.Row(height / line));
	}

	/// <summary>
	///     Imui can only darken what it draws, so a card coming in has the alpha of every vertex it drew scaled
	///     down, the way <see cref="UiFadeIn" /> does it for a window.
	/// </summary>
	private static void FadeIn(ImGui gui, int firstVertex, float appear)
	{
		if (appear >= 1f)
		{
			return;
		}

		ImMeshBuffer buffer = gui.MeshBuffer;

		for (int i = firstVertex; i < buffer.VerticesCount; i++)
		{
			buffer.Vertices[i].Color.a = (byte)(buffer.Vertices[i].Color.a * appear);
		}
	}

	private static Color32 Faded(Color32 colour, float opacity)
	{
		colour.a = (byte)(colour.a * opacity);

		return colour;
	}

	private static string HowTo(RunAward award)
	{
		return $"-# How to earn\n{award.Kind.CardText}";
	}

	/// <summary>The size of the text of how to earn it on a card of <paramref name="width" />.</summary>
	private static float HowToSize(ImGui gui, float width)
	{
		return TextSize(gui, width) * Mathf.Lerp(_howToSize, _bigHowToSize, Bigness(gui, width));
	}

	private static void Paint(ImGui gui, ImRect card, TrophyKind kind, TrophyRecord record, bool fresh, float hover)
	{
		float text = TextSize(gui, card.W);

		if (record == null && kind.Tier == TrophyTier.Mythic)
		{
			DrawBack(gui, card, text, hover, "Hidden until earned");
			return;
		}

		if (kind.Hidden)
		{
			DrawBack(gui, card, text, hover, _earnedSecret);
			return;
		}

		DrawFace(gui, card, text, kind, record, fresh, hover);
	}

	/// <summary>A run's trophy, a hidden mythic by its back.</summary>
	private static void PaintAward(ImGui gui, ImRect card, RunAward award, float hover)
	{
		if (award.Kind.Hidden)
		{
			DrawBack(gui, card, TextSize(gui, card.W), hover, _earnedSecret);
			return;
		}

		PaintFace(gui, card, award, hover);
	}

	/// <summary>
	///     The face of a run's trophy: its number big where the collection says how to earn it, what the number means
	///     under it, and where it was earned in the foot.
	/// </summary>
	private static void PaintFace(ImGui gui, ImRect card, RunAward award, float hover)
	{
		float text = TextSize(gui, card.W);
		Color32 tier = TrophyCatalog.ColorOf(award.Kind.Tier);
		ImRect face = DrawFrame(gui, card, tier, hover);
		float pad = card.W * 0.05f;
		UiColumn column = new(face.WithPadding(pad), text);

		UiText.Draw(gui, award.Title, Color.Style.Text.Strong, column.Row(_titleLines), text * 0.85f, 0.5f);
		DrawAwardArt(gui, column.Row(ArtHeight(gui, card.W) / text), award, tier, pad);
		DrawType(gui, column.Row(_typeLines), text, award.Kind.Tier, tier);
		DrawTags(gui, column, text, award.Kind, 1f);

		ImRect rest = column.Rest();
		ImRect foot = new(rest.X, rest.Y, rest.W, text * _footLines);
		ImRect value = new(rest.X, rest.Top - text * _valueLines, rest.W, text * _valueLines);

		UiText.Draw(gui, award.Value, Color.Style.Text.Strong, value, text * _valueSize, 0.5f);
		DrawHowTo(gui, new ImRect(rest.X, foot.Top, rest.W, value.Y - foot.Top), card.W, award.Caption);
		UiText.Draw(gui, award.Detail, Color.Style.Text.LevelName, foot, text * _footSize, 0.5f);
	}

	/// <summary>The face of a run's trophy as <see cref="PaintFace" /> has it, with how to earn it under what the run did.</summary>
	private static void PaintZoomed(ImGui gui, ImRect card, RunAward award, float text, bool back)
	{
		if (back)
		{
			DrawBack(gui, card, text, 1f, _turnNote);
			return;
		}

		Color32 tier = TrophyCatalog.ColorOf(award.Kind.Tier);
		ImRect face = DrawFrame(gui, card, tier, 1f);
		float pad = card.W * 0.05f;
		float body = HowToSize(gui, card.W);
		UiColumn column = new(face.WithPadding(pad), text);

		UiText.Draw(gui, award.Title, Color.Style.Text.Strong, column.Row(_titleLines), text * 0.85f, 0.5f);
		DrawAwardArt(gui, column.Row(ArtHeight(gui, card.W) / text), award, tier, pad);
		DrawType(gui, column.Row(_typeLines), text, award.Kind.Tier, tier);
		DrawTags(gui, column, text, award.Kind, 1f);
		UiText.Draw(gui, award.Value, Color.Style.Text.Strong, column.Row(_valueLines), text * _valueSize, 0.5f);
		DrawWords(gui, column, text, award.Caption, body, Color.Style.Text.Strong);
		column.Space(body * 0.5f / text);

		ImRect rest = column.Rest();

		UiCardText.Draw(gui, HowTo(award), rest, body, UiAlign.Justified);
		UiText.Draw(
			gui,
			award.Detail,
			Color.Style.Text.LevelName,
			new ImRect(rest.X, rest.Y, rest.W, text * _footLines),
			text * _footSize,
			0.5f
		);
	}

	/// <summary>The big card in the middle of its small one, kept on screen.</summary>
	private static ImRect Placed(ImGui gui, ImRect anchor, float width, float height)
	{
		ImRect screen = UiScreen.Full(gui);
		float x = Mathf.Clamp(anchor.Center.x - width * 0.5f, screen.X, screen.Right - width);
		float y = Mathf.Clamp(anchor.Center.y - height * 0.5f, screen.Y, screen.Top - height);

		return new ImRect(x, y, width, height);
	}

	/// <summary>Everything drawn since <paramref name="firstVertex" /> made narrower around its middle, the way a card turns over.</summary>
	private static void Squeeze(ImGui gui, int firstVertex, float middle, float width)
	{
		if (width >= 1f)
		{
			return;
		}

		ImMeshBuffer buffer = gui.MeshBuffer;

		for (int i = firstVertex; i < buffer.VerticesCount; i++)
		{
			buffer.Vertices[i].Position.x = middle + (buffer.Vertices[i].Position.x - middle) * width;
		}
	}

	private static float TagWidth(ImGui gui, string tag, float size)
	{
		return UiText.Width(gui, tag, size) + size * _tagPadding;
	}

	/// <summary>
	///     The text on a card of <paramref name="width" />. A bigger card gets bigger text, but not as much bigger as the
	///     card itself, so it reads as a card and not as a poster.
	/// </summary>
	private static float TextSize(ImGui gui, float width)
	{
		float scale = width / Width(gui);

		return gui.Style.Layout.TextSize * (scale > 1f ? Mathf.Pow(scale, _textGrowth) : scale);
	}

	/// <summary>A card's own height, or taller when its text needs it: the text is never made smaller or cut.</summary>
	private static float ZoomedHeight(ImGui gui, RunAward award, float width, float text)
	{
		float normal = width * _aspect;
		float inset = Mathf.Max(3f, width * 0.025f) + width * 0.05f;
		float inner = width - inset * 2f;
		float body = HowToSize(gui, width);
		float tags = award.Kind.MinimumTarget != null ? _tagLines * 2f : _tagLines;
		float lines = _titleLines + _typeLines + tags + _gapLines * 2f + _valueLines + _footLines;
		float parts = ArtHeight(gui, width) + text * lines;
		float words = UiText.WrappedHeight(gui, award.Caption, body, inner) + UiCardText.Height(gui, HowTo(award), inner, body);

		return Mathf.Max(normal, parts + words + body + inset * 2f);
	}
}
