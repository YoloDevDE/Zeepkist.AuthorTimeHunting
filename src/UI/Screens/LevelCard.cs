using System;
using System.Collections.Generic;
using System.Linq;
using AuthorTimeHunting.Entities;
using AuthorTimeHunting.Gamemodes;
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
///     drags it elsewhere. Its name, who made it and when, over its picture; every medal it has, fastest first, with
///     your best run among them where it stands; how many attempts and how long it has taken so far, and the
///     <see cref="SplitsPanel" /> folded out under it.
/// </summary>
public class LevelCard : IZeepGUIDrawer
{
	private const string _windowTitle = "Level Card";

	private const ImWindowFlag _windowFlags = ImWindowFlag.NoCloseButton | ImWindowFlag.NoResizing;

	private const float _widthFraction = 0.2f;
	private const float _minWidth = 300f;
	private const float _maxWidth = 460f;

	/// <summary>How big the whole card is, as a share of the theme: a little smaller than the menus.</summary>
	private const float _scale = 0.92f;

	/// <summary>How big the level's name is, and the day it went up, as a multiple of the theme's text.</summary>
	private const float _nameSize = 1.15f;

	private const float _dateSize = 0.8f;

	/// <summary>How far into the picture its fade reaches, as a share of its width.</summary>
	private const float _fadeReach = 0.55f;

	/// <summary>How many bands the fade over the picture is drawn in. Imui has no gradient.</summary>
	private const int _fadeBands = 16;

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

	/// <summary>
	///     How much of the screen the card may take before it scrolls. A level with thirty checkpoints is rare and
	///     would otherwise draw a column taller than the game.
	/// </summary>
	private const float _heightCap = 0.7f;

	/// <summary>What the card is taken to need before it has been drawn once: the card itself and the Splits row.</summary>
	private const float _fallbackRows = 6f;

	/// <summary>Comes in after the Run Bar.</summary>
	private readonly UiFadeIn _fade = new(1.5f);

	private readonly MedalArt _medals;

	private float _contentHeight;

	private bool _mouseOverWindow;

