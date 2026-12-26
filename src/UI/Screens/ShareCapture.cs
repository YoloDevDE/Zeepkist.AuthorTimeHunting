using System;
using System.Collections;
using System.IO;
using AuthorTimeHunting.Util;
using Imui.Core;
using UnityEngine;
using Logger = AuthorTimeHunting.Util.Logger;
using Object = UnityEngine.Object;

namespace AuthorTimeHunting.UI.Screens;

/// <summary>
///     Saves a part of the screen as a PNG in the user's pictures, and puts it into the clipboard with its text, ready
///     to paste. Where the clipboard takes no picture, the text goes in alone and the folder opens.
/// </summary>
public static class ShareCapture
{
	private const string _folderName = "Author Time Hunting";

	public static string Folder =>
		Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyPictures), _folderName);

	/// <summary>
	///     Waits until the frames that draw the card are on screen, then saves where <paramref name="area" /> says the
	///     card is, in screen pixels from the bottom left, with <paramref name="text" /> beside it in the clipboard.
	///     <paramref name="done" /> runs either way, told whether the picture made it into the clipboard.
	/// </summary>
	public static IEnumerator Save(Func<RectInt> area, string text, Action<bool> done)
	{
		yield return null;
		yield return null;
		yield return new WaitForEndOfFrame();

		bool saved = false;

		try
		{
			saved = Write(area(), text);
		}
		catch (Exception e)
		{
			Logger.LogError($"ShareCapture: Could not save the picture: {e.Message}");
			FrogNotification.Warn("Could not save the picture");
			GUIUtility.systemCopyBuffer = text;
		}
		finally
		{
			done(saved);
		}
	}

	/// <summary>An Imui rect in the screen pixels a capture counts in, from the bottom left.</summary>
	public static RectInt Pixels(ImGui gui, ImRect rect)
	{
		float scale = gui.Canvas.ScreenScale;

		return new RectInt(Mathf.RoundToInt(rect.X * scale), Mathf.RoundToInt(rect.Y * scale),
			Mathf.RoundToInt(rect.W * scale), Mathf.RoundToInt(rect.H * scale));
	}

	/// <summary>Writes the picture to the folder and the clipboard. Says whether the clipboard took it.</summary>
	private static bool Write(RectInt area, string text)
	{
		Texture2D screen = ScreenCapture.CaptureScreenshotAsTexture();
		RectInt inside = Inside(area, screen.width, screen.height);
		Texture2D card = new(inside.width, inside.height, TextureFormat.RGB24, false);

		card.SetPixels(screen.GetPixels(inside.x, inside.y, inside.width, inside.height));
		card.Apply();

		Directory.CreateDirectory(Folder);
		File.WriteAllBytes(Path.Combine(Folder, $"ATH {DateTime.Now:yyyy-MM-dd HH-mm-ss}.png"), card.EncodeToPNG());

		bool copied = Copy(card, text);

		Object.Destroy(screen);
		Object.Destroy(card);

		return copied;
	}

	/// <summary>
	///     The picture and the text into the clipboard. Where that fails - no Windows clipboard, say - the text goes
	///     in alone and the folder with the picture opens instead.
	/// </summary>
	private static bool Copy(Texture2D card, string text)
	{
		try
		{
			if (ClipboardWriter.Write(card, text))
			{
				return true;
			}
		}
		catch (Exception e)
		{
			Logger.LogWarning($"ShareCapture: The clipboard took no picture: {e.Message}");
		}

		GUIUtility.systemCopyBuffer = text;
		Application.OpenURL(new Uri(Folder).AbsoluteUri);

		return false;
	}

	/// <summary>The part of <paramref name="area" /> that lies on the screen.</summary>
	private static RectInt Inside(RectInt area, int width, int height)
	{
		int x = Mathf.Clamp(area.x, 0, width - 1);
		int y = Mathf.Clamp(area.y, 0, height - 1);

		return new RectInt(x, y, Mathf.Clamp(area.xMax, x + 1, width) - x, Mathf.Clamp(area.yMax, y + 1, height) - y);
	}
}
