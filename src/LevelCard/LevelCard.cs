using System;
using AuthorTimeHunting.Entities;
using AuthorTimeHunting.Hud;
using AuthorTimeHunting.QuickEdit;
using AuthorTimeHunting.RunBar;
using AuthorTimeHunting.States.Ath;
using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.Util;
using Imui.Controls;
using Imui.Core;
using Imui.Rendering;
using UnityEngine;

namespace AuthorTimeHunting.LevelCard;

/// <summary>
///     The level being hunted: a bar of its attempts, its name, who made it and when, the attempts and the time spent, its
///     picture beside or above them, and the last attempts as a list. Compact tucks the picture and the list away. Docked to
///     the Hunt Bar it is one line (<see cref="LevelStrip" />).
/// </summary>
public class LevelCard : HudElement
{
	/// <summary>How wide the name and the author may be, as a share of the screen and in pixels.</summary>
	private const float _widthFraction = 0.2f;

	private const float _minWidth = 300f;
	private const float _maxWidth = 460f;

	private const float _thumbnailAspect = 16f / 9f;

	/// <summary>How big the level's name is, and the day it went up, as a multiple of the theme's text.</summary>
	private const float _nameSize = 1.15f;

	private const float _dateSize = 0.75f;

	private const string _by = "by ";

	public LevelCard() : base("ATH Level Card", HudTarget.LevelCard)
	{
	}

	public override bool Enabled => Plugin.Instance.MyConfig.ShowLevelCard.Value;

	public override HudWindow Window => Plugin.Instance.MyConfig.LevelCardWindow;

	protected override LevelCardLayout Layout => Plugin.Instance.MyConfig.LevelCardLayout.Value;

	/// <summary>Between the Hunt Bar and the race, moving along with what slides out of that bar.</summary>
	public override ImRect? Dock(ImGui gui, Vector2 size)
	{
		ImRect? bar = BarAbove();

		if (bar == null)
		{
			return null;
		}

		float gap = Spacing(gui);
		float y = BarAtBottom() ? bar.Value.Top + gap : bar.Value.Y - gap - size.y;

		return new ImRect(bar.Value.Center.x - size.x * 0.5f + Window.OffsetX.Value, y - Window.OffsetY.Value, size.x, size.y);
	}

	protected override Vector2 Size(ImGui gui, AthCtx ctx)
	{
		if (BarAbove() == null)
		{
			return CardSize(gui, ctx, Compact);
		}

		float shown = Plugin.Instance.MyConfig.ShowLevelCardAttempts.Value ? 1f - Compact : 0f;
		float width = Plugin.Instance.Services.RunOverlay.Footprint.x * UiScale.Factor(Window.Width.Value);

		return new Vector2(width, LevelStrip.Height(gui, ctx, shown));
	}

	protected override void DrawContent(ImGui gui, ImRect rect, RunHudView view, AthCtx ctx)
	{
		if (BarAbove() == null)
		{
			DrawCard(gui, rect, view, ctx);
			return;
		}

		LevelStrip.Draw(gui, view, ctx, rect, BarAtBottom());
		UiSpotlight.Draw(gui, rect, HudSpot.LevelCard);
	}

	/// <summary>Where the Hunt Bar stands that the card hangs under, or null while it has a place of its own.</summary>
	private static ImRect? BarAbove()
	{
		if (Plugin.Instance.MyConfig.LevelCardOrientation.Value != CardOrientation.UnderHuntBar)
		{
			return null;
		}

		return Plugin.Instance.Services.RunOverlay.Row;
	}

	private static bool BarAtBottom()
	{
		return Plugin.Instance.MyConfig.RunBarVertical.Value == HudVertical.Bottom;
	}

	/// <summary>The bar of attempts along the top like the Hunt Bar's, the card's words and picture, and the list of attempts.</summary>
	private void DrawCard(ImGui gui, ImRect rect, RunHudView view, AthCtx ctx)
	{
		float pad = Pad(gui);
		float bar = gui.GetRowHeight() * RunBarBand.StripRows;
		float list = ListHeight(gui, ctx, Compact);
		ImRect header = new(rect.X, rect.Y + list, rect.W, rect.H - list - pad - bar);

		AttemptList.DrawBar(gui, new ImRect(rect.X + pad, rect.Top - pad - bar, rect.W - pad * 2f, bar), ctx);
		DrawHeader(gui, view, ctx, header);
		AttemptList.Draw(gui, new ImRect(rect.X + pad, rect.Y + pad, rect.W - pad * 2f, list), ctx);
		UiSpotlight.Draw(gui, rect, HudSpot.LevelCard);
	}

	/// <summary>How tall the list of attempts is, as far as it is out.</summary>
	private static float ListHeight(ImGui gui, AthCtx ctx, float compact)
	{
		return Plugin.Instance.MyConfig.ShowLevelCardAttempts.Value ? AttemptList.Height(gui, ctx) * (1f - compact) : 0f;
	}

