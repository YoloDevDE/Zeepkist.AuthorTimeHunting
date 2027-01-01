using System;
using AuthorTimeHunting.Enums;
using AuthorTimeHunting.Service;
using AuthorTimeHunting.Trophies;
using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.Util;
using Imui.Controls;
using Imui.Core;
using Imui.Style;
using UnityEngine;
using ZeepSDK.UI;
using Logger = AuthorTimeHunting.Util.Logger;

namespace AuthorTimeHunting.Menu;

/// <summary>
///     The window that welcomes every player to 3.0 in the main menu the first time it starts, with Epic's shimmer
///     behind it for a moment: what is new, and thank you.
/// </summary>
public class OverhaulWindow : IZeepGUIDrawer
{
	private const string _windowTitle = "ATH Overhaul";

	private const string _headline = "ATH OVERHAUL";

	private const ImWindowFlag _windowFlags = ImWindowFlag.NoCloseButton | ImWindowFlag.NoResizing
	                                                                     | ImWindowFlag.NoMoving;

	private const float _widthFraction = 0.42f;
	private const float _minWidth = 620f;
	private const float _maxWidth = 860f;

	/// <summary>How tall the window may get before its text scrolls, as a share of the screen.</summary>
	private const float _maxHeightShare = 0.9f;

	private const float _fallbackRows = 30f;

	private const float _headlineRows = 2.2f;

	private const float _headlineSize = 2.2f;

	/// <summary>The window's text a step smaller than the theme's, and how much of its width the picture takes.</summary>
	private const float _textScale = 0.9f;

	private const float _pictureShare = 0.75f;

	private const string _greetings = "Greetings,";

	/// <summary>Who signs the welcome, in their own color and a little bigger than the text.</summary>
	private const string _author = "Hi Im Yolo";

	private const float _authorSize = 1.3f;

	/// <summary>How long the main menu stands before the window comes, so the game has settled first.</summary>
	private const float _settleSeconds = 1.5f;

	/// <summary>How long Epic's shimmer plays behind the window as it comes, and how long it takes to fade in and out.</summary>
	private const float _shimmerSeconds = 3f;

	private const float _shimmerFadeSeconds = 0.6f;

	private const string _intro = "After a long time without an update, here it is: ATH, rebuilt from scratch.";

	private const string _whatsNew = "ATH used to be a few messages in the chat. Now it has its own menu, its own HUD, "
	                                 + "trophies, a history of every hunt, multiplayer hunts and a lot more. It "
	                                 + "finally feels like a real gamemode.";

	private const string _freshStart = "Everyone starts from zero with this version, me included.";

	private const string _oldProgress = "Your old History, trophies and settings are not gone: they were moved into "
	                                    + "the pre-3.0 folder next to ATH's files in Zeepkist's Mods folder.";

	private const string _tip = "Tip: the HUD Editor, in the ATH menu above Settings, sets the HUD up the way you like it.";

	private const string _thanks = "Thank you to everyone who played ATH, tested the betas and reported bugs. Thank "
	                               + "you for your patience and your support. Have fun hunting!";

	/// <summary>Hi Im Yolo's own color, #00f8ad.</summary>
	private static readonly Color32 _authorColor = new(0, 248, 173, 255);

	private readonly AthImage _thumbnail;

	/// <summary>Whether Epic's sound has played for the window.</summary>
	private bool _announced;

	private float _contentHeight;

	/// <summary>When the main menu was entered, in real seconds; infinity while the game is anywhere else.</summary>
	private float _menuAt = float.PositiveInfinity;

	private bool _mouseOverWindow;

	/// <summary>The welcome has not been closed yet, on this start or an earlier one.</summary>
	private bool _pending;

	/// <summary>Whether the welcome is only looked at, wherever the game is.</summary>
	private bool _previews;

	public OverhaulWindow(AthImage thumbnail)
	{
		_thumbnail = thumbnail;
		_pending = !Plugin.Instance.MyConfig.OverhaulWelcomeShown.Value;
	}

	/// <summary>Up only in the main menu, once it has stood a moment.</summary>
	public bool Visible => _pending && Since >= 0f;

	/// <summary>How long the window has been up, negative before it comes.</summary>
	private float Since => Time.unscaledTime - _menuAt - _settleSeconds;

	public void OnZeepGUI(ImGui gui)
	{
		UiTheme.Read(gui);
		FollowMenu();

		if (!Visible)
		{
			return;
		}

		if (Input.GetKeyDown(KeyCode.Escape))
		{
			Close();
			return;
		}

		Announce();

		try
		{
			DrawShimmer(gui, Since);
			Draw(gui);
		}
		catch (Exception e)
		{
			Logger.LogError($"OverhaulWindow: Draw failed, closing it: {e.Message}\n{e.StackTrace}");
			Close();
		}
	}

	/// <summary>Plays the welcome again, from its start.</summary>
	public void Preview()
	{
		_previews = true;
		_pending = true;
		_announced = false;
		_menuAt = Time.unscaledTime - _settleSeconds;
	}

