using System;
using System.Collections.Generic;
using AuthorTimeHunting.Entities;
using AuthorTimeHunting.QuickEdit;
using AuthorTimeHunting.RunBar;
using AuthorTimeHunting.Service;
using AuthorTimeHunting.States;
using AuthorTimeHunting.States.Ath;
using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.Util;
using Imui.Controls;
using Imui.Core;
using Imui.Rendering;
using Imui.Style;
using UnityEngine;
using ZeepSDK.UI;
using Logger = AuthorTimeHunting.Util.Logger;

namespace AuthorTimeHunting.LevelCard;

/// <summary>
///     The level being hunted, in three windows of their own: the Level Card with a bar of its attempts, the level's name, who
///     made it and when, the attempts and the time spent, its picture beside or above them, and the last attempts as a list; the <see cref="MedalsCard" />; and
///     the <see cref="SplitsPanel" />. Each sits where its settings put it, after the Hunt Bar and the others in the
///     same place (<see cref="HudStack" />). Each Layout is its own: Compact tucks the card's picture away and the
///     and the list, and the medals' differences; Auto is Compact while an attempt is being driven.
/// </summary>
public class LevelCard : IZeepGUIDrawer
{
	private const string _cardTitle = "ATH Level Card";

	private const string _medalsTitle = "ATH Medals";

	private const string _splitsTitle = "ATH Splits";

	private const ImWindowFlag _windowFlags =
		ImWindowFlag.NoTitleBar | ImWindowFlag.NoCloseButton | ImWindowFlag.NoMovingAndResizing;

	/// <summary>How wide the name and the author may be, as a share of the screen and in pixels.</summary>
	private const float _widthFraction = 0.2f;

	private const float _minWidth = 300f;
	private const float _maxWidth = 460f;

	private const float _thumbnailAspect = 16f / 9f;

	/// <summary>How long the picture takes to tuck away or come out, in seconds.</summary>
	private const float _compactSeconds = 0.25f;

	/// <summary>The room between two windows in the same place, in rows.</summary>
	private const float _gapRows = 0.3f;

	/// <summary>How long an attempt has to have been driven before Auto turns the card Compact, in seconds.</summary>
	private const float _autoDelaySeconds = 1.5f;

	/// <summary>How big the windows are, as a share of the theme: a little smaller than the menus.</summary>
	private const float _scale = 0.92f;

	/// <summary>How big the level's name is, and the day it went up, as a multiple of the theme's text.</summary>
	private const float _nameSize = 1.15f;

	private const float _dateSize = 0.75f;

	/// <summary>The room inside a window around what it holds, as a multiple of the room between things in a row.</summary>
	private const float _padShare = 2.5f;

	private const string _medalsLabel = "Medals";

	private const string _splitsLabel = "Splits";

	private const string _by = "by ";

	/// <summary>What a block is taken to need, in rows, before it has been drawn once.</summary>
	private const float _fallbackRows = 3f;

	/// <summary>Comes in after the Hunt Bar.</summary>
	private readonly UiFadeIn _fade = new(1.5f);

	private readonly MedalsCard _medalsCard;

	/// <summary>Whether the mouse is over each window, by <see cref="HudTarget" />.</summary>
	private readonly bool[] _mouseOver = new bool[4];

	/// <summary>How far the card is toward Compact: 0 all out, 1 tucked away.</summary>
	private float _compact;

	/// <summary>How far the medals are toward Compact, on their own layout.</summary>
	private float _medalsCompact;

	/// <summary>How tall the medals came out last frame; they are placed before they are drawn.</summary>
	private float _medalsHeight;

	/// <summary>How tall the splits came out last frame.</summary>
	private float _splitsHeight;

	public LevelCard(MedalArt medals)
	{
		_medalsCard = new MedalsCard(medals);
	}

	public IHuntRun ActiveRun { get; set; }

	public bool Visible { get; set; } = true;

	public void OnZeepGUI(ImGui gui)
	{
		UiTheme.Read(gui);

		if (!Visible)
		{
			return;
		}

		try
		{
			Draw(gui);
		}
		catch (Exception e)
		{
			Logger.LogError($"LevelCard: Draw failed, hiding it: {e.Message}\n{e.StackTrace}");
			Visible = false;
		}
	}

	/// <summary>A hunt starts, so the windows fade in once. After that they come and go at once.</summary>
	public void FadeIn()
	{
		_fade.Restart();
	}

