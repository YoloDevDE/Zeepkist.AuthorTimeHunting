using System;
using System.Collections.Generic;
using AuthorTimeHunting.Commands;
using AuthorTimeHunting.Entities;
using AuthorTimeHunting.Gamemodes;
using AuthorTimeHunting.History;
using AuthorTimeHunting.Menu;
using AuthorTimeHunting.Service;
using AuthorTimeHunting.States.Ath;
using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.Util;
using Imui.Controls;
using Imui.Core;
using Imui.Style;
using UnityEngine;
using ZeepSDK.UI;
using Logger = AuthorTimeHunting.Util.Logger;

namespace AuthorTimeHunting.Start;

/// <summary>
///     The run a quit or a lost connection left behind, put in front of the player whenever the ATH Menu opens, in the
///     menu's place: resume it, stop it, or decide later, which leads on to the menu.
/// </summary>
public class ResumePrompt : IZeepGUIDrawer
{
	private const string _windowTitle = "ATH Resume";

	private const ImWindowFlag _windowFlags = ImWindowFlag.NoResizing | ImWindowFlag.NoMoving |
	                                          ImWindowFlag.NoTitleBar | ImWindowFlag.NoCloseButton;

	/// <summary>Heights in lines: the banner, a heading, the run's tiles, the level's strip, a row of rules, the buttons.</summary>
	private const float _bannerLines = 3.4f;

	private const float _headingLines = 0.9f;

	private const float _statLines = 2f;

	private const float _levelLines = 2.5f;

	private const float _ruleLines = 1.9f;

	private const float _buttonLines = 1.7f;

	private const float _captionLines = 1f;

	/// <summary>The room under each part, in lines.</summary>
	private const float _gapLines = 0.35f;

	/// <summary>The room over and under the middle and over the buttons, in lines.</summary>
	private const float _marginLines = 0.8f;

	private const float _footerLines = _marginLines + _buttonLines + _gapLines + _captionLines + _gapLines;

	/// <summary>The room at the left and right of every part of the card, as a share of its width.</summary>
	private const float _sideShare = 0.1f;

	/// <summary>How thick the card's edge and the line over the buttons are.</summary>
	private const float _lineWidth = 2f;

	/// <summary>How tall the card may get, as a share of the screen. Its lines shrink before it gets taller.</summary>
	private const float _maxHeightShare = 0.84f;

	private const float _pictureAspect = 16f / 9f;

	private const float _headingSize = 0.8f;

	private const string _brand = "AUTHOR TIME HUNTING";

	private const string _title = "Unfinished Hunt";

	private const string _runHeading = "YOUR HUNT SO FAR";

	private const string _rulesHeading = "ITS RULES";

	private const string _resumeCaption = "Hold to pick up where you left off.";
	private const string _stopCaption = "Hold to end the hunt. It stays in History, and its recap comes up.";
	private const string _trashCaption = "Hold to throw the hunt away: no History, no trophies, no stats.";
	private const string _laterCaption = "Asks again the next time you open the ATH Menu.";

	private const int _choices = 4;

	private const int _stats = 4;

	private const int _ruleColumns = 3;

	private readonly UiFadeIn _opening = new(0f);

	/// <summary>The popup just opened: Resume takes the focus.</summary>
	private bool _focus;

	private bool _mouseOverWindow;

	/// <summary>Whether the popup is up, or waits for the lobby to finish loading.</summary>
	private bool _offered;

	/// <summary>When the question came up, which the hop along its tiles counts from.</summary>
	private float _openedAt;

	/// <summary>A made-up run shown in place of the one left behind, or null. Its choices only close the popup.</summary>
	private RunSnapshot _preview;

	/// <summary>
	///     On screen. In a lobby the popup waits until the level has loaded: leaving a lobby that is still loading
	///     hangs the game on its loading screen.
	/// </summary>
	public bool Visible => _offered && !LobbyLoading;

	private static bool LobbyLoading => GameStateObserver.IsInOnlineLobby && !GameStateObserver.IsLevelReady;

