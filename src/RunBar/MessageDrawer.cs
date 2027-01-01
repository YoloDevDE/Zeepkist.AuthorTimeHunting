using AuthorTimeHunting.UI.Toolkit;
using Imui.Controls;
using Imui.Core;
using UnityEngine;

namespace AuthorTimeHunting.RunBar;

/// <summary>
///     A drawer that slides out of the Hunt Bar with a line in segments on it: <see cref="RunMessage" /> between the
///     clock and the Hunt Controls, and <see cref="VoteMessage" /> under the Skip button.
/// </summary>
public static class MessageDrawer
{
	/// <summary>How tall the drawer is, and the room on each side of its message, in rows.</summary>
	private const float _heightRows = 1.1f;

	private const float _padRows = 0.7f;

	/// <summary>How small a message in segments may get to fit; a longer one is written in the font.</summary>
	private const float _smallestSegments = 0.6f;

	/// <summary>How big the font is for a message as tall as one in segments.</summary>
	private const float _fontSize = 1.3f;

	/// <summary>How far the second copy of a name in the font is moved to make it bold, in heights of the font.</summary>
	private const float _boldShift = 0.05f;

	/// <summary>How tall it is with <paramref name="slid" /> of it out, 0 while it is in.</summary>
	public static float Height(ImGui gui, float slid)
	{
		return gui.GetRowHeight() * _heightRows * slid;
	}

	/// <summary>As wide as its <paramref name="text" /> and the room around it, never wider than <paramref name="most" />.</summary>
	public static float Width(ImGui gui, string text, float most)
	{
		float letters = UiSegmentLetters.Width(text, Digits(gui));

		return Mathf.Min(most, letters + gui.GetRowHeight() * _padRows * 2f);
	}

	/// <summary>The <see cref="RunMessage" />, with the player's name in it bold and in their chat color.</summary>
	public static void DrawRunMessage(ImGui gui, ImRect shown, bool up)
	{
		Draw(gui, shown, RunMessage.Line, RunMessage.LineColour, up, RunMessage.LineName, RunMessage.LineNameColour);
	}

	public static void Draw(ImGui gui, ImRect shown, string text, Color32 colour, bool up)
	{
		Draw(gui, shown, text, colour, up, "", colour);
	}

	/// <summary>
	///     The <paramref name="text" /> at the drawer's outer end, so it slides out with it: down, or <paramref name="up" /> at the
	///     bottom of the screen. Only as much of it shows as <paramref name="shown" /> has room for.
	/// </summary>
	private static void Draw(ImGui gui, ImRect shown, string text, Color32 colour, bool up, string name, Color32 nameColour)
	{
		if (shown.H <= 0f)
		{
			return;
		}

		float height = gui.GetRowHeight() * _heightRows;
		float pad = gui.GetRowHeight() * _padRows;

		gui.Canvas.PushClipRect(shown);

		try
		{
			DrawLine(gui, new ImRect(shown.X + pad, up ? shown.Top - height : shown.Y, shown.W - pad * 2f, height), text,
				UiTheme.Readable(colour), name, UiTheme.Readable(nameColour));
		}
		finally
		{
			gui.Canvas.PopClipRect();
		}
	}

	/// <summary>
	///     In segments like the clock's, or in the font if it has other characters, like a player's name can, or is so
	///     long that segments would get too small to read.
	/// </summary>
	private static void DrawLine(ImGui gui, ImRect rect, string text, Color32 colour, string name, Color32 nameColour)
	{
		float digits = Digits(gui);
		float fit = Mathf.Min(1f, rect.W / Mathf.Max(1f, UiSegmentLetters.Width(text, digits)));

		if (fit < _smallestSegments || !UiSegmentLetters.CanWrite(text))
		{
			DrawInFont(gui, rect, text, colour, name, nameColour);
			return;
		}

		UiSegmentLetters.Draw(gui, rect, text, colour, digits * fit, name.Length, nameColour);
	}

	private static void DrawInFont(ImGui gui, ImRect rect, string text, Color32 colour, string name, Color32 nameColour)
	{
		float size = UiText.Fit(gui, text, Digits(gui) * _fontSize, rect.W);
		float x = rect.Center.x - UiText.Width(gui, text, size) * 0.5f;

		UiText.Run(gui, name, nameColour, rect, x - size * _boldShift, size);
		x = UiText.Run(gui, name, nameColour, rect, x, size);
		UiText.Run(gui, text.Substring(name.Length), colour, rect, x, size);
	}

	private static float Digits(ImGui gui)
	{
		return gui.GetRowHeight() * RunBarBand.DigitRows;
	}
}