	private void Draw(ImGui gui)
	{
		RunHudView view = RunHudView.ForFrame(ActiveRun);

		if (view == null)
		{
			return;
		}

		_fade.Begin(gui);

		try
		{
			DrawWindows(gui, view, ActiveRun.Ctx);
		}
		finally
		{
			_fade.End(gui);
		}
	}

	/// <summary>
	///     Each window measured in its own Scale and Font, then placed - after the Hunt Bar and the ones before it in
	///     the same place - and drawn. A hidden window takes no room.
	/// </summary>
	private void DrawWindows(ImGui gui, RunHudView view, AthCtx ctx)
	{
		PluginConfig config = Plugin.Instance.MyConfig;
		bool driving = ctx.CurrentLevel?.IsTiming == true && GameStateObserver.RunTime >= _autoDelaySeconds;

		_compact = Toward(_compact, config.LevelCardLayout.Value, driving);
		_medalsCompact = Toward(_medalsCompact, config.MedalsLayout.Value, driving);

		float compact = UiMotion.Ease(_compact);
		float medalsCompact = UiMotion.Ease(_medalsCompact);
		float gap = gui.GetRowHeight() * _gapRows;


		ImRect? bar = BarAbove();
		Vector2 card = Measure(gui, config.LevelCardWindow, config.ShowLevelCard.Value && bar == null,
			() => CardSize(gui, ctx, compact));
		Vector2 medals = Measure(gui, config.MedalsWindow, config.ShowLevelCardMedals.Value,
			() => new Vector2(MedalsWidth(gui, medalsCompact), Measured(gui, _medalsHeight)));
		Vector2 splits = Measure(gui, config.SplitsWindow, config.Splits.Value,
			() => new Vector2(SplitsWidth(gui), Measured(gui, _splitsHeight)));
		List<(HudWindow Window, Vector2 Size)> stack =
		[
			(config.RunBarWindow, Plugin.Instance.Services.RunOverlay.Footprint), (config.LevelCardWindow, card),
			(config.MedalsWindow, medals), (config.SplitsWindow, splits)
		];

		if (bar == null)
		{
			DrawCard(gui, view, ctx, compact, HudStack.Place(gui, stack, 1, gap));
		}

		if (bar != null)
		{
			DrawStrip(gui, view, ctx, compact, bar.Value);
		}

		DrawMedals(gui, view, ctx.CurrentLevel, medalsCompact, HudStack.Place(gui, stack, 2, gap));
		DrawSplits(gui, view, ctx, HudStack.Place(gui, stack, 3, gap));
	}

	/// <summary>
	///     How far toward Compact a window is this frame, moved on from <paramref name="current" /> toward what its
	///     layout asks for. Auto asks for it once an attempt has been driven for a moment; a respawn starts a new one
	///     and opens the window again.
	/// </summary>
	private static float Toward(float current, LevelCardLayout layout, bool driving)
	{
		bool wanted = layout == LevelCardLayout.Compact || (layout == LevelCardLayout.Auto && driving);

		return Mathf.MoveTowards(current, wanted ? 1f : 0f, Time.unscaledDeltaTime / _compactSeconds);
	}

	/// <summary>How big a window is in its own Scale and Font, or nothing while it is hidden.</summary>
	private static Vector2 Measure(ImGui gui, HudWindow window, bool shown, Func<Vector2> size)
	{
		if (!shown)
		{
			return Vector2.zero;
		}

		ImStyleSheet previous = Enter(gui, window);

		try
		{
			return size();
		}
		finally
		{
			gui.Style = previous;
		}
	}

