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

	/// <summary>
	///     The <paramref name="text" /> at the drawer's outer end, so it slides out with it: down, or <paramref name="up" /> at the
	///     bottom of the screen. Only as much of it shows as <paramref name="shown" /> has room for.
	/// </summary>
	public static void Draw(ImGui gui, ImRect shown, string text, Color32 colour, bool up)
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
				UiTheme.Readable(colour));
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
	private static void DrawLine(ImGui gui, ImRect rect, string text, Color32 colour)
	{
		float digits = Digits(gui);
		float fit = Mathf.Min(1f, rect.W / Mathf.Max(1f, UiSegmentLetters.Width(text, digits)));

		if (fit < _smallestSegments || !UiSegmentLetters.CanWrite(text))
		{
			UiText.Centre(gui, text, colour, rect, digits * _fontSize);
			return;
		}

		UiSegmentLetters.Draw(gui, rect, text, colour, digits * fit);
	}

	private static float Digits(ImGui gui)
	{
		return gui.GetRowHeight() * RunBarBand.DigitRows;
	}
}