	public LevelCard(MedalArt medals)
	{
		_medals = medals;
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

	/// <summary>The card a little smaller than the theme: its text, and with it every row.</summary>
	private void DrawWindow(ImGui gui, RunHudView view, AthCtx ctx)
	{
		float text = gui.Style.Layout.TextSize;

		gui.Style.Layout.TextSize = text * _scale;

		try
		{
			DrawScaled(gui, view, ctx);
		}
		finally
		{
			gui.Style.Layout.TextSize = text;
		}
	}

	private void DrawScaled(ImGui gui, RunHudView view, AthCtx ctx)
	{
		ImRect rect = ImWindowPlacement.PlaceAutoSized(gui, _windowTitle.AsSpan(), Width(gui), Height(gui),
			ImWindowAnchor.TopRight);

		bool open = true;

		ImStyleWindow style = UiWindow.Translucent(gui, Plugin.Instance.MyConfig.LevelCardOpacity.Value / 100f);
		bool began = gui.BeginWindow(_windowTitle, ref open, ref _mouseOverWindow, rect, _windowFlags);

		gui.Style.Window = style;

		if (!began)
		{
			return;
		}

		try
		{
			UiWarningFrame.Draw(gui, rect, gui.Style.Window.Box.BorderRadius.TopLeft, view);
			DrawHeader(gui, view, ctx.CurrentLevel);
			DrawMedals(gui, view, ctx.CurrentLevel);
			DrawEffort(gui, view, gui.AddLayoutRectWithSpacing(gui.GetLayoutWidth(), gui.GetRowHeight()));
			DrawSplits(gui, ctx);

			_contentHeight = UiMetrics.ContentHeight(gui);
		}
		finally
		{
			gui.EndWindow();
		}
	}

	/// <summary>The header: the name, the author and the day the level went up, over the level's faded picture.</summary>
	private static void DrawHeader(ImGui gui, RunHudView view, Level level)
	{
		float row = gui.GetRowHeight();
		float pad = gui.Style.Layout.InnerSpacing * 2f;
		float size = gui.Style.Layout.TextSize;
		ImRect header = gui.AddLayoutRectWithSpacing(gui.GetLayoutWidth(),
			row * (_nameSize + 1f + _dateSize) + pad * 2f);
		UiColumn rows = new(header.WithPadding(pad), row);

		DrawPicture(gui, header, level);
		Line(gui, view.LevelName, Color.Style.Text.LevelName, rows.Row(_nameSize), size * _nameSize);
		DrawAuthor(gui, view, rows.Row(1f));
		DrawReleased(gui, view, rows.Row(_dateSize), size * _dateSize);
	}

	/// <summary>
	///     The level's whole picture at the right end of the header, fading out to the left into the card, so the
	///     name and the author stand on the card's own color. Nothing until the game has it.
	/// </summary>
	private static void DrawPicture(ImGui gui, ImRect header, Level level)
	{
		Texture2D picture = level == null ? null : LevelThumbnails.Get(level.LevelUid);

		if (picture == null)
		{
			return;
		}

		float scale = Mathf.Min(header.W / picture.width, header.H / picture.height);
		float width = picture.width * scale;
		ImRect shown = new(header.Right - width, header.Center.y - picture.height * scale * 0.5f, width,
			picture.height * scale);

		gui.Canvas.PushRectMask(header, header.H * 0.08f);

		try
		{
			gui.Image(picture, shown);
			DrawFade(gui, shown);
		}
		finally
		{
			gui.Canvas.PopRectMask();
		}
	}

	/// <summary>Bands of the card's own color over the picture's left part, solid at its edge and gone halfway in.</summary>
	private static void DrawFade(ImGui gui, ImRect picture)
	{
		Color32 back = UiWindow.Back(gui, Plugin.Instance.MyConfig.LevelCardOpacity.Value / 100f);
		float band = picture.W * _fadeReach / _fadeBands;

		for (int index = 0; index < _fadeBands; index++)
		{
			float share = 1f - (index + 0.5f) / _fadeBands;
			Color32 colour = new(back.r, back.g, back.b, (byte)(back.a * share));

			gui.Canvas.Rect(new ImRect(picture.X + band * index, picture.Y, band + 1f, picture.H), colour);
		}
	}

	/// <summary>
	///     The medals the Medals button picks, fastest first, then your best run: as long as it beats none of them,
	///     at the bottom; once it does, right above the best one it beats, which shows its check.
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

		HuntMedal? best = level?.BestMedal();
		List<(HuntMedal Medal, double Time)> medals = Listed(Medals(level), view, best, mode.Value);
		int you = medals.FindIndex(medal => Beaten(medal.Medal, best));
		List<Action> rows = medals.Select(medal => (Action)(() => DrawMedal(gui, view, level, medal.Medal, medal.Time,
			Beaten(medal.Medal, best)))).ToList();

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

	/// <summary>The medals the mode lists, out of all the level has.</summary>
	private static List<(HuntMedal Medal, double Time)> Listed(List<(HuntMedal Medal, double Time)> medals,
		RunHudView view, HuntMedal? best, MedalListMode mode)
	{
		int target = RunSettings.LadderIndex(view.Goal);
		int minimum = Mathf.Max(target, RunSettings.LadderIndex(view.SkipMedal));
		List<(HuntMedal Medal, double Time)> beaten = medals.Where(medal => Beaten(medal.Medal, best)).ToList();
		List<(HuntMedal Medal, double Time)> next = medals.Where(medal => !Beaten(medal.Medal, best)).TakeLast(1).ToList();

		return mode switch
		{
			MedalListMode.All => medals,
			MedalListMode.Relevant => medals.Where(medal => Between(medal.Medal, target, minimum)).ToList(),
			MedalListMode.Next => next,
			MedalListMode.Adjacent => next.Concat(beaten.Take(1)).ToList(),
			MedalListMode.None => [],
			_ => medals.Where(medal => RunSettings.LadderIndex(medal.Medal) <= minimum).ToList()
		};
	}

	private static bool Between(HuntMedal medal, int target, int minimum)
	{
		int index = RunSettings.LadderIndex(medal);

		return index >= target && index <= minimum;
	}

	/// <summary>The medals the level has a time for: GTR's while it has them, then the level's own.</summary>
	private static List<(HuntMedal Medal, double Time)> Medals(Level level)
	{
		if (level == null)
		{
			return [];
		}

		List<(HuntMedal Medal, double Time)> ladder =
		[
			(HuntMedal.WorldRecord, level.Board?.WorldRecordTime ?? 0d), (HuntMedal.Apex, level.Board?.ApexTime ?? 0d),
			(HuntMedal.Expert, level.Board?.ExpertTime ?? 0d), (HuntMedal.Author, level.AuthorTime),
			(HuntMedal.Gold, level.GoldTime), (HuntMedal.Silver, level.SilverTime), (HuntMedal.Bronze, level.BronzeTime)
		];

		return ladder.Where(medal => medal.Time > 0d).ToList();
	}

	/// <summary>A medal is beaten when it is the best one your run earned or any below it.</summary>
	private static bool Beaten(HuntMedal medal, HuntMedal? best)
	{
		return best != null && RunSettings.LadderIndex(medal) >= RunSettings.LadderIndex(best.Value);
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
		Color32 colour = needed ? MedalColour(medal) : Color.Style.Text.Muted;

		UiWidgets.Medal(gui, new ImRect(row.X, row.Y, row.H, row.H), _medals.Of(medal), colour);
		DrawVeil(gui, new ImRect(row.X, row.Y, row.H, row.H), needed);
		Line(gui, TimeFormatter.FormatTime(time), colour, new ImRect(row.X + lead, row.Y, width, row.H), size);
		DrawCheck(gui, new ImRect(checkLeft, row.Center.y - check * 0.5f, check, check), beaten);
		DrawDiff(gui, level, time, beaten && needed, needed,
			new ImRect(diffLeft, row.Y, row.Right - diffLeft, row.H), size);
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

	private static Color32 MedalColour(HuntMedal medal)
	{
		return medal switch
		{
			HuntMedal.WorldRecord => Color.Zeepkist.Medal.WorldRecord,
			HuntMedal.Apex => Color.Zeepkist.Medal.Apex,
			HuntMedal.Expert => Color.Zeepkist.Medal.Expert,
			HuntMedal.Author => Color.Zeepkist.Medal.AuthorText,
			HuntMedal.Silver => Color.Zeepkist.Medal.Silver,
			HuntMedal.Bronze => Color.Zeepkist.Medal.Bronze,
			_ => Color.Zeepkist.Medal.Gold
		};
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
	private static void DrawSplits(ImGui gui, AthCtx ctx)
	{
		ConfigEntry<bool> shown = Plugin.Instance.MyConfig.Splits;

		UiWidgets.Rule(gui);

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
	private static void DrawSplitModes(ImGui gui, ImRect row, float right)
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
		float width = UiText.Width(gui, label, gui.Style.Layout.TextSize * _toggleSize) + row.H;

		return new ImRect(right - width, row.Y, width, row.H);
	}

	/// <summary>A small button on a heading's row: folds the splits out or away, or steps through a mode.</summary>
	private static bool Toggle(ImGui gui, ImRect button, string label)
	{
		float size = gui.Style.Layout.TextSize * _toggleSize;

		uint id = gui.GetNextControlId();
		bool clicked = gui.InvisibleButton(id, button);
		Color32 back = gui.IsControlHovered(id) ? Color.Style.Surface.ButtonHovered : Color.Style.Surface.Button;

		gui.Canvas.Rect(button, back, button.H * 0.3f);
		UiText.Centre(gui, label, Color.Style.Text.Default, button, size);

		return clicked;
	}

	/// <summary>The attempts on the left, the stopwatch and the time spent on the right.</summary>
	private static void DrawEffort(ImGui gui, RunHudView view, ImRect row)
	{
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

	/// <summary>As wide as the card wants to be, or as the splits need, whichever is more.</summary>
	private static float Width(ImGui gui)
	{
		float card = UiMetrics.Width(gui, _widthFraction, _minWidth * _scale, _maxWidth * _scale);
		float splits = SplitsPanel.Width(gui) + gui.Style.Window.ContentPadding.Horizontal
		                                      + UiMetrics.Slack(gui) * 2f;

		return Mathf.Max(card, splits);
	}

	private float Height(ImGui gui)
	{
		float cap = gui.Canvas.SafeScreenRect.H * _heightCap;

		return Mathf.Min(UiMetrics.WindowHeight(gui, _contentHeight, _fallbackRows), cap);
	}
}
