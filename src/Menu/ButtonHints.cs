using System;
using System.Collections.Generic;
using System.Linq;
using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.Util;
using Imui.Controls;
using Imui.Core;
using UnityEngine;

namespace AuthorTimeHunting.Menu;

/// <summary>
///     What the buttons do right now, as a console game shows it at the bottom of a screen: the buttons or keys as
///     pictures and their word, for the controller or the keyboard and mouse, whichever was used last.
/// </summary>
public static class ButtonHints
{
	private const float _rows = 1.4f;

	/// <summary>The pictures have a little air around them, so they are drawn a touch taller than the row.</summary>
	private const float _iconScale = 1.15f;

	/// <summary>What stands between two pictures that do the same thing.</summary>
	private const string _or = "/";

	/// <summary>The room the bar takes at the bottom of the screen, with the margin under it.</summary>
	public static float Height(ImGui gui)
	{
		return gui.GetRowHeight() * _rows + UiMetrics.Margin(gui) * 2f;
	}

	/// <summary>
	///     The hints for the screen as it stands: Navigate once there is more than one button, Scroll while the page
	///     holds more than it shows, every hotkey a widget listens to (see <see cref="UiFocus.Listen" />), Select once
	///     there is a button, or what to hold on one that has to be held, Change while the focus sits on a value.
	///     <paramref name="back" /> is the word for B and Backspace, null where there is no way back;
	///     <paramref name="close" /> the word for Escape, and for B where there is no way back, null where nothing
	///     closes. Call inside the window, after its buttons. Drawn over the whole screen, so a small window can show
	///     it too.
	/// </summary>
	public static void Draw(ImGui gui, ImRect screen, string back, string close)
	{
		PromptArt art = Plugin.Instance.Services.Prompts;
		bool scrolls = UiScroll.CanScroll(gui);
		List<(Texture2D[] Icons, string Word)> hints =
			UiFocus.PadInUse ? Pad(art, scrolls, back, close) : Keyboard(art, scrolls, back, close);

		if (hints.Count == 0)
		{
			return;
		}

		DrawOverScreen(gui, screen, hints);
	}

	/// <summary>The bar at the bottom of the screen, also from inside a small window.</summary>
	private static void DrawOverScreen(ImGui gui, ImRect screen, List<(Texture2D[] Icons, string Word)> hints)
	{
		gui.Canvas.PushNoClipRect();
		gui.Canvas.PushNoRectMask();

		try
		{
			DrawBar(gui, screen, hints);
		}
		finally
		{
			gui.Canvas.PopRectMask();
			gui.Canvas.PopClipRect();
		}
	}

	/// <summary>
	///     The hints of a window that only the mouse uses: a press, or what to hold on the button under the pointer, and
	///     <paramref name="more" />. Call it inside the window, after its buttons.
	/// </summary>
	public static void DrawMouse(ImGui gui, params (Texture2D Icon, string Word)[] more)
	{
		List<(Texture2D[] Icons, string Word)> hints = [([Plugin.Instance.Services.Prompts.Click], Press())];

		hints.AddRange(more.Select(hint => ((Texture2D[])[hint.Icon], hint.Word)));
		DrawOverScreen(gui, UiScreen.Full(gui), hints);
	}

	/// <summary>
	///     Only the scroll hint, for a list painted outside any window, where no focus or hotkey of a window applies:
	///     the right stick or the mouse wheel, whichever was used last.
	/// </summary>
	public static void DrawScroll(ImGui gui, ImRect screen)
	{
		PromptArt art = Plugin.Instance.Services.Prompts;
		Texture2D icon = UiFocus.PadInUse ? art.RightStick : art.Wheel;

		DrawBar(gui, screen, [([icon], "Scroll")]);
	}

	private static void DrawBar(ImGui gui, ImRect screen, List<(Texture2D[] Icons, string Word)> hints)
	{
		float size = gui.Style.Layout.TextSize * 0.9f;
		float margin = UiMetrics.Margin(gui);
		float height = gui.GetRowHeight() * _rows;
		float gap = height;
		float width = hints.Sum(hint => HintWidth(gui, height, hint.Icons.Length, hint.Word, size)) +
		              gap * (hints.Count - 1);
		ImRect bar = new(screen.X + (screen.W - width) * 0.5f, screen.Y + margin, width, height);
		float x = bar.X;

		gui.Canvas.Rect(bar.WithPadding(-margin * 0.5f), Color.Style.Surface.Panel, height * 0.3f);

		foreach ((Texture2D[] icons, string word) in hints)
		{
			x = Hint(gui, bar, x, icons, word, size) + gap;
		}
	}