	/// <summary>The card as its orientation says: the picture beside the words, or above them.</summary>
	private void DrawHeader(ImGui gui, RunHudView view, AthCtx ctx, ImRect header)
	{
		if (Vertical())
		{
			DrawTallHeader(gui, view, ctx, header);
			return;
		}

		DrawWideHeader(gui, view, ctx, header);
	}

	/// <summary>
	///     The words, and the level's picture at the right - the left when mirrored - sliding out past the edge as the
	///     card turns Compact.
	/// </summary>
	private void DrawWideHeader(ImGui gui, RunHudView view, AthCtx ctx, ImRect header)
	{
		ImRect inner = header.WithPadding(Pad(gui));
		float picture = PictureSize(gui, ctx).x;
		float shown = Mathf.Max(0f, header.W - TextWidth(gui) - Pad(gui) * 3f);
		PluginConfig config = Plugin.Instance.MyConfig;
		bool mirrored = config.LevelCardWindow.Mirrored(config.LevelCardMirrorHorizontal);
		float textLeft = mirrored ? inner.Right - TextWidth(gui) : inner.X;
		ImRect visible = new(mirrored ? inner.X : inner.Right - shown, inner.Y, shown, inner.H);
		float left = mirrored ? visible.Right - picture : visible.X;

		DrawPicture(gui, visible, Covering(new ImRect(left, visible.Y, picture, visible.H)), ctx.CurrentLevel);
		DrawWords(gui, view, ctx, new ImRect(textLeft, inner.Y, TextWidth(gui), inner.H));
	}

	/// <summary>
	///     The level's picture over the words - under them when flipped - as wide as they are, sliding out past the
	///     edge as the card turns Compact.
	/// </summary>
	private void DrawTallHeader(ImGui gui, RunHudView view, AthCtx ctx, ImRect header)
	{
		PluginConfig config = Plugin.Instance.MyConfig;
		bool flipped = config.LevelCardWindow.Flipped(config.LevelCardMirrorVertical);
		ImRect inner = header.WithPadding(Pad(gui));
		float picture = PictureSize(gui, ctx).y;
		float shown = Mathf.Max(0f, header.H - WordsHeight(gui, ctx) - Pad(gui) * 3f);
		ImRect visible = new(inner.X, flipped ? inner.Y : inner.Top - shown, inner.W, shown);
		float pictureY = flipped ? visible.Top - picture : inner.Top - picture;
		float wordsY = flipped ? inner.Top - WordsHeight(gui, ctx) : inner.Y;

		DrawPicture(gui, visible, Covering(new ImRect(inner.X, pictureY, inner.W, picture)), ctx.CurrentLevel);
		DrawWords(gui, view, ctx, new ImRect(inner.X, wordsY, inner.W, WordsHeight(gui, ctx)));
	}

	/// <summary>
	///     The name, the author and the day the level went up as far as their settings show them, the attempts and the time
	///     under them, and the cards of a hunt that deals them.
	/// </summary>
	private void DrawWords(ImGui gui, RunHudView view, AthCtx ctx, ImRect words)
	{
		PluginConfig config = Plugin.Instance.MyConfig;
		float size = gui.Style.Layout.TextSize;
		UiColumn rows = new(words, gui.GetRowHeight());

		if (config.ShowLevelCardName.Value)
		{
			Line(gui, view.LevelName, Color.Style.Text.LevelName, rows.Row(_nameSize), size * _nameSize);
		}

		if (config.ShowLevelCardAuthor.Value)
		{
			DrawAuthor(gui, view, rows.Row(1f));
		}

		if (config.ShowLevelCardAge.Value)
		{
			DrawReleased(gui, view, rows.Row(_dateSize), size * _dateSize);
		}

		EffortRow.Draw(gui, view, rows.Row(EffortRow.Rows));
		CardRows.Draw(gui, rows, ctx);
	}

	/// <summary>
	///     As much of the level's <paramref name="picture" /> as <paramref name="visible" /> has room for, the rest past
	///     the edge. Nothing until the game has it.
	/// </summary>
	private static void DrawPicture(ImGui gui, ImRect visible, ImRect picture, Level level)
	{
		Texture2D texture = level == null ? null : LevelThumbnails.Get(level.LevelUid);

		if (texture == null || visible.W <= 0f || visible.H <= 0f)
		{
			return;
		}

		gui.Canvas.PushRectMask(visible, Mathf.Min(visible.W, visible.H) * 0.08f);

		try
		{
			gui.Image(texture, picture);
		}
		finally
		{
			gui.Canvas.PopRectMask();
		}
	}

	/// <summary>How big the whole card is: the bar of attempts, the words with the picture, and the list as far as it is out.</summary>
	private static Vector2 CardSize(ImGui gui, AthCtx ctx, float compact)
	{
		Vector2 header = HeaderSize(gui, ctx, compact);
		float bar = Pad(gui) + gui.GetRowHeight() * RunBarBand.StripRows;

		return new Vector2(header.x, header.y + bar + ListHeight(gui, ctx, compact));
	}

