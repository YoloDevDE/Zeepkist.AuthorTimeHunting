using System;
using System.Collections.Generic;
using System.Linq;
using AuthorTimeHunting.Entities;
using AuthorTimeHunting.Gamemodes;
using AuthorTimeHunting.Service;
using AuthorTimeHunting.States;
using AuthorTimeHunting.States.Ath;
using AuthorTimeHunting.UI.Hud;
using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.UI.Views;
using AuthorTimeHunting.Util;
using BepInEx.Configuration;
using Imui.Controls;
using Imui.Core;
using Imui.Rendering;
using Imui.Style;
using UnityEngine;
using ZeepSDK.UI;
using Logger = AuthorTimeHunting.Util.Logger;

namespace AuthorTimeHunting.UI.Screens;

/// <summary>
///     The Level Card: the level being hunted, top right where the game writes the level name until the player
///     drags it elsewhere. One shape of three blocks, flush right: the level's name, who made it and when, the
///     attempts and the time spent, with its picture beside them; the medals, fastest first, with your best run among
///     them where it stands; and the <see cref="SplitsPanel" />. Each block is as wide as it needs. Compact tucks the
///     picture away and narrows the medals; Auto is Compact while an attempt is being driven.
/// </summary>
public class LevelCard : IZeepGUIDrawer
{
	private const string _windowTitle = "Level Card";

	private const ImWindowFlag _windowFlags = ImWindowFlag.NoCloseButton | ImWindowFlag.NoResizing;

	/// <summary>How wide the name and the author may be, as a share of the screen and in pixels.</summary>
	private const float _widthFraction = 0.2f;

	private const float _minWidth = 300f;
	private const float _maxWidth = 460f;

	private const float _thumbnailAspect = 16f / 9f;

	/// <summary>How long the picture takes to tuck away or come out, in seconds.</summary>
	private const float _compactSeconds = 0.25f;

	/// <summary>
	///     How deep the strip along a seam between two blocks is, in rows, where no Warning Frame is drawn: as deep
	///     as the frame's glow.
	/// </summary>
	private const float _seamRows = 0.25f;

	/// <summary>How long an attempt has to have been driven before Auto turns the card Compact, in seconds.</summary>
	private const float _autoDelaySeconds = 1.5f;

	/// <summary>The widest difference a medal shows, which Compact leaves out.</summary>
	private const string _widestDiff = "+00:00.000";

	/// <summary>How big the whole card is, as a share of the theme: a little smaller than the menus.</summary>
	private const float _scale = 0.92f;

	/// <summary>How big the level's name is, and the day it went up, as a multiple of the theme's text.</summary>
	private const float _nameSize = 1.15f;

	private const float _dateSize = 0.8f;

	/// <summary>How big a medal the hunt does not need is, against a needed one.</summary>
	private const float _unneededShare = 0.82f;

	private const string _medalsLabel = "Medals";

	private const string _by = "by ";

	private const string _you = "You";

	private const string _noTime = "--:--.---";

	private const string _attemptsLabel = "Attempts ";

	private const string _splitsLabel = "Splits";

	private const string _show = "Show";

	private const string _hide = "Hide";

	/// <summary>How big the word on the Show/Hide button is, as a multiple of the theme's text.</summary>
	private const float _toggleSize = 0.85f;

	/// <summary>What a block is taken to need, in rows, before it has been drawn once.</summary>
	private const float _fallbackRows = 3f;

	/// <summary>Comes in after the Run Bar.</summary>
	private readonly UiFadeIn _fade = new(1.5f);

	private readonly MedalArt _medals;

	/// <summary>Whether the mouse is in use: the card's buttons only show while it is.</summary>
	private readonly PointerActivity _pointer = new();

	/// <summary>Whether the buttons show this frame: the mouse is in use or over the card.</summary>
	private bool _buttons;

	/// <summary>How far the card is toward Compact: 0 all out, 1 tucked away.</summary>
	private float _compact;

	/// <summary>How tall the medals came out last frame; the card is placed before they are drawn.</summary>
	private float _medalsHeight;

	private bool _mouseOverWindow;