	private static bool IsWanted => Plugin.Instance.Services.HasUnfinishedRun && Plugin.Instance.Services.Menu.Visible;

	public void Hide()
	{
		_offered = false;
	}

	/// <summary>Shows the popup, if a run is left behind.</summary>
	public void Offer()
	{
		if (!Plugin.Instance.Services.HasUnfinishedRun)
		{
			return;
		}

		_preview = null;
		Open();
	}

	public void OnZeepGUI(ImGui gui)
	{
		UiTheme.Read(gui);

		if (!Visible)
		{
			return;
		}

		if (_preview == null && !IsWanted)
		{
			_offered = false;
			return;
		}

		if (Input.GetKeyDown(KeyCode.Escape))
		{
			_offered = false;
			UiFocus.Reset();
			return;
		}

		try
		{
			Draw(gui);
		}
		catch (Exception e)
		{
			Logger.LogError($"ResumePrompt: Draw failed, closing it: {e.Message}\n{e.StackTrace}");
			_offered = false;
		}

		if (_offered)
		{
			return;
		}

		UiFocus.Reset();
	}

	/// <summary>Shows the popup for the made-up <paramref name="run" />, over the race.</summary>
	public void Preview(RunSnapshot run)
	{
		_preview = run;
		Open();
	}

	/// <summary>The ATH Menu's picture and hex grid; in a lobby a veil, so the race stays in view.</summary>
	private static void DrawBackdrop(ImGui gui, ImRect screen, ModServices services)
	{
		if (GameStateObserver.IsInOnlineLobby)
		{
			gui.Canvas.Rect(screen, Color.Style.Surface.Veil);
			UiScreen.Pattern(gui, screen, services.MenuPattern.Texture);
			return;
		}

		UiScreen.MenuBackdrop(gui, screen, services.MenuBackground.Texture, services.MenuPattern.Texture);
		UiScreen.Credit(gui, screen);
	}

	/// <summary>The mod's picture at the left, and beside it the mod's name, the title, and what was left when.</summary>
	private static void DrawBanner(ImGui gui, ImRect banner, RunSnapshot saved, ModServices services)
	{
		float pad = banner.H * 0.12f;
		float side = banner.H - pad * 2f;
		ImRect picture = new(banner.X, banner.Y + pad, side * _pictureAspect, side);
		ImRect words = new(picture.Right + pad * 2f, picture.Y, banner.Right - picture.Right - pad * 2f, side);
		ImRect brand = new(words.X, words.Y + words.H * 0.74f, words.W, words.H * 0.26f);
		ImRect title = new(words.X, words.Y + words.H * 0.28f, words.W, words.H * 0.46f);
		ImRect left = new(words.X, words.Y, words.W, words.H * 0.28f);
		string gamemode = services.Gamemodes.Resolve(saved.GamemodeId, saved.Settings)?.DisplayName ?? saved.GamemodeId;

		UiThumbnail.DrawCover(gui, picture, services.Thumbnail.Texture, side * 0.08f);
		UiText.Draw(gui, _brand, Color.Zeepkist.Medal.AuthorText, brand, brand.H * 0.85f, 0f);
		UiText.Draw(gui, _title, Color.Style.Text.Strong, title, title.H * 0.9f, 0f);
		UiText.Draw(
			gui,
			$"{gamemode} - left {saved.SavedAt:yyyy-MM-dd HH:mm}",
			Color.Style.Text.Default,
			left,
			left.H * 0.8f,
			0f
		);
	}

