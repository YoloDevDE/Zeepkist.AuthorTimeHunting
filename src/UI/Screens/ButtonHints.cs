using System.Collections.Generic;
using System.Linq;
using AuthorTimeHunting.UI.Hud;
using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.Util;
using Imui.Controls;
using Imui.Core;
using Rewired;
using UnityEngine;

namespace AuthorTimeHunting.UI.Screens;

/// <summary>
///     What the buttons do right now, as a console game shows it at the bottom of a menu: the button or key as a
///     picture and its word, for the controller or the keyboard and mouse, whichever was used last.
/// </summary>
public static class ButtonHints
{
	private const float _rows = 1.4f;

	/// <summary>The pictures have a little air around them, so they are drawn a touch taller than the row.</summary>
	private const float _iconScale = 1.15f;

	/// <summary>The room the bar takes at the bottom of the screen, with the margin under it.</summary>
	public static float Height(ImGui gui)
	{
		return gui.GetRowHeight() * _rows + UiMetrics.Margin(gui) * 2f;
	}

	/// <summary>
	///     The hints for the menu as it stands: the recap open over it, its first page or a page under it, and
	///     whether the focus sits on a value that left and right change.
	/// </summary>
	public static void Draw(ImGui gui, ImRect screen, bool recap, bool root)
	{
		PromptArt art = Plugin.Instance.Services.Prompts;
		List<(Texture2D Icon, string Word)> hints = Controller() ? Pad(art, recap, root) : Keyboard(art, recap, root);
		float size = gui.Style.Layout.TextSize * 0.9f;
		float margin = UiMetrics.Margin(gui);
		float height = gui.GetRowHeight() * _rows;
		float gap = height;
		float width = hints.Sum(hint => HintWidth(gui, height, hint.Word, size)) + gap * (hints.Count - 1);
		ImRect bar = new(screen.X + (screen.W - width) * 0.5f, screen.Y + margin, width, height);
		float x = bar.X;

		gui.Canvas.Rect(bar.WithPadding(-margin * 0.5f), Color.Style.Surface.Panel, height * 0.3f);

		foreach ((Texture2D icon, string word) in hints)
		{
			x = Hint(gui, bar, x, icon, word, size) + gap;
		}
	}

	private static bool Controller()
	{
		return ReInput.isReady && ReInput.controllers.GetLastActiveControllerType() == ControllerType.Joystick;
	}

	private static List<(Texture2D Icon, string Word)> Pad(PromptArt art, bool recap, bool root)
	{
		if (recap)
		{
			return [(art.B, "Close")];
		}

		List<(Texture2D Icon, string Word)> hints = [(art.A, "Select")];

		if (UiFocus.OnValue)
		{
			hints.Add((art.Dpad, "Change"));
		}

		hints.Add((art.B, root ? "Close" : "Back"));

		return hints;
	}

	private static List<(Texture2D Icon, string Word)> Keyboard(PromptArt art, bool recap, bool root)
	{
		if (recap)
		{
			return [(art.Backspace, "Close Recap"), (art.Escape, "Close Menu")];
		}

		List<(Texture2D Icon, string Word)> hints = [(art.Click, "Select")];

		if (UiFocus.OnValue)
		{
			hints.Add((art.Arrows, "Change"));
		}

		if (!root)
		{
			hints.Add((art.Backspace, "Back"));
		}

		hints.Add((art.Escape, "Close"));

		return hints;
	}

	/// <returns>Where the hint ends on the right.</returns>
	private static float Hint(ImGui gui, ImRect bar, float x, Texture2D icon, string word, float size)
	{
		float side = bar.H * _iconScale;
		ImRect picture = new(x, bar.Y + (bar.H - side) * 0.5f, side, side);
		float wordLeft = x + side + gui.Style.Layout.InnerSpacing;
		float wordWidth = UiText.Width(gui, word, size);

		DrawIcon(gui, picture, icon);
		UiText.Draw(gui, word, Color.Style.Text.Default, new ImRect(wordLeft, bar.Y, wordWidth, bar.H), size, 0f);

		return wordLeft + wordWidth;
	}

	/// <summary>Nothing while the picture has not loaded; the word still says it.</summary>
	private static void DrawIcon(ImGui gui, ImRect rect, Texture2D icon)
	{
		if (icon == null)
		{
			return;
		}

		gui.Image(icon, rect);
	}

	private static float HintWidth(ImGui gui, float height, string word, float size)
	{
		return height * _iconScale + gui.Style.Layout.InnerSpacing + UiText.Width(gui, word, size);
	}
}
