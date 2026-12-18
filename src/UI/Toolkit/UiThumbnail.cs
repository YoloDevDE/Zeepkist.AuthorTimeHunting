using AuthorTimeHunting.Util;
using Imui.Core;
using UnityEngine;

namespace AuthorTimeHunting.UI.Toolkit;

/// <summary>A level's picture cut to a rounded rect, filling it the way a cover fills its frame.</summary>
public static class UiThumbnail
{
	/// <summary>The level's picture, or a plain track where there is none yet.</summary>
	public static void Draw(ImGui gui, ImRect rect, string levelUid, float radius)
	{
		Texture2D picture = LevelThumbnails.Get(levelUid);

		if (picture == null)
		{
			gui.Canvas.Rect(rect, Color.Style.Surface.Track, radius);
			return;
		}

		DrawCover(gui, rect, picture, radius);
	}

	/// <summary>The picture scaled to fill the card and cut to its shape, rounded corners included.</summary>
	public static void DrawCover(ImGui gui, ImRect card, Texture2D picture, float radius)
	{
		if (picture == null)
		{
			return;
		}

		Vector4 previous = gui.Canvas.GetTexScaleOffset();

		gui.Canvas.PushTexture(picture);
		gui.Canvas.SetTexScaleOffset(Cover(card, picture));

		try
		{
			gui.Canvas.Rect(card, Color.Style.Surface.White, radius);
		}
		finally
		{
			gui.Canvas.SetTexScaleOffset(previous);
			gui.Canvas.PopTexture();
		}
	}

	/// <summary>The middle of the picture in the card's shape: the sides cut off a wide picture, top and bottom a tall one.</summary>
	private static Vector4 Cover(ImRect card, Texture2D picture)
	{
		float cardShape = card.W / card.H;
		float pictureShape = (float)picture.width / picture.height;

		if (cardShape >= pictureShape)
		{
			float tall = pictureShape / cardShape;

			return new Vector4(1f, tall, 0f, (1f - tall) * 0.5f);
		}

		float wide = cardShape / pictureShape;

		return new Vector4(wide, 1f, (1f - wide) * 0.5f, 0f);
	}
}