	/// <summary>The backs of the three parts, edge to edge: purple, gray, and black under a purple line.</summary>
	private static void DrawCard(ImGui gui, ImRect card, ImRect banner, ImRect footer)
	{
		float radius = UiMetrics.Gap(gui) * 0.6f;

		gui.Canvas.PushRectMask(card, radius);

		try
		{
			gui.Canvas.Rect(card, Color.Style.Surface.Button);
			UiTile.Back(gui, banner, Color.Zeepkist.Medal.AuthorText, UiTile.BannerTint, 0f);
			gui.Canvas.Rect(footer, Color.Style.Surface.Backdrop);
			gui.Canvas.Rect(new ImRect(footer.X, footer.Top - _lineWidth, footer.W, _lineWidth), Color.Zeepkist.Medal.AuthorText);
		}
		finally
		{
			gui.Canvas.PopRectMask();
		}

		gui.Canvas.RectOutline(card, Color.Zeepkist.Medal.AuthorText, _lineWidth, radius);
	}

	private static void DrawHeading(ImGui gui, ImRect row, string text)
	{
		UiText.Draw(gui, text, Color.Style.Text.Muted, row, row.H * _headingSize, 0f);
	}

	/// <summary>The level the run was left on: its picture, its name and its author. Nothing between two levels.</summary>
	private static void DrawLevel(ImGui gui, UiColumn column, LevelSnapshot level)
	{
		if (level == null)
		{
			return;
		}

		ImRect strip = column.Row(_levelLines);
		float pad = strip.H * 0.1f;
		float side = strip.H - pad * 2f;
		ImRect picture = new(strip.X + pad, strip.Y + pad, side * _pictureAspect, side);
		ImRect words = new(picture.Right + pad * 2f, picture.Y, strip.Right - picture.Right - pad * 4f, side);
		ImRect heading = new(words.X, words.Y + words.H * 0.72f, words.W, words.H * 0.28f);
		ImRect name = new(words.X, words.Y + words.H * 0.32f, words.W, words.H * 0.4f);
		ImRect author = new(words.X, words.Y, words.W, words.H * 0.32f);

		gui.Canvas.Rect(strip, Color.Style.Surface.Tile, strip.H * 0.12f);
		UiThumbnail.Draw(gui, picture, level.Uid, side * 0.08f);
		UiText.Draw(gui, "YOU LEFT OFF ON", Color.Style.Text.Muted, heading, heading.H * 0.85f, 0f);
		UiText.Draw(gui, level.Name, Color.Style.Text.LevelName, name, name.H * 0.85f, 0f);
		UiText.Draw(gui, "by " + level.Author, Color.Style.Text.AuthorName, author, author.H * 0.85f, 0f);
		column.Space(_gapLines);
	}

	private static float InfoLines(RunSnapshot saved, int rules)
	{
		float level = saved.Unfinished == null ? 0f : _levelLines + _gapLines;

		return _marginLines * 2f + _headingLines * 2f + _statLines + _gapLines + level +
		       RuleTiles.Rows(rules, _ruleColumns) * _ruleLines;
	}

	/// <summary>A part of the card without the room at its left and right, the same for all three.</summary>
	private static ImRect Inset(ImRect part)
	{
		float side = part.W * _sideShare;

		return new ImRect(part.X + side, part.Y, part.W - side * 2f, part.H);
	}

	/// <summary>The caption, when the pointer or the controller's focus is on the choice; null when not.</summary>
	private static string Pointed(ImGui gui, ImRect rect, string caption)
	{
		bool hovered = !UiFocus.Active && rect.Contains(gui.Input.MousePosition);

		return hovered || UiFocus.FocusedIn(rect) ? caption : null;
	}

	private void Choose(Action action)
	{
		_offered = false;

		if (_preview != null)
		{
			return;
		}

		action();
	}

	private void Draw(ImGui gui)
	{
		ImRect screen = UiScreen.Full(gui);
		ImStyleWindow previous = gui.Style.Window;

		gui.Style.Window.Box.BackColor = Color.clear;
		gui.Style.Window.Box.BorderThickness = 0f;
		gui.Style.Window.Box.BorderRadius = 0f;
		_opening.Begin(gui);

		try
		{
			DrawWindow(gui, screen);
		}
		finally
		{
			_opening.End(gui);
			gui.Style.Window = previous;
		}
	}

