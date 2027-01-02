using System;
using System.Collections;
using System.IO;
using AuthorTimeHunting.Util;
using Imui.Core;
using UnityEngine;
using Logger = AuthorTimeHunting.Util.Logger;
using Object = UnityEngine.Object;

namespace AuthorTimeHunting.Share;

/// <summary>
///     Puts a part of the screen into the clipboard with its text, ready to paste. Only when the settings say so, it is also
///     saved as a PNG in the user's pictures. Where the clipboard takes no picture, the text goes in alone.
/// </summary>
public static class ShareCapture
{
	private const string _folderName = "Author Time Hunting";

	private static string Folder => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyPictures), _folderName);

	private static bool SavesPictures => Plugin.Instance.MyConfig.SaveSharedPictures.Value;

	/// <summary>An Imui rect in the screen pixels a capture counts in, from the bottom left.</summary>
	public static RectInt Pixels(ImGui gui, ImRect rect)
	{
		float scale = gui.Canvas.ScreenScale;

		return new RectInt(
			Mathf.RoundToInt(rect.X * scale),
			Mathf.RoundToInt(rect.Y * scale),
			Mathf.RoundToInt(rect.W * scale),
			Mathf.RoundToInt(rect.H * scale)
		);
	}

	/// <summary>
	///     Waits until the frames that draw the card are on screen, then takes the picture where <paramref name="area" /> says the
	///     card is, in screen pixels from the bottom left, with <paramref name="text" /> beside it in the clipboard.
	///     <paramref name="done" /> runs either way, told whether the picture made it into the clipboard.
	/// </summary>
	public static IEnumerator Take(Func<RectInt> area, string text, Action<bool> done)
	{
		yield return null;

		// The note of a picture shared a moment ago would be on this one.
		FrogNotification.Hide();

		yield return null;
		yield return new WaitForEndOfFrame();

		bool copied = false;

		try
		{
			copied = Write(area(), text);
		}
		catch (Exception e)
		{
			Logger.LogError($"ShareCapture: Could not take the picture: {e.Message}");
			FrogNotification.Warn("Could not take the picture");
			GUIUtility.systemCopyBuffer = text;
		}
		finally
		{
			done(copied);
		}
	}

	/// <summary>
	///     The picture and the text into the clipboard. Where that fails - no Windows clipboard, say - the text goes
	///     in alone, and the folder opens if the picture is in it.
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

		if (SavesPictures)
		{
			Application.OpenURL(new Uri(Folder).AbsoluteUri);
		}

		return false;
	}

	/// <summary>The part of <paramref name="area" /> that lies on the screen.</summary>
	private static RectInt Inside(RectInt area, int width, int height)
	{
		int x = Mathf.Clamp(area.x, 0, width - 1);
		int y = Mathf.Clamp(area.y, 0, height - 1);

		return new RectInt(x, y, Mathf.Clamp(area.xMax, x + 1, width) - x, Mathf.Clamp(area.yMax, y + 1, height) - y);
	}

	private static void SaveIfConfigured(Texture2D card)
	{
		if (!SavesPictures)
		{
			return;
		}

		Directory.CreateDirectory(Folder);
		File.WriteAllBytes(Path.Combine(Folder, $"ATH {DateTime.Now:yyyy-MM-dd HH-mm-ss}.png"), card.EncodeToPNG());
	}

	/// <summary>Writes the picture to the clipboard, and to the folder if it is saved. Says whether the clipboard took it.</summary>
	private static bool Write(RectInt area, string text)
	{
		Texture2D screen = ScreenCapture.CaptureScreenshotAsTexture();
		RectInt inside = Inside(area, screen.width, screen.height);
		Texture2D card = new(inside.width, inside.height, TextureFormat.RGB24, false);

		card.SetPixels(screen.GetPixels(inside.x, inside.y, inside.width, inside.height));
		card.Apply();

		SaveIfConfigured(card);

		bool copied = Copy(card, text);

		Object.Destroy(screen);
		Object.Destroy(card);

		return copied;
	}
}