	/// <summary>
	///     ATH's theme a little smaller, then as big as the window's Scale and Font say, its rows as tall as its Height
	///     does. Hands back the style it replaced.
	/// </summary>
	private static ImStyleSheet Enter(ImGui gui, HudWindow window)
	{
		ImStyleSheet previous = gui.Style;

		UiScale.Push(gui, _scale * UiScale.Factor(window.Scale.Value), UiScale.Factor(window.Font.Value));
		UiScale.Stretch(gui, UiScale.Factor(window.Height.Value));

		return previous;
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

	private void DrawCard(ImGui gui, RunHudView view, AthCtx ctx, float compact, ImRect rect)
	{
		if (!Plugin.Instance.MyConfig.ShowLevelCard.Value)
		{
			return;
		}

		DrawWindow(gui, HudTarget.LevelCard, rect, view, () => DrawCardContent(gui, view, ctx, compact, rect));
	}

	/// <summary>The bar of attempts along the top like the Hunt Bar's, the card's words and picture, and the list of attempts.</summary>
	private void DrawCardContent(ImGui gui, RunHudView view, AthCtx ctx, float compact, ImRect rect)
	{
		float pad = BlockPad(gui);
		float bar = gui.GetRowHeight() * RunBarBand.StripRows;
		float list = ListHeight(gui, ctx, compact);
		ImRect header = new(rect.X, rect.Y + list, rect.W, rect.H - list - pad - bar);

		AttemptList.DrawBar(gui, new ImRect(rect.X + pad, rect.Top - pad - bar, rect.W - pad * 2f, bar), ctx);
		DrawHeader(gui, view, ctx, header);
		AttemptList.Draw(gui, new ImRect(rect.X + pad, rect.Y + pad, rect.W - pad * 2f, list), ctx);
		UiSpotlight.Draw(gui, rect, HudSpot.LevelCard);
	}

	/// <summary>The card as one line between the Hunt Bar and the race, moving along with what slides out of that bar.</summary>
	private void DrawStrip(ImGui gui, RunHudView view, AthCtx ctx, float compact, ImRect bar)
	{
		PluginConfig config = Plugin.Instance.MyConfig;
		HudWindow window = config.LevelCardWindow;

		if (!config.ShowLevelCard.Value)
		{
			return;
		}

		bool bottom = config.RunBarVertical.Value == HudVertical.Bottom;
		float shown = config.ShowLevelCardAttempts.Value ? 1f - compact : 0f;
		float width = Plugin.Instance.Services.RunOverlay.Footprint.x * UiScale.Factor(window.Width.Value);
		float gap = gui.GetRowHeight() * _gapRows;
		Vector2 size = Measure(gui, window, true, () => new Vector2(width, LevelStrip.Height(gui, ctx, shown)));
		ImRect rect = new(bar.Center.x - width * 0.5f + window.OffsetX.Value,
			(bottom ? bar.Top + gap : bar.Y - gap - size.y) - window.OffsetY.Value, size.x, size.y);

		DrawWindow(gui, HudTarget.LevelCard, rect, view, () =>
		{
			LevelStrip.Draw(gui, view, ctx, rect, bottom);
			UiSpotlight.Draw(gui, rect, HudSpot.LevelCard);
		});
	}

	/// <summary>How tall the list of attempts is, as far as it is out.</summary>
	private static float ListHeight(ImGui gui, AthCtx ctx, float compact)
	{
		return Plugin.Instance.MyConfig.ShowLevelCardAttempts.Value ? AttemptList.Height(gui, ctx) * (1f - compact) : 0f;
	}

	private void DrawMedals(ImGui gui, RunHudView view, Level level, float compact, ImRect rect)
	{
		if (!Plugin.Instance.MyConfig.ShowLevelCardMedals.Value)
		{
			return;
		}

		DrawWindow(gui, HudTarget.Medals, rect, view,
			() => _medalsHeight = DrawBlock(gui, rect, () => DrawMedalRows(gui, view, level, compact)));
	}

	private void DrawSplits(ImGui gui, RunHudView view, AthCtx ctx, ImRect rect)
	{
		if (!Plugin.Instance.MyConfig.Splits.Value)
		{
			return;
		}

		DrawWindow(gui, HudTarget.Splits, rect, view,
			() => _splitsHeight = DrawBlock(gui, rect, () => DrawSplitRows(gui, ctx)));
	}

	/// <summary>A window in its own Scale and Font, as solid as its Opacity says.</summary>
	private void DrawWindow(ImGui gui, HudTarget target, ImRect rect, RunHudView view, Action draw)
	{
		HudWindow window = Window(target);
		ImStyleSheet previous = Enter(gui, window);

		try
		{
			DrawScaledWindow(gui, target, window.Opacity.Value / 100f, rect, view, draw);
		}
		finally
		{
			gui.Style = previous;
		}
	}

	/// <summary>
	///     The window without its own back and padding: the island is its look, painted in the color the window would
	///     have, with the Warning Frame around it.
	/// </summary>
	private void DrawScaledWindow(ImGui gui, HudTarget target, float opacity, ImRect rect, RunHudView view,
		Action draw)
	{
		Color32 back = UiWindow.Back(gui, opacity);
		ImStyleWindow style = UiWindow.Translucent(gui, opacity);

		RunBarBand.Bare(gui);

		bool open = true;
		bool began = gui.BeginWindow(Title(target), ref open, ref _mouseOver[(int)target], rect, _windowFlags);

		gui.Style.Window = style;

		if (!began)
		{
			return;
		}

		try
		{
			DrawIsland(gui, view, back, rect);
			QuickEditFrame.Draw(gui, rect, RunBarBand.Radius(gui), target);
			draw();
		}
		finally
		{
			gui.EndWindow();
		}
	}

	private static HudWindow Window(HudTarget target)
	{
		PluginConfig config = Plugin.Instance.MyConfig;

		return target switch
		{
			HudTarget.Medals => config.MedalsWindow,
			HudTarget.Splits => config.SplitsWindow,
			_ => config.LevelCardWindow
		};
	}

	private static string Title(HudTarget target)
	{
		return target switch
		{
			HudTarget.Medals => _medalsTitle,
			HudTarget.Splits => _splitsTitle,
			_ => _cardTitle
		};
	}

	/// <summary>The island's back and its Warning Frame, round at every corner.</summary>
	private static void DrawIsland(ImGui gui, RunHudView view, Color32 back, ImRect island)
	{
		float radius = RunBarBand.Radius(gui);

		gui.Canvas.Rect(island, back, radius);
		UiWarningFrame.Draw(gui, island, radius, view);
	}

	/// <summary>A block's content in its own column, cut off at its edges. Says how tall it came out, padding included.</summary>
	private static float DrawBlock(ImGui gui, ImRect block, Action draw)
	{
		float pad = BlockPad(gui);

		gui.Canvas.PushClipRect(block);
		gui.Layout.Push(ImAxis.Vertical, block.WithPadding(pad));

		try
		{
			draw();

			return gui.Layout.GetContentRect().H + pad * 2f;
		}
		finally
		{
			gui.Layout.Pop();
			gui.Canvas.PopClipRect();
		}
	}

	private static float BlockPad(ImGui gui)
	{
		return gui.Style.Layout.InnerSpacing * _padShare;
	}

	/// <summary>A block's height as last drawn, or a few rows before it has been.</summary>
	private static float Measured(ImGui gui, float height)
	{
		return height > 0f ? height : gui.GetRowHeight() * _fallbackRows;
	}

	/// <summary>The medals under their heading.</summary>
	private void DrawMedalRows(ImGui gui, RunHudView view, Level level, float compact)
	{
		UiWidgets.Heading(gui, UiMetrics.Row(gui, 1f), _medalsLabel);
		_medalsCard.Draw(gui, view, level, compact);
	}

	/// <summary>The splits under their heading.</summary>
	private void DrawSplitRows(ImGui gui, AthCtx ctx)
	{
		UiWidgets.Heading(gui, UiMetrics.Row(gui, 1f), _splitsLabel);
		SplitsPanel.Draw(gui, ctx);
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
		ImRect inner = header.WithPadding(BlockPad(gui));
		float picture = PictureSize(gui, ctx).x;
		float shown = Mathf.Max(0f, header.W - TextWidth(gui) - BlockPad(gui) * 3f);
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
		ImRect inner = header.WithPadding(BlockPad(gui));
		float picture = PictureSize(gui, ctx).y;
		float shown = Mathf.Max(0f, header.H - WordsHeight(gui, ctx) - BlockPad(gui) * 3f);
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
		float bar = BlockPad(gui) + gui.GetRowHeight() * RunBarBand.StripRows;

		return new Vector2(header.x, header.y + bar + ListHeight(gui, ctx, compact));
	}

	/// <summary>
	///     How big the words are, and the picture beside them or above them as far as it is out.
	/// </summary>
	private static Vector2 HeaderSize(ImGui gui, AthCtx ctx, float compact)
	{
		float pad = BlockPad(gui);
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
		float scale = _scale * UiScale.Factor(window.Scale.Value) * UiScale.Factor(window.Width.Value);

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

	/// <summary>How wide the medals are: their rows, never narrower than their heading.</summary>
	private static float MedalsWidth(ImGui gui, float compact)
	{
		return Mathf.Max(MedalsCard.Width(gui, compact), HeadingWidth(gui, _medalsLabel)) + BlockPad(gui) * 2f;
	}

	/// <summary>How wide the splits are: their columns, never narrower than their heading.</summary>
	private static float SplitsWidth(ImGui gui)
	{
		return Mathf.Max(SplitsPanel.Width(gui), HeadingWidth(gui, _splitsLabel)) + BlockPad(gui) * 2f;
	}

	private static float HeadingWidth(ImGui gui, string label)
	{
		return UiText.Width(gui, label, gui.Style.Layout.TextSize * UiWidgets.HeadingSize);
	}
}
