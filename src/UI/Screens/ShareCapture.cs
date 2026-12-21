using System;
using System.Collections;
using System.IO;
using AuthorTimeHunting.Util;
using UnityEngine;
using Logger = AuthorTimeHunting.Util.Logger;
using Object = UnityEngine.Object;

namespace AuthorTimeHunting.UI.Screens;

/// <summary>Saves a part of the screen as a PNG in the user's pictures, then opens the folder it went to.</summary>
public static class ShareCapture
{
	private const string _folderName = "Author Time Hunting";

	public static string Folder =>
		Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyPictures), _folderName);

	/// <summary>
	///     Waits until the frames that draw the card are on screen, then saves where <paramref name="area" /> says the
	///     card is, in screen pixels from the bottom left. <paramref name="done" /> runs either way.
	/// </summary>
	public static IEnumerator Save(Func<RectInt> area, Action done)
	{
		yield return null;
		yield return null;
		yield return new WaitForEndOfFrame();

		try
		{
			Write(area());
		}
		catch (Exception e)
		{
			Logger.LogError($"ShareCapture: Could not save the picture: {e.Message}");
			FrogNotification.Warn("Could not save the picture");
		}
		finally
		{
			done();
		}
	}

	private static void Write(RectInt area)
	{
		Texture2D screen = ScreenCapture.CaptureScreenshotAsTexture();
		RectInt inside = Inside(area, screen.width, screen.height);
		Texture2D card = new(inside.width, inside.height, TextureFormat.RGB24, false);

		card.SetPixels(screen.GetPixels(inside.x, inside.y, inside.width, inside.height));
		card.Apply();

		Directory.CreateDirectory(Folder);
		File.WriteAllBytes(Path.Combine(Folder, $"ATH {DateTime.Now:yyyy-MM-dd HH-mm-ss}.png"), card.EncodeToPNG());

		Object.Destroy(screen);
		Object.Destroy(card);
		Application.OpenURL(new Uri(Folder).AbsoluteUri);
	}

	/// <summary>The part of <paramref name="area" /> that lies on the screen.</summary>
	private static RectInt Inside(RectInt area, int width, int height)
	{
		int x = Mathf.Clamp(area.x, 0, width - 1);
		int y = Mathf.Clamp(area.y, 0, height - 1);

		return new RectInt(x, y, Mathf.Clamp(area.xMax, x + 1, width) - x, Mathf.Clamp(area.yMax, y + 1, height) - y);
	}
}
