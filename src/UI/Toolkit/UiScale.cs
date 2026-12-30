using Imui.Controls;
using Imui.Core;
using Imui.Style;

namespace AuthorTimeHunting.UI.Toolkit;

/// <summary>One HUD element bigger or smaller than the theme: its rows and gaps, and its text on its own.</summary>
public static class UiScale
{
	/// <summary>
	///     Scales the layout for the element about to be drawn and hands back what it was, to put back after.
	///     <paramref name="scale" /> grows everything; <paramref name="font" /> only the text, the rows keeping the
	///     height the scale gives them.
	/// </summary>
	public static ImStyleLayout Push(ImGui gui, float scale, float font)
	{
		ImStyleLayout previous = gui.Style.Layout;
		float text = previous.TextSize * scale;
		float row = gui.TextDrawer.GetLineHeightFromFontSize(text) + previous.ExtraRowHeight * scale;

		gui.Style.Layout.TextSize = text * font;
		gui.Style.Layout.ExtraRowHeight = row - gui.TextDrawer.GetLineHeightFromFontSize(text * font);
		gui.Style.Layout.Spacing = previous.Spacing * scale;
		gui.Style.Layout.InnerSpacing = previous.InnerSpacing * scale;
		gui.Style.Layout.Indent = previous.Indent * scale;

		return previous;
	}

	/// <summary>Makes every row <paramref name="height" /> times as tall, the text and the gaps keeping their size.</summary>
	public static void Stretch(ImGui gui, float height)
	{
		gui.Style.Layout.ExtraRowHeight += gui.GetRowHeight() * (height - 1f);
	}

	/// <summary>A size setting in percent as a factor: 100 is 1.</summary>
	public static float Factor(int percent)
	{
		return percent / 100f;
	}
}
