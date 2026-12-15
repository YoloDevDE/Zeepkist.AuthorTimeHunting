using AuthorTimeHunting.Util;
using Imui.Core;
using UnityEngine;

namespace AuthorTimeHunting.UI.Toolkit;

/// <summary>
///     A number rolling over like a slot machine, the way the attempt number does at the start: the old one is
///     pushed up and out and goes grey, the new one rises into its place from below.
/// </summary>
public static class UiRoll
{
	/// <summary>
	///     <paramref name="before" /> at a roll of 0, <paramref name="count" /> at 1, both left-aligned in
	///     <paramref name="rect" />. A number that did not change just stands.
	/// </summary>
	public static void Draw(ImGui gui, ImRect rect, int before, int count, float roll, Color32 colour, float size)
	{
		if (before == count || roll >= 1f)
		{
			UiText.Draw(gui, UiNumbers.Text(count), colour, rect, size, 0f);

			return;
		}

		float eased = UiMotion.Ease(roll);
		Color32 leaving = Color32.Lerp(colour, Color.Style.Text.Muted, eased);

		gui.Canvas.PushClipRect(rect);

		try
		{
			UiText.Draw(gui, UiNumbers.Text(before), Faded(leaving, 1f - eased), Shifted(rect, eased), size, 0f);
			UiText.Draw(gui, UiNumbers.Text(count), Faded(colour, eased), Shifted(rect, eased - 1f), size, 0f);
		}
		finally
		{
			gui.Canvas.PopClipRect();
		}
	}

	private static Color32 Faded(Color32 colour, float opacity)
	{
		colour.a = (byte)(colour.a * Mathf.Clamp01(opacity));

		return colour;
	}

	/// <summary>The rect moved up by <paramref name="heights" /> of its own height; down when negative.</summary>
	private static ImRect Shifted(ImRect rect, float heights)
	{
		return new ImRect(rect.X, rect.Y + rect.H * heights, rect.W, rect.H);
	}
}