	/// <summary>How tall the splits came out last frame.</summary>
	private float _splitsHeight;

	public LevelCard(MedalArt medals)
	{
		_medals = medals;
	}

	public IHuntRun ActiveRun { get; set; }

	public bool Visible { get; set; } = true;

	public void OnZeepGUI(ImGui gui)
	{
		UiTheme.Read(gui);

		if (!Visible || !Plugin.Instance.MyConfig.ShowLevelCard.Value)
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
			DrawWindow(gui, view, ActiveRun.Ctx);
		}
		finally
		{
			_fade.End(gui);
		}
	}

	/// <summary>The card a little smaller than the theme, and then as big as its Scale and Font settings say.</summary>
	private void DrawWindow(ImGui gui, RunHudView view, AthCtx ctx)
	{
		PluginConfig config = Plugin.Instance.MyConfig;
		ImStyleLayout layout = UiScale.Push(gui, _scale * UiScale.Factor(config.LevelCardScale.Value),
			UiScale.Factor(config.LevelCardFont.Value));

		try
		{
			DrawScaled(gui, view, ctx);
		}
		finally
		{
			gui.Style.Layout = layout;
		}
	}

	/// <summary>
	///     The window as big as the three blocks together, its own back and padding gone: the blocks are its look,
	///     painted in the color the window would have.
	/// </summary>
	private void DrawScaled(ImGui gui, RunHudView view, AthCtx ctx)
	{
		float opacity = Plugin.Instance.MyConfig.LevelCardOpacity.Value / 100f;
		Color32 back = UiWindow.Back(gui, opacity);
		float compact = Compact(ctx);
		Vector2 header = HeaderSize(gui, compact);
		float medals = MedalsWidth(gui, compact);
		float splits = SplitsWidth(gui);
		float width = Mathf.Max(header.x, Mathf.Max(medals, splits));
		float height = header.y + Measured(gui, _medalsHeight) + Measured(gui, _splitsHeight)
		               + ImWindow.GetTitleBarHeight(gui);
		ImRect rect = ImWindowPlacement.PlaceAutoSized(gui, _windowTitle.AsSpan(), width, height,
			Mirrored() ? ImWindowAnchor.TopLeft : ImWindowAnchor.TopRight);

		_buttons = _pointer.Active() || _mouseOverWindow;
		ImStyleWindow style = UiWindow.Translucent(gui, opacity);

		RunBarBand.Bare(gui);

		bool open = true;
		bool began = gui.BeginWindow(_windowTitle, ref open, ref _mouseOverWindow, rect, _windowFlags);

		gui.Style.Window = style;

		if (!began)
		{
			return;
		}

		try
		{
			DrawBlocks(gui, view, ctx, back, header, medals, splits);
		}
		finally
		{
			gui.EndWindow();
		}
	}

	/// <summary>
	///     How far toward Compact the card is this frame, moving toward what the layout asks for. Auto asks for it
	///     once an attempt has been driven for a moment; a respawn starts a new one and opens the card again.
	/// </summary>
	private float Compact(AthCtx ctx)
	{
		LevelCardLayout layout = Plugin.Instance.MyConfig.LevelCardLayout.Value;
		bool driving = ctx.CurrentLevel?.IsTiming == true && GameStateObserver.RunTime >= _autoDelaySeconds;
		bool wanted = layout == LevelCardLayout.Compact || (layout == LevelCardLayout.Auto && driving);

		_compact = Mathf.MoveTowards(_compact, wanted ? 1f : 0f, Time.unscaledDeltaTime / _compactSeconds);

		return UiMotion.Ease(_compact);
	}

	/// <summary>
	///     The header, the medals and the splits, one under the other against the right edge, or the left when
	///     mirrored. A corner is round where the block sticks out past its neighbor, square where the shape goes on.
	/// </summary>
	private void DrawBlocks(ImGui gui, RunHudView view, AthCtx ctx, Color32 back, Vector2 header, float medals,
		float splits)
	{
		ImRect area = gui.Layout.GetBoundsRect();
		float radius = RunBarBand.Radius(gui);
		ImRect top = new(Flush(area, header.x), area.Top - header.y, header.x, header.y);
		ImRect middle = new(Flush(area, medals), top.Y - Measured(gui, _medalsHeight), medals,
			Measured(gui, _medalsHeight));
		ImRect bottom = new(Flush(area, splits), middle.Y - Measured(gui, _splitsHeight), splits,
			Measured(gui, _splitsHeight));

		ImRectRadius topCorners = Corners(0f, Corner(header.x > medals, radius), 0f);
		ImRectRadius middleCorners = Corners(Corner(medals > header.x, radius), Corner(medals > splits, radius), 0f);
		ImRectRadius bottomCorners = Corners(Corner(splits > medals, radius), radius, radius);

		gui.Canvas.Rect(top, back, topCorners);
		gui.Canvas.Rect(middle, back, middleCorners);
		gui.Canvas.Rect(bottom, back, bottomCorners);
		DrawWarning(gui, view, top, topCorners, default, middle);
		DrawWarning(gui, view, middle, middleCorners, top, bottom);
		DrawWarning(gui, view, bottom, bottomCorners, middle, default);

		DrawHeader(gui, view, ctx.CurrentLevel, top);
		_medalsHeight = DrawBlock(gui, middle, () => DrawMedals(gui, view, ctx.CurrentLevel));
		_splitsHeight = DrawBlock(gui, bottom, () => DrawSplits(gui, ctx));
	}

	/// <summary>
	///     The Warning Frame along the block's edges, but not where it meets the block above or below it, so the
	///     three blocks glow as one outline.
	/// </summary>
	private static void DrawWarning(ImGui gui, RunHudView view, ImRect block, ImRectRadius corners, ImRect above,
		ImRect below)
	{
		float band = gui.GetRowHeight() * _seamRows;
		ImRect middle = new(block.X, block.Y + band, block.W, block.H - band * 2f);
		List<ImRect> visible = [middle];

		visible.AddRange(Outside(new ImRect(block.X, block.Top - band, block.W, band), above, band));
		visible.AddRange(Outside(new ImRect(block.X, block.Y, block.W, band), below, band));

		foreach (ImRect clip in visible.Where(clip => clip.W > 0f && clip.H > 0f))
		{
			gui.Canvas.PushClipRect(clip);
			UiWarningFrame.Draw(gui, block, corners, view);
			gui.Canvas.PopClipRect();
		}
	}

	/// <summary>
	///     The parts of <paramref name="strip" /> left and right of where <paramref name="neighbor" /> covers it, the
	///     covered part narrowed by <paramref name="edge" /> at both ends so the glow up the sides goes on unbroken.
	/// </summary>
	private static List<ImRect> Outside(ImRect strip, ImRect neighbor, float edge)
	{
		float left = Mathf.Max(strip.X, neighbor.X) + edge;
		float right = Mathf.Min(strip.Right, neighbor.Right) - edge;

		if (neighbor.W <= 0f || right <= left)
		{
			return [strip];
		}

		return
		[
			new ImRect(strip.X, strip.Y, left - strip.X, strip.H),
			new ImRect(right, strip.Y, strip.Right - right, strip.H)
		];
	}

	private static float Corner(bool round, float radius)
	{
		return round ? radius : 0f;
	}

	/// <summary>Where a block of <paramref name="width" /> starts: against the right edge, or the left when mirrored.</summary>
	private static float Flush(ImRect area, float width)
	{
		return Mirrored() ? area.X : area.Right - width;
	}

	/// <summary>
	///     A block's corners by side: the two on the side the blocks step on, top and bottom, and the bottom one on
	///     the side they stand flush against. The top one there is always square.
	/// </summary>
	private static ImRectRadius Corners(float topStep, float bottomStep, float bottomFlush)
	{
		if (Mirrored())
		{
			return new ImRectRadius(0f, topStep, bottomStep, bottomFlush);
		}

		return new ImRectRadius(topStep, 0f, bottomFlush, bottomStep);
	}

	private static bool Mirrored()
	{
		return Plugin.Instance.MyConfig.MirrorLevelCard.Value;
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
		return gui.Style.Layout.InnerSpacing * 2f;
	}

	/// <summary>A block's height as last drawn, or a few rows before it has been.</summary>
	private static float Measured(ImGui gui, float height)
	{
		return height > 0f ? height : gui.GetRowHeight() * _fallbackRows;
	}

	/// <summary>
	///     The name, the author and the day the level went up, the attempts and the time under them, and the level's
	///     picture at the right - the left when mirrored - sliding out past the edge as the card turns Compact.
	/// </summary>
	private void DrawHeader(ImGui gui, RunHudView view, Level level, ImRect header)
	{
		float row = gui.GetRowHeight();
		float size = gui.Style.Layout.TextSize;
		ImRect inner = header.WithPadding(BlockPad(gui));
		float picture = inner.H * _thumbnailAspect;
		float shown = Mathf.Max(0f, header.W - TextWidth(gui) - BlockPad(gui) * 3f);
		bool mirrored = Mirrored();
		float textLeft = mirrored ? inner.Right - TextWidth(gui) : inner.X;
		UiColumn rows = new(new ImRect(textLeft, inner.Y, TextWidth(gui), inner.H), row);
		ImRect visible = new(mirrored ? inner.X : inner.Right - shown, inner.Y, shown, inner.H);

		DrawPicture(gui, visible, mirrored ? visible.Right - picture : visible.X, picture, level);
		Line(gui, view.LevelName, Color.Style.Text.LevelName, rows.Row(_nameSize), size * _nameSize);
		DrawAuthor(gui, view, rows.Row(1f));
		DrawReleased(gui, view, rows.Row(_dateSize), size * _dateSize);
		DrawEffort(gui, view, rows.Row(1f));
	}

	/// <summary>
	///     The level's picture starting at <paramref name="left" />, as much of it as <paramref name="visible" /> has
	///     room for, the rest past the edge. Nothing until the game has it.
	/// </summary>
	private static void DrawPicture(ImGui gui, ImRect visible, float left, float width, Level level)
	{
		Texture2D picture = level == null ? null : LevelThumbnails.Get(level.LevelUid);

		if (picture == null || visible.W <= 0f)
		{
			return;
		}

		gui.Canvas.PushRectMask(visible, visible.H * 0.08f);

		try
		{
			gui.Image(picture, new ImRect(left, visible.Y, width, visible.H));
		}
		finally
		{
			gui.Canvas.PopRectMask();
		}
	}

	/// <summary>How wide the header is: its words, and the picture beside them as far as it is out.</summary>
	private static Vector2 HeaderSize(ImGui gui, float compact)
	{
		float row = gui.GetRowHeight();
		float pad = BlockPad(gui);
		float inner = row * (_nameSize + 1f + _dateSize + 1f);
		float picture = (inner * _thumbnailAspect + pad) * (1f - compact);

		return new Vector2(TextWidth(gui) + picture + pad * 2f, inner + pad * 2f);
	}

	/// <summary>How wide the name, the author and the attempts may be.</summary>
	private static float TextWidth(ImGui gui)
	{
		return UiMetrics.Width(gui, _widthFraction, _minWidth * _scale, _maxWidth * _scale);
	}

	/// <summary>
	///     The medals the Medals button picks, by time, fastest first, then your best run: as long as it beats none of
	///     them, at the bottom; once it does, right above the fastest one it beats, which shows its check.
	/// </summary>
	private void DrawMedals(ImGui gui, RunHudView view, Level level)
	{
		ConfigEntry<MedalListMode> mode = Plugin.Instance.MyConfig.LevelCardMedals;
		ImRect heading = UiMetrics.Row(gui, 1f);

		UiWidgets.Heading(gui, heading, _medalsLabel);

		string label = ModeName(mode.Value);

		if (Toggle(gui, ButtonAt(gui, heading, heading.Right, label), label))
		{
			mode.Value = Next(mode.Value);
		}

		List<(HuntMedal Medal, double Time)> medals = MedalLadder.Listed(level, view, mode.Value);
		int you = medals.FindIndex(medal => MedalLadder.Beaten(level, medal.Time));
		List<Action> rows = medals.Select(medal => (Action)(() => DrawMedal(gui, view, level, medal.Medal, medal.Time,
			MedalLadder.Beaten(level, medal.Time)))).ToList();

		rows.Insert(you < 0 ? medals.Count : you, () => DrawYou(gui, level));
		rows.ForEach(row => row());
		gui.AddSpacing();
	}

	private static string ModeName(MedalListMode mode)
	{
		return mode switch
		{
			MedalListMode.FromMinimum => "From Minimum",
			MedalListMode.Adjacent => "Adjacent",
			_ => mode.ToString()
		};
	}

	/// <summary>
	///     A medal and its time in the medal's color. A beaten one has a check after it. Once you have a time, how far
	///     your best run is from it follows: green where it is faster, orange where it still has to get there. A
	///     medal above the target, which the hunt does not need, is smaller and gray.
	/// </summary>
	private void DrawMedal(ImGui gui, RunHudView view, Level level, HuntMedal medal, double time, bool beaten)
	{
		bool needed = RunSettings.LadderIndex(medal) >= RunSettings.LadderIndex(view.Goal);
		float share = needed ? 1f : _unneededShare;
		ImRect row = gui.AddLayoutRectWithSpacing(gui.GetLayoutWidth(), gui.GetRowHeight() * share);
		float size = gui.Style.Layout.TextSize * share;
		float gap = gui.Style.Layout.InnerSpacing * 2f;
		float lead = Lead(gui);
		float width = UiText.Width(gui, _noTime, gui.Style.Layout.TextSize);
		float check = row.H * 0.7f;
		float checkLeft = row.X + lead + width + gap;
		float diffLeft = checkLeft + check + gap;
		Color32 colour = needed ? MedalColours.Of(medal) : Color.Style.Text.Muted;

		UiWidgets.Medal(gui, new ImRect(row.X, row.Y, row.H, row.H), _medals.Of(medal), colour);
		DrawVeil(gui, new ImRect(row.X, row.Y, row.H, row.H), needed);
		Line(gui, TimeFormatter.FormatTime(time), colour, new ImRect(row.X + lead, row.Y, width, row.H), size);
		DrawCheck(gui, new ImRect(checkLeft, row.Center.y - check * 0.5f, check, check), beaten);
		DrawDiff(gui, level, time, beaten && needed, needed,
			new ImRect(diffLeft, row.Y, UiText.Width(gui, _widestDiff, size), row.H), size);
	}

	/// <summary>The card's color half over an unneeded medal's picture, so it reads gray.</summary>
	private static void DrawVeil(ImGui gui, ImRect rect, bool needed)
	{
		if (needed)
		{
			return;
		}

		Color32 back = UiWindow.Back(gui, 1f);

		gui.Canvas.Rect(rect, new Color32(back.r, back.g, back.b, 150));
	}

	private static void DrawCheck(ImGui gui, ImRect rect, bool beaten)
	{
		if (!beaten)
		{
			return;
		}

		UiIcons.Draw(gui, rect, UiIcon.Check, Color.Style.Status.Positive);
	}

	/// <summary>
	///     Your best run against the medal's time: "-1.234" in green, "+0.567" in orange, gray for a medal the hunt
	///     does not need. Nothing without a time.
	/// </summary>
	private static void DrawDiff(ImGui gui, Level level, double time, bool ahead, bool needed, ImRect rect, float size)
	{
		if (level == null || level.PersonalBestTime < 0)
		{
			return;
		}

		Line(gui, TimeFormatter.FormatDelta(level.PersonalBestTime - time), DiffColour(ahead, needed), rect, size);
	}

	private static Color32 DiffColour(bool ahead, bool needed)
	{
		if (!needed)
		{
			return Color.Style.Text.Muted;
		}

		return ahead ? Color.Style.Status.Positive : Color.Style.Status.Overtime;
	}

	/// <summary>"You" and your best run on the level, or no time while there is none.</summary>
	private static void DrawYou(ImGui gui, Level level)
	{
		ImRect row = gui.AddLayoutRectWithSpacing(gui.GetLayoutWidth(), gui.GetRowHeight());
		float size = gui.Style.Layout.TextSize;
		float lead = Lead(gui);

		Line(gui, _you, Color.Style.Text.Yours, new ImRect(row.X, row.Y, lead, row.H), size);
		Line(gui, BestTime(level), Color.Style.Text.Yours, new ImRect(row.X + lead, row.Y, row.W - lead, row.H), size);
	}

	private static string BestTime(Level level)
	{
		if (level == null || level.PersonalBestTime < 0)
		{
			return _noTime;
		}

		return TimeFormatter.FormatTime(level.PersonalBestTime);
	}

	/// <summary>Where the times start: past a medal, or past "You", whichever is wider.</summary>
	private static float Lead(ImGui gui)
	{
		return Mathf.Max(gui.GetRowHeight(), UiText.Width(gui, _you, gui.Style.Layout.TextSize))
		       + gui.Style.Layout.InnerSpacing * 2f;
	}

	/// <summary>A row that folds the splits out or away, and the splits under it while they are out.</summary>
	private void DrawSplits(ImGui gui, AthCtx ctx)
	{
		ConfigEntry<bool> shown = Plugin.Instance.MyConfig.Splits;
		ImRect row = UiMetrics.Row(gui, 1f);

		UiWidgets.Heading(gui, row, _splitsLabel);

		string label = shown.Value ? _hide : _show;
		ImRect fold = ButtonAt(gui, row, row.Right, label);

		if (Toggle(gui, fold, label))
		{
			shown.Value = !shown.Value;
		}

		if (!shown.Value)
		{
			return;
		}

		DrawSplitModes(gui, row, fold.X - gui.Style.Layout.InnerSpacing);
		SplitsPanel.Draw(gui, ctx);
	}

	/// <summary>Left of Hide: the button that steps through which checkpoints show, then through which numbers.</summary>
	private void DrawSplitModes(ImGui gui, ImRect row, float right)
	{
		PluginConfig config = Plugin.Instance.MyConfig;
		string columnLabel = config.SplitColumns.Value.ToString();
		string rowLabel = config.SplitRows.Value.ToString();
		ImRect columns = ButtonAt(gui, row, right, columnLabel);
		ImRect rows = ButtonAt(gui, row, columns.X - gui.Style.Layout.InnerSpacing, rowLabel);

		if (Toggle(gui, rows, rowLabel))
		{
			config.SplitRows.Value = Next(config.SplitRows.Value);
		}

		if (!Toggle(gui, columns, columnLabel))
		{
			return;
		}

		config.SplitColumns.Value = Next(config.SplitColumns.Value);
	}

	/// <summary>The mode after this one, round from the last to the first.</summary>
	private static T Next<T>(T mode) where T : Enum
	{
		int count = Enum.GetValues(typeof(T)).Length;

		return (T)Enum.ToObject(typeof(T), (Convert.ToInt32(mode) + 1) % count);
	}

	/// <summary>Where a small button with the label goes in the row, its right edge at <paramref name="right" />.</summary>
	private static ImRect ButtonAt(ImGui gui, ImRect row, float right, string label)
	{
		float width = ButtonWidth(gui, label);

		return new ImRect(right - width, row.Y, width, row.H);
	}

	private static float ButtonWidth(ImGui gui, string label)
	{
		return UiText.Width(gui, label, gui.Style.Layout.TextSize * _toggleSize) + gui.GetRowHeight();
	}

	/// <summary>
	///     A small button on a heading's row: folds the splits out or away, or steps through a mode. Not there while
	///     the mouse rests and is not over the card.
	/// </summary>
	private bool Toggle(ImGui gui, ImRect button, string label)
	{
		if (!_buttons)
		{
			return false;
		}

		float size = gui.Style.Layout.TextSize * _toggleSize;

		uint id = gui.GetNextControlId();
		bool clicked = gui.InvisibleButton(id, button);
		Color32 back = gui.IsControlHovered(id) ? Color.Style.Surface.ButtonHovered : Color.Style.Surface.Button;

		gui.Canvas.Rect(button, back, button.H * 0.3f);
		UiText.Centre(gui, label, Color.Style.Text.Default, button, size);

		return clicked;
	}

	/// <summary>The attempts, the stopwatch and the time spent, and at the right the button that steps the layout.</summary>
	private void DrawEffort(ImGui gui, RunHudView view, ImRect effort)
	{
		ConfigEntry<LevelCardLayout> layout = Plugin.Instance.MyConfig.LevelCardLayout;
		string mode = layout.Value.ToString();
		ImRect button = ButtonAt(gui, effort, effort.Right, mode);

		if (Toggle(gui, button, mode))
		{
			layout.Value = Next(layout.Value);
		}

		ImRect row = new(effort.X, effort.Y, button.X - effort.X - gui.Style.Layout.InnerSpacing, effort.H);
		float size = gui.Style.Layout.TextSize;
		float half = row.W * 0.5f;
		float label = UiText.Width(gui, _attemptsLabel, size);
		float icon = row.H * 0.8f;
		float gap = gui.Style.Layout.InnerSpacing;

		Line(gui, _attemptsLabel, UiText.Muted(gui), new ImRect(row.X, row.Y, label, row.H), size);
		Line(gui, UiNumbers.Text(view.Attempts), Color.Style.Text.Strong,
			new ImRect(row.X + label, row.Y, half - label, row.H), size);

		UiIcons.Draw(gui, new ImRect(row.X + half, row.Y + (row.H - icon) * 0.5f, icon, icon), UiIcon.Stopwatch,
			UiText.Muted(gui));
		Line(gui, view.LevelDuration, Color.Style.Text.Strong,
			new ImRect(row.X + half + icon + gap, row.Y, half - icon - gap, row.H), size);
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

		Line(gui, $"{view.Released} ({view.ReleasedAgo})", Color.Style.Text.Joiner, row, size);
	}

	/// <summary>One line of text that gives way with an ellipsis rather than running out of the card.</summary>
	private static void Line(ImGui gui, string text, Color32 colour, ImRect rect, float size)
	{
		ImTextSettings settings = new(size, 0f, 0.5f, false, ImTextOverflow.Ellipsis);

		gui.Text(text.AsSpan(), in settings, colour, rect);
	}

	/// <summary>
	///     How wide the medals are: the medal, its time, the check and the difference, or in Compact without the
	///     difference. Never narrower than their heading and its button.
	/// </summary>
	private static float MedalsWidth(ImGui gui, float compact)
	{
		float size = gui.Style.Layout.TextSize;
		float gap = gui.Style.Layout.InnerSpacing * 2f;
		float time = UiText.Width(gui, _noTime, size);
		float check = gui.GetRowHeight() * 0.7f;
		float diff = (gap + UiText.Width(gui, _widestDiff, size)) * (1f - compact);
		float heading = UiText.Width(gui, _medalsLabel, size) + gap
		                                                      + ButtonWidth(gui,
			                                                      ModeName(Plugin.Instance.MyConfig.LevelCardMedals.Value));

		return Mathf.Max(Lead(gui) + time + gap + check + diff, heading) + BlockPad(gui) * 2f;
	}

	/// <summary>How wide the splits are while out, or just their heading and its buttons.</summary>
	private static float SplitsWidth(ImGui gui)
	{
		PluginConfig config = Plugin.Instance.MyConfig;
		float gap = gui.Style.Layout.InnerSpacing;
		float heading = UiText.Width(gui, _splitsLabel, gui.Style.Layout.TextSize) + gap * 2f;

		if (!config.Splits.Value)
		{
			return heading + ButtonWidth(gui, _show) + BlockPad(gui) * 2f;
		}

		float buttons = ButtonWidth(gui, config.SplitRows.Value.ToString()) + gap
		                                                                    + ButtonWidth(gui,
			                                                                    config.SplitColumns.Value.ToString()) + gap +
		                                                                    ButtonWidth(gui, _hide);

		return Mathf.Max(SplitsPanel.Width(gui), heading + buttons) + BlockPad(gui) * 2f;
	}
}
