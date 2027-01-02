using AuthorTimeHunting.Util;
using Imui.Controls;
using Imui.Core;
using UnityEngine;

namespace AuthorTimeHunting.UI.Toolkit;

/// <summary>
///     What a screen that takes the whole game over is made of: how wide its content is allowed to be, the rule
///     under its title, and the order it has to be drawn at.
/// </summary>
public static class UiScreen
{
	/// <summary>Above every Imui window, below its popups.</summary>
	public const int Order = 1 << 16;

	/// <summary>Who made the menu's background picture, wherever it shows.</summary>
	public const string BackgroundCredit = "Background art: Yannic Geurts, Steelpan Interactive";

	private const float _columnFraction = 0.62f;
	private const float _minColumn = 520f;
	private const float _maxColumn = 1100f;

	private const float _verticalMargin = 0.06f;

	/// <summary>A menu in columns spreads over most of the screen, like a console menu does.</summary>
	private const float _wideFraction = 0.9f;

	private const float _maxWide = 1760f;

	/// <summary>How big the background's credit is, against the theme's text.</summary>
	private const float _creditSize = 0.7f;

	public static ImRect Column(ImRect screen)
	{
		float width = Width(screen);
		float margin = screen.H * _verticalMargin;

		return new ImRect(screen.X + (screen.W - width) * 0.5f, screen.Y + margin, width, screen.H - margin * 2f);
	}

	/// <summary>Who made the menu's background picture, small and gray in the bottom right corner of the screen.</summary>
	public static void Credit(ImGui gui, ImRect screen)
	{
		float size = gui.Style.Layout.TextSize * _creditSize;
		float margin = UiMetrics.Margin(gui) * 0.5f;
		ImRect corner = new(screen.X + margin, screen.Y + margin, screen.W - margin * 2f, size * 1.5f);

		UiText.Draw(gui, BackgroundCredit, Color.Style.Text.Muted, corner, size, 1f);
	}

	public static ImRect Full(ImGui gui)
	{
		return gui.Canvas.SafeScreenRect;
	}

	/// <summary>
	///     The ATH Menu's backdrop in <paramref name="rect" />: its picture darkened to about 85 %, the faint hex grid
	///     over it. Nothing spills past the rect.
	/// </summary>
	public static void MenuBackdrop(ImGui gui, ImRect rect, Texture2D picture, Texture2D tile)
	{
		gui.Canvas.PushClipRect(rect);

		try
		{
			Picture(gui, rect, picture);
			gui.Canvas.Rect(rect, Color.Style.Surface.Dim);
			Pattern(gui, rect, tile);
		}
		finally
		{
			gui.Canvas.PopClipRect();
		}
	}

	/// <summary>A small tile repeated over the whole rect, in the faint pattern tint. Nothing until it has loaded.</summary>
	public static void Pattern(ImGui gui, ImRect rect, Texture2D tile)
	{
		if (tile == null)
		{
			return;
		}

		Vector4 previous = gui.Canvas.GetTexScaleOffset();

		gui.Canvas.PushTexture(tile);
		gui.Canvas.SetTexScaleOffset(new Vector4(rect.W / tile.width, rect.H / tile.height, 0f, 0f));

		try
		{
			gui.Canvas.Rect(rect, Color.Style.Surface.Pattern);
		}
		finally
		{
			gui.Canvas.SetTexScaleOffset(previous);
			gui.Canvas.PopTexture();
		}
	}

	/// <summary>
	///     A picture scaled to cover the screen, with a veil over it so the words on top stay readable. A dark
	///     screen until the picture has loaded.
	/// </summary>
	public static void Picture(ImGui gui, ImRect screen, Texture2D picture)
	{
		if (picture == null)
		{
			gui.Canvas.Rect(screen, Color.Style.Surface.Backdrop);

			return;
		}

		float scale = Mathf.Max(screen.W / picture.width, screen.H / picture.height);
		float width = picture.width * scale;
		float height = picture.height * scale;

		gui.Image(
			picture,
			new ImRect(screen.X + (screen.W - width) * 0.5f, screen.Y + (screen.H - height) * 0.5f, width, height)
		);

		gui.Canvas.Rect(screen, Color.Style.Surface.Veil);
	}

	/// <summary>A hairline the width of the content, with a lit stretch in the middle.</summary>
	public static void Rule(ImGui gui, ImRect rect, Color32 accent)
	{
		float thickness = Mathf.Max(1f, rect.H * 0.12f);
		float lit = rect.W * 0.34f;
		float y = rect.Y + (rect.H - thickness) * 0.5f;

		gui.Canvas.Rect(new ImRect(rect.X, y, rect.W, thickness), Color.Style.Surface.Track);
		gui.Canvas.Rect(new ImRect(rect.X + (rect.W - lit) * 0.5f, y, lit, thickness), accent);
	}

	/// <summary>A space between every letter, which is the only letter spacing Imui offers.</summary>
	public static string Spaced(string text)
	{
		return string.Join(" ", text.ToCharArray());
	}

	/// <summary>How wide a menu in columns is: most of the screen, up to where a line of columns stops reading as one.</summary>
	public static float Wide(ImRect screen)
	{
		return Mathf.Min(screen.W * _wideFraction, _maxWide);
	}

	public static float Width(ImRect screen)
	{
		float low = Mathf.Min(_minColumn, screen.W);
		float high = Mathf.Min(_maxColumn, screen.W);

		return Mathf.Clamp(screen.W * _columnFraction, low, Mathf.Max(low, high));
	}
}