	public void Close()
	{
		_previews = false;
		_pending = false;
		Plugin.Instance.MyConfig.OverhaulWelcomeShown.Value = true;
	}

	/// <summary>The time in the main menu starts when the game gets there and stops when it leaves.</summary>
	private void FollowMenu()
	{
		if (_previews)
		{
			return;
		}

		if (GameStateObserver.Location != GameLocation.MainMenu)
		{
			_menuAt = float.PositiveInfinity;
			return;
		}

		_menuAt = Mathf.Min(_menuAt, Time.unscaledTime);
	}

	/// <summary>Epic's sound as the window comes, once.</summary>
	private void Announce()
	{
		if (_announced)
		{
			return;
		}

		_announced = true;
		Plugin.Instance.Services.Sounds.EpicReveal();
	}

	/// <summary>Epic's shimmer on the screen behind the window, fading in as it comes and out a moment later.</summary>
	private static void DrawShimmer(ImGui gui, float since)
	{
		if (since >= _shimmerSeconds)
		{
			return;
		}

		float fadeIn = Mathf.Clamp01(since / _shimmerFadeSeconds);
		float fadeOut = Mathf.Clamp01((_shimmerSeconds - since) / _shimmerFadeSeconds);

		TrophyReveal.DrawShimmer(gui, UiScreen.Full(gui), since, UiMotion.Ease(Mathf.Min(fadeIn, fadeOut)));
	}

	private void Draw(ImGui gui)
	{
		ImRect screen = gui.Canvas.SafeScreenRect;
		float width = UiMetrics.Width(gui, _widthFraction, _minWidth, _maxWidth);
		float height = Mathf.Min(UiMetrics.WindowHeight(gui, _contentHeight, _fallbackRows),
			screen.H * _maxHeightShare);
		ImRect rect = new(screen.X + (screen.W - width) * 0.5f, screen.Bottom + (screen.H - height) * 0.5f, width,
			height);
		bool open = true;
		ImStyleWindow style = UiWindow.Translucent(gui);
		bool began = gui.BeginWindow(_windowTitle, ref open, ref _mouseOverWindow, rect, _windowFlags);

		gui.Style.Window = style;

		if (!began)
		{
			return;
		}

		ImStyleLayout layout = UiScale.Push(gui, 1f, _textScale);

		try
		{
			DrawContent(gui);
			_contentHeight = UiMetrics.ContentHeight(gui);
		}
		finally
		{
			gui.Style.Layout = layout;
			gui.EndWindow();
		}
	}

	/// <summary>The picture, the headline, what is new, the fresh start, thank you, greetings, the buttons.</summary>
	private void DrawContent(ImGui gui)
	{
		DrawPicture(gui);
		UiText.Draw(gui, _headline, Color.Zeepkist.Medal.AuthorText, UiMetrics.Row(gui, _headlineRows),
			gui.Style.Layout.TextSize * _headlineSize, 0.5f);
		UiText.Paragraph(gui, _intro, Color.Style.Text.Strong);
		gui.AddSpacing();
		UiText.Paragraph(gui, _whatsNew, Color.Style.Text.Default);
		gui.AddSpacing();
		UiText.Paragraph(gui, _freshStart, Color.Style.Text.Default);
		UiText.Paragraph(gui, ProgressArchive.HasOldProgress ? _oldProgress : "", Color.Style.Text.Muted);
		gui.AddSpacing();
		UiText.Paragraph(gui, _tip, Color.Style.Text.Muted);
		gui.AddSpacing();
		UiText.Paragraph(gui, _thanks, Color.Style.Text.Strong);
		gui.AddSpacing();
		UiText.Paragraph(gui, _greetings, Color.Style.Text.Default);
		UiText.Draw(gui, _author, _authorColor, UiMetrics.Row(gui, _authorSize), gui.Style.Layout.TextSize * _authorSize,
			0f);
		gui.AddSpacing();
		DrawButtons(gui);
	}

	/// <summary>The picture in the middle of the window, as tall as its own shape makes it.</summary>
	private void DrawPicture(ImGui gui)
	{
		Texture2D picture = _thumbnail.Texture;

		if (picture == null || picture.width == 0)
		{
			return;
		}

		float width = gui.GetLayoutWidth() * _pictureShare;
		ImRect row = UiMetrics.CardRow(gui, width * picture.height / picture.width);

		gui.Image(picture, new ImRect(row.Center.x - width * 0.5f, row.Y, width, row.H), true);
	}

	private void DrawButtons(ImGui gui)
	{
		ImRect row = UiMetrics.ButtonRow(gui);

		if (UiWidgets.IconButton(gui, UiWidgets.Column(gui, row, 0, 2), UiIcon.Play, "Open ATH Menu",
			    Color.Style.Action.Resume))
		{
			Close();
			Plugin.Instance.Services.Menu.ShowPlay();
			return;
		}

		if (!UiWidgets.IconButton(gui, UiWidgets.Column(gui, row, 1, 2), UiIcon.Check, "Let's Go",
			    Color.Style.Action.Skip))
		{
			return;
		}

		Close();
	}
}