	/// <summary>
	///     The ways out on the left, and on the right Resume. All but Decide Later only act once held. Returns what the one pointed at
	///     does.
	/// </summary>
	private string DrawChoices(ImGui gui, ModServices services, ImRect row)
	{
		ImRect stop = UiWidgets.CardColumn(gui, row, 0, _choices);
		ImRect trash = UiWidgets.CardColumn(gui, row, 1, _choices);
		ImRect later = UiWidgets.CardColumn(gui, row, 2, _choices);
		ImRect resume = UiWidgets.CardColumn(gui, row, 3, _choices);
		string caption = Pointed(gui, stop, _stopCaption) ??
		                 Pointed(gui, trash, _trashCaption) ?? Pointed(gui, later, _laterCaption) ?? _resumeCaption;

		if (UiHold.Button(
			    gui,
			    stop,
			    "Hold End Hunt to end the hunt",
			    () => UiWidgets.IconButton(gui, stop, UiIcon.Stop, "End Hunt", Color.Style.Action.Stop)
		    ))
		{
			Choose(() => RunArchive.SaveAbandoned(services));
		}

		if (UiHold.Button(
			    gui,
			    trash,
			    "Hold Delete Hunt to throw the hunt away",
			    () => UiWidgets.IconButton(gui, trash, UiIcon.Trash, "Delete Hunt", Color.Style.Action.Off)
		    ))
		{
			Choose(() => RunArchive.Trash(services));
		}

		if (UiWidgets.IconButton(gui, later, UiIcon.Hourglass, "Decide Later", Color.Style.Action.Skip))
		{
			_offered = false;
		}

		Focus();

		if (UiHold.Button(
			    gui,
			    resume,
			    "Hold Resume Hunt to resume the hunt",
			    UiHold.StartSeconds,
			    () => UiWidgets.IconButton(gui, resume, UiIcon.Play, "Resume Hunt", Color.Style.Action.Resume)
		    ))
		{
			Choose(AthRequests.Resume);
		}

		return caption;
	}

	/// <summary>
	///     The ATH Menu's backdrop, and on it one card in three parts: the banner that says it is ATH, the run in the
	///     middle, and the choices on a black footer of their own.
	/// </summary>
	private void DrawContent(ImGui gui, ImRect screen)
	{
		if (UiFocus.Cancelled)
		{
			_offered = false;
			return;
		}

		ModServices services = Plugin.Instance.Services;
		RunSnapshot saved = _preview ?? services.Snapshots.Saved;
		List<ReportRow> rules = RuleRows.Shown(saved.Settings);
		float info = InfoLines(saved, rules.Count);
		float lines = _bannerLines + info + _footerLines;
		float line = Mathf.Min(gui.GetRowHeight(), screen.H * _maxHeightShare / lines);
		float width = UiScreen.Width(screen);
		float height = lines * line;
		ImRect card = new(screen.Center.x - width * 0.5f, screen.Center.y - height * 0.5f, width, height);
		UiColumn parts = new(card, line);
		ImRect banner = parts.Row(_bannerLines);
		ImRect middle = parts.Row(info);
		ImRect footer = parts.Row(_footerLines);

		DrawBackdrop(gui, screen, services);
		DrawCard(gui, card, banner, footer);
		DrawBanner(gui, Inset(banner), saved, services);
		DrawInfo(gui, new UiColumn(Inset(middle), line), saved, rules, services.Medals);
		DrawFooter(gui, new UiColumn(Inset(footer), line), services);
		ButtonHints.Draw(gui, screen, null, "Decide Later");
	}

	/// <summary>The choices, and under them what the one under the pointer or the focus does.</summary>
	private void DrawFooter(ImGui gui, UiColumn column, ModServices services)
	{
		column.Space(_marginLines);

		string caption = DrawChoices(gui, services, column.Row(_buttonLines));

		column.Space(_gapLines);
		UiText.Centre(gui, caption, Color.Style.Text.Default, column.Row(_captionLines), gui.Style.Layout.TextSize);
	}