	/// <summary>
	///     How big the words are, and the picture beside them or above them as far as it is out.
	/// </summary>
	private static Vector2 HeaderSize(ImGui gui, AthCtx ctx, float compact)
	{
		float pad = Pad(gui);
		float words = WordsHeight(gui, ctx);
		float showing = Plugin.Instance.MyConfig.ShowLevelCardThumbnail.Value ? 1f - compact : 0f;

		if (Vertical())
		{
			float tall = (PictureSize(gui, ctx).y + pad) * showing;

			return new Vector2(TextWidth(gui) + pad * 2f, words + tall + pad * 2f);
		}

		float wide = (PictureSize(gui, ctx).x + pad) * showing;

		return new Vector2(TextWidth(gui) + wide + pad * 2f, words + pad * 2f);
	}

	/// <summary>
	///     The place of the picture beside or above the words. Its Width and Height only stretch the place along their
	///     own axis; the picture itself is never distorted.
	/// </summary>
	private static Vector2 PictureSize(ImGui gui, AthCtx ctx)
	{
		HudWindow window = Plugin.Instance.MyConfig.LevelCardWindow;
		float width = UiScale.Factor(window.Width.Value);
		float height = UiScale.Factor(window.Height.Value);

		if (Vertical())
		{
			return new Vector2(TextWidth(gui), TextWidth(gui) / width / _thumbnailAspect * height);
		}

		return new Vector2(WordsHeight(gui, ctx) / height * _thumbnailAspect * width, WordsHeight(gui, ctx));
	}

	/// <summary>The level's picture as big as it has to be to fill <paramref name="place" />, in its own shape.</summary>
	private static ImRect Covering(ImRect place)
	{
		float width = Mathf.Max(place.W, place.H * _thumbnailAspect);

		return RunBarBand.Centered(place, width, width / _thumbnailAspect);
	}

	/// <summary>Whether the picture goes above the words: as the setting says, or on Auto while the card stands in a column.</summary>
	private static bool Vertical()
	{
		PluginConfig config = Plugin.Instance.MyConfig;

		return config.LevelCardOrientation.Value switch
		{
			CardOrientation.Vertical => true,
			CardOrientation.Horizontal or CardOrientation.UnderHuntBar => false,
			_ => config.LevelCardWindow.Layout.Value == HudLayout.Vertical
		};
	}

	/// <summary>How tall the words are: the rows their settings show, the attempts always, and a row for every card in play.</summary>
	private static float WordsHeight(ImGui gui, AthCtx ctx)
	{
		PluginConfig config = Plugin.Instance.MyConfig;
		float name = config.ShowLevelCardName.Value ? _nameSize : 0f;
		float author = config.ShowLevelCardAuthor.Value ? 1f : 0f;
		float age = config.ShowLevelCardAge.Value ? _dateSize : 0f;

		return gui.GetRowHeight() * (name + author + age + EffortRow.Rows + CardRows.Count(ctx));
	}

	/// <summary>How wide the name, the author and the attempts may be, grown and shrunk with the card's Scale and Width.</summary>
	private static float TextWidth(ImGui gui)
	{
		HudWindow window = Plugin.Instance.MyConfig.LevelCardWindow;
		float scale = BaseScale * UiScale.Factor(window.Scale.Value) * UiScale.Factor(window.Width.Value);

		return UiMetrics.Width(gui, _widthFraction * scale, _minWidth * scale, _maxWidth * scale);
	}

	/// <summary>"by" and the author, each in the color every other ATH screen gives them.</summary>
	private static void DrawAuthor(ImGui gui, RunHudView view, ImRect row)
	{
		float size = gui.Style.Layout.TextSize;
		float by = UiText.Width(gui, _by, size);

		Line(gui, _by, Color.Style.Text.Default, new ImRect(row.X, row.Y, by, row.H), size);
		Line(gui, view.Author, Color.Style.Text.AuthorName, new ImRect(row.X + by, row.Y, row.W - by, row.H), size);
	}

	/// <summary>The day the level went up and how long ago that is: "2024-03-12 (2 years ago)".</summary>
	private static void DrawReleased(ImGui gui, RunHudView view, ImRect row, float size)
	{
		if (string.IsNullOrEmpty(view.Released))
		{
			return;
		}

		Line(gui, $"{view.Released} ({view.ReleasedAgo})", UiText.Muted(gui), row, size);
	}

	/// <summary>One line of text that gives way with an ellipsis rather than running out of the card.</summary>
	private static void Line(ImGui gui, string text, Color32 colour, ImRect rect, float size)
	{
		ImTextSettings settings = new(size, 0f, 0.5f, false, ImTextOverflow.Ellipsis);

		gui.Text(text.AsSpan(), in settings, colour, rect);
	}
}