	private static List<(Texture2D[] Icons, string Word)> Pad(PromptArt art, bool scrolls, string back, string close)
	{
		List<(Texture2D[] Icons, string Word)> hints = [];

		if (UiFocus.Choices > 1)
		{
			hints.Add(([art.LeftStick, art.DpadAll], "Navigate"));
		}

		if (scrolls)
		{
			hints.Add(([art.RightStick], "Scroll"));
		}

		AddHotkeys(hints, key => PadKeys(art, key));

		if (UiFocus.Choices > 0)
		{
			hints.Add(([art.A], Press()));
		}

		if (UiFocus.OnValue)
		{
			hints.Add(([art.Dpad], "Change"));
		}

		string cancel = Cancel(back, close);

		if (cancel != null)
		{
			hints.Add(([art.B], cancel));
		}

		return hints;
	}

	/// <summary>What a press does on the widget under the pointer or the focus.</summary>
	private static string Press()
	{
		return UiHold.Pointed ?? "Select";
	}

	/// <summary>What B does: it lets go of what A holds before it goes back.</summary>
	private static string Cancel(string back, string close)
	{
		if (UiPadList.IsOpen)
		{
			return "Close List";
		}

		return UiFocus.Holding ? "Done" : back ?? close;
	}

	private static List<(Texture2D[] Icons, string Word)> Keyboard(PromptArt art, bool scrolls, string back,
		string close)
	{
		List<(Texture2D[] Icons, string Word)> hints = [];

		if (UiFocus.Choices > 0)
		{
			hints.Add(([art.Click], Press()));
		}

		if (scrolls)
		{
			hints.Add(([art.Wheel], "Scroll"));
		}

		AddHotkeys(hints, key => KeyboardKeys(art, key));

		if (UiFocus.OnValue)
		{
			hints.Add(([art.Arrows], "Change"));
		}

		if (back != null && back == close)
		{
			hints.Add(([art.Escape, art.Backspace], back));
			return hints;
		}

		if (back != null)
		{
			hints.Add(([art.Backspace], back));
		}

		if (close != null)
		{
			hints.Add(([art.Escape], close));
		}

		return hints;
	}

	/// <summary>The hotkeys the screen's widgets listen to, each with its buttons or keys.</summary>
	private static void AddHotkeys(List<(Texture2D[] Icons, string Word)> hints, Func<UiHotkey, Texture2D[]> keys)
	{
		foreach ((UiHotkey key, string word) in UiFocus.Hotkeys)
		{
			hints.Add((keys(key), word));
		}
	}

	private static Texture2D[] PadKeys(PromptArt art, UiHotkey key)
	{
		return key switch
		{
			UiHotkey.Shoulders => [art.LeftBumper, art.RightBumper],
			UiHotkey.Y or UiHotkey.Edit => [art.Y],
			_ => []
		};
	}

	private static Texture2D[] KeyboardKeys(PromptArt art, UiHotkey key)
	{
		return key switch
		{
			UiHotkey.Shoulders => [art.KeyQ, art.KeyE],
			UiHotkey.Edit => [art.RightClick],
			_ => []
		};
	}

	/// <returns>Where the hint ends on the right.</returns>
	private static float Hint(ImGui gui, ImRect bar, float x, Texture2D[] icons, string word, float size)
	{
		float side = bar.H * _iconScale;
		float slash = UiText.Width(gui, _or, size);
		float left = x;

		for (int i = 0; i < icons.Length; i++)
		{
			left = DrawOr(gui, bar, left, i, slash, size);
			DrawIcon(gui, new ImRect(left, bar.Y + (bar.H - side) * 0.5f, side, side), icons[i]);
			left += side;
		}

		float wordLeft = left + gui.Style.Layout.InnerSpacing;
		float wordWidth = UiText.Width(gui, word, size);

		UiText.Draw(gui, word, Color.Style.Text.Default, new ImRect(wordLeft, bar.Y, wordWidth, bar.H), size, 0f);

		return wordLeft + wordWidth;
	}

	/// <summary>The slash before every picture but the first. Returns where the next picture starts.</summary>
	private static float DrawOr(ImGui gui, ImRect bar, float x, int index, float width, float size)
	{
		if (index == 0)
		{
			return x;
		}

		UiText.Draw(gui, _or, Color.Style.Text.Muted, new ImRect(x, bar.Y, width, bar.H), size, 0.5f);

		return x + width;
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

	private static float HintWidth(ImGui gui, float height, int icons, string word, float size)
	{
		float pictures = height * _iconScale * icons + UiText.Width(gui, _or, size) * (icons - 1);

		return pictures + gui.Style.Layout.InnerSpacing + UiText.Width(gui, word, size);
	}
}
