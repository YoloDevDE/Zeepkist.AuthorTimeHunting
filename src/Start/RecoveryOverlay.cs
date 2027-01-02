using System;
using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.Util;
using Imui.Core;
using UnityEngine;
using ZeepSDK.UI;
using Logger = AuthorTimeHunting.Util.Logger;

namespace AuthorTimeHunting.Start;

/// <summary>
///     Covers the wrong level while the hunt gets back on track: when the lobby loaded something other than the
///     level the playlist asked for - the lobby's own Level A-05, say - and ATH draws a replacement. Painted on the
///     canvas, not a window, so it takes no clicks; drawn at <see cref="UiScreen.Order" />.
/// </summary>
public class RecoveryOverlay : IZeepGUIDrawer
{
	private const string _title = "AUTHOR TIME HUNTING";

	private const string _wrongLevel = "WRONG LEVEL";

	private const string _replacing = "Drawing a replacement";

	/// <summary>The longest the cover stays up. Past that, whatever happened, the game is better seen than hidden.</summary>
	private const float _maxSeconds = 45f;

	private const float _lineHeight = 1.8f;

	private const float _titleSize = 1.6f;

	private const float _badgeSize = 1.1f;

	private static readonly string _spacedTitle = UiScreen.Spaced(_title);

	private readonly AthImage _background;

	private readonly UiFadeIn _fade = new(0f);

	private string _detail = "";

	private float _hideAt;

	public RecoveryOverlay(AthImage background)
	{
		_background = background;
	}

	public bool Visible { get; private set; }

	public void Hide()
	{
		Visible = false;
	}

	public void OnZeepGUI(ImGui gui)
	{
		UiTheme.Read(gui);

		if (!Visible)
		{
			return;
		}

		if (Time.unscaledTime > _hideAt || UiEscape.Pressed(gui))
		{
			Hide();
			return;
		}

		try
		{
			Draw(gui);
		}
		catch (Exception e)
		{
			Logger.LogError($"RecoveryOverlay: Draw failed, hiding it: {e.Message}\n{e.StackTrace}");
			Hide();
		}
	}

	/// <summary>Puts the cover up, saying which level did not load and how many tries this is.</summary>
	public void Show(string expected, int attempt)
	{
		_detail = attempt > 1 ? $"'{expected}' did not load - attempt {attempt}" : $"'{expected}' did not load";
		_hideAt = Time.unscaledTime + _maxSeconds;

		if (Visible)
		{
			return;
		}

		_fade.Restart();
		Visible = true;
	}

	/// <summary>One to three dots, a new one every half second, so the screen is seen to be busy.</summary>
	private static string Dots()
	{
		return new string('.', (int)(Time.unscaledTime * 2f) % 3 + 1);
	}

	/// <summary>An orange pill with the warning sign and the words, in the middle of the row.</summary>
	private static void DrawBadge(ImGui gui, ImRect row, float size)
	{
		float height = row.H;
		float icon = height * 0.6f;
		float width = icon + UiText.Width(gui, _wrongLevel, size) + height * 1.2f;
		ImRect pill = new(row.X + (row.W - width) * 0.5f, row.Y, width, height);

		gui.Canvas.Rect(pill, Color.Style.Action.Broken, height * 0.5f);
		UiIcons.Draw(
			gui,
			new ImRect(pill.X + height * 0.4f, pill.Y + (height - icon) * 0.5f, icon, icon),
			UiIcon.Warning,
			Color.Style.Surface.White
		);
		UiText.Draw(
			gui,
			_wrongLevel,
			Color.Style.Surface.White,
			new ImRect(pill.X + height * 0.4f + icon, pill.Y, width - height * 0.4f - icon, height),
			size,
			0.5f
		);
	}

	private void Draw(ImGui gui)
	{
		gui.Canvas.PushOrder(UiScreen.Order);
		_fade.Begin(gui);

		try
		{
			Paint(gui);
		}
		finally
		{
			_fade.End(gui);
			gui.Canvas.PopOrder();
		}
	}

	/// <summary>The mod's picture, its title, an orange badge saying what went wrong, and what happens about it.</summary>
	private void Paint(ImGui gui)
	{
		ImRect screen = UiScreen.Full(gui);
		float text = gui.Style.Layout.TextSize;
		float line = text * _lineHeight;
		float top = screen.Y + screen.H * 0.5f + line * 2f;

		UiScreen.Picture(gui, screen, _background.Texture);
		UiScreen.Credit(gui, screen);

		UiColumn column = new(new ImRect(screen.X, screen.Y, screen.W, top - screen.Y), line);

		UiText.Centre(gui, _spacedTitle, Color.Zeepkist.Medal.AuthorText, column.Row(_titleSize), text * _titleSize);
		column.Space(0.6f);
		DrawBadge(gui, column.Row(_badgeSize), text * _badgeSize);
		column.Space(0.6f);
		UiText.Centre(gui, _detail, Color.Style.Text.Strong, column.Row(1f), text);
		UiText.Centre(gui, _replacing + Dots(), UiText.Muted(gui), column.Row(1f), text);
	}
}
