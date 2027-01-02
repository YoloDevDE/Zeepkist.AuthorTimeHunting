using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.Util;
using Imui.Controls;
using Imui.Core;
using UnityEngine;

namespace AuthorTimeHunting.Menu;

/// <summary>A playlist or level to pick, as a tile: a check and the hunt's color once it is picked.</summary>
public static class PickRow
{
	/// <summary>How tall a tile is, in rows.</summary>
	private const float _height = 1.4f;

	/// <summary>How much of a tile the words at its right end take.</summary>
	private const float _noteShare = 0.35f;

	/// <returns>True when the tile was clicked.</returns>
	public static bool Draw(ImGui gui, string name, string note, bool picked)
	{
		ImRect tile = UiMetrics.Row(gui, _height);
		float pad = UiMetrics.Gap(gui);

		gui.Canvas.Rect(tile, picked ? Color.Style.Surface.TileHovered : Color.Style.Surface.Tile, tile.H * 0.2f);

		bool clicked = UiWidgets.Clickable(gui, tile);
		ImRect inner = new(tile.X + pad, tile.Y, tile.W - pad * 2f, tile.H);
		ImRect mark = inner.TakeLeft(tile.H * 0.5f, pad, out ImRect words);
		ImRect title = words.TakeLeft(words.W * (1f - _noteShare), pad, out ImRect right);
		Color32 color = picked ? Color.Zeepkist.Medal.AuthorText : Color.Style.Text.Default;
		float text = gui.Style.Layout.TextSize;

		UiText.Draw(gui, name, color, title, UiText.Fit(gui, name, text, title.W), 0f);
		UiText.Draw(gui, note, Color.Style.Text.Muted, right, UiText.Fit(gui, note, text, right.W), 1f);

		if (!picked)
		{
			return clicked;
		}

		float side = mark.W;

		UiIcons.Draw(gui, new ImRect(mark.X, mark.Center.y - side * 0.5f, side, side), UiIcon.Check, Color.Style.Status.Good);

		return clicked;
	}
}
