using System;
using AuthorTimeHunting.Util;
using Imui.Core;
using UnityEngine;

namespace AuthorTimeHunting.UI.Toolkit;

/// <summary>A neutral tile with a symbol in a color of its own, and beside it a small label over what it says.</summary>
public static class UiTile
{
	/// <summary>How much of its color a banner over tiles has, and a tile at the top of its hop.</summary>
	public const float BannerTint = 0.28f;

	private const float _hopTint = 0.55f;

	/// <summary>How much the symbol grows at the top of a hop.</summary>
	private const float _hop = 0.35f;

	/// <summary>The room inside the tile and its corners, as shares of its height.</summary>
	private const float _pad = 0.14f;

	private const float _radius = 0.18f;

	private const float _symbolShare = 0.8f;

	/// <summary>How much of the height beside the symbol the label takes, and how big both lines are in their share.</summary>
	private const float _labelShare = 0.42f;

	private const float _labelSize = 0.95f;

	private const float _valueSize = 0.8f;

	/// <summary><paramref name="hop" /> is 0 at rest and 1 at the top of a hop: the symbol grows and the tile lights up.</summary>
	public static void Draw(ImGui gui, ImRect tile, string label, string value, Color32 accent, Action<ImRect> symbol,
		float hop)
	{
		float pad = tile.H * _pad;
		float side = tile.H - pad * 2f;
		ImRect badge = new(tile.X + pad, tile.Y + pad, side, side);
		ImRect words = new(badge.Right + pad, badge.Y, tile.Right - badge.Right - pad * 2f, side);
		ImRect top = new(words.X, words.Y + words.H * (1f - _labelShare), words.W, words.H * _labelShare);
		ImRect bottom = new(words.X, words.Y, words.W, words.H * (1f - _labelShare));

		gui.Canvas.Rect(tile, Color.Style.Surface.Tile, tile.H * _radius);
		Back(gui, tile, accent, _hopTint * hop, tile.H * _radius);
		symbol(Hopped(badge, side * _symbolShare, hop));
		UiText.Draw(gui, label.ToUpperInvariant(), Color.Style.Text.Muted, top, top.H * _labelSize, 0f);
		UiText.Draw(gui, value, Color.Style.Text.Strong, bottom, bottom.H * _valueSize, 0f);
	}

	/// <summary>A back tinted in a color, for a banner.</summary>
	public static void Back(ImGui gui, ImRect rect, Color32 accent, float tint, float radius)
	{
		gui.Canvas.Rect(rect, new Color32(accent.r, accent.g, accent.b, (byte)(255 * tint)), radius);
	}

	/// <summary>A symbol's square in the middle of <paramref name="room" />, grown by its hop.</summary>
	public static ImRect Hopped(ImRect room, float size, float hop)
	{
		float grown = size * (1f + _hop * hop);

		return new ImRect(room.Center.x - grown * 0.5f, room.Center.y - grown * 0.5f, grown, grown);
	}
}