	/// <summary>How the run stands, the level it was left on, and its rules.</summary>
	private void DrawInfo(ImGui gui, UiColumn column, RunSnapshot saved, List<ReportRow> rules, MedalArt medals)
	{
		column.Space(_marginLines);
		DrawHeading(gui, column.Row(_headingLines), _runHeading);
		DrawStats(gui, column.Row(_statLines), saved, medals);
		column.Space(_gapLines);
		DrawLevel(gui, column, saved.Unfinished);
		DrawHeading(gui, column.Row(_headingLines), _rulesHeading);
		RuleTiles.DrawAll(
			gui,
			column.Row(RuleTiles.Rows(rules.Count, _ruleColumns) * _ruleLines),
			rules,
			saved.Settings,
			_ruleColumns,
			_openedAt
		);
	}

	/// <summary>The clock, the levels, the medals and the lives or free skips left, each a tile in its color.</summary>
	private void DrawStats(ImGui gui, ImRect row, RunSnapshot saved, MedalArt medals)
	{
		RunSettings settings = saved.Settings;
		Color32 clock = Color.Style.Status.Positive;
		Color32 level = Color.Style.Text.LevelName;
		Color32 goal = MedalColours.Of(settings.Goal);
		Color32 free = Color.Style.Skip.Free;
		int levels = saved.Levels.Count + (saved.Unfinished == null ? 0 : 1);

		UiTile.Draw(
			gui,
			UiWidgets.Column(gui, row, 0, _stats),
			settings.Timed ? "Time left" : "Time played",
			TimeFormatter.FormatDuration((int)saved.ClockMs),
			clock,
			square => UiIcons.Draw(gui, square, UiIcon.Stopwatch, clock),
			0f
		);
		UiTile.Draw(
			gui,
			UiWidgets.Column(gui, row, 1, _stats),
			"Levels",
			UiNumbers.Text(levels),
			level,
			square => UiIcons.Draw(gui, square, UiIcon.Flag, level),
			0f
		);
		UiTile.Draw(
			gui,
			UiWidgets.Column(gui, row, 2, _stats),
			settings.GoalName,
			UiNumbers.Text(saved.TargetMedals),
			goal,
			square => UiWidgets.Medal(gui, square, medals.Of(settings.Goal), goal),
			UiMotion.Wave(_openedAt, 0)
		);

		if (settings.LifeCount > 0)
		{
			Color32 lives = Color.Style.Status.Bad;

			UiTile.Draw(
				gui,
				UiWidgets.Column(gui, row, 3, _stats),
				"Lives left",
				UiNumbers.Text(saved.LivesLeft),
				lives,
				square => UiIcons.Draw(gui, square, UiIcon.Heart, lives),
				0f
			);
			return;
		}

		UiTile.Draw(
			gui,
			UiWidgets.Column(gui, row, 3, _stats),
			"Free skips left",
			UiNumbers.Text(saved.FreeSkips),
			free,
			square => UiWidgets.Medal(gui, square, medals.Supercoin, free),
			0f
		);
	}

	private void DrawWindow(ImGui gui, ImRect screen)
	{
		bool open = true;

		if (!gui.BeginWindow(_windowTitle, ref open, ref _mouseOverWindow, screen, _windowFlags))
		{
			return;
		}

		UiFocus.Begin(gui);

		try
		{
			DrawContent(gui, screen);
		}
		finally
		{
			UiFocus.End(gui);
			gui.EndWindow();
		}
	}

	/// <summary>Puts the focus on Resume, the choice on the right, and plays the question's sound, once as it opens.</summary>
	private void Focus()
	{
		if (!_focus)
		{
			return;
		}

		_focus = false;
		UiFocus.FocusNext();
		Plugin.Instance.Services.Sounds.Question();
	}

	private void Open()
	{
		_offered = true;
		_focus = true;
		_openedAt = Time.unscaledTime;
		_opening.Restart();
		UiFocus.Reset();
	}
}
