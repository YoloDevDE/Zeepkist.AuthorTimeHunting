using System;
using System.Runtime.InteropServices;
using System.Text;
using UnityEngine;

namespace AuthorTimeHunting.Share;

/// <summary>
///     Puts a picture and its text into the Windows clipboard together - as a bitmap, as PNG and as text - so
///     whatever it is pasted into takes the kind it understands. Unity's own clipboard only holds text.
/// </summary>
public static class ClipboardWriter
{
	private const uint _textFormat = 13;

	private const uint _bitmapFormat = 8;

	private const uint _moveable = 0x0002;

	/// <summary>The size of the header in front of a bitmap's pixels.</summary>
	private const int _headerBytes = 40;

	/// <summary>Writes both in one go. False when the clipboard could not be opened or took nothing.</summary>
	public static bool Write(Texture2D picture, string text)
	{
		if (!OpenClipboard(IntPtr.Zero))
		{
			return false;
		}

		try
		{
			EmptyClipboard();

			bool bitmap = Put(_bitmapFormat, Bitmap(picture));
			bool png = Put(RegisterClipboardFormat("PNG"), picture.EncodeToPNG());
			bool words = Put(_textFormat, Encoding.Unicode.GetBytes(text + "\0"));

			return bitmap || png || words;
		}
		finally
		{
			CloseClipboard();
		}
	}

	/// <summary>Hands <paramref name="bytes" /> to the clipboard, which owns them from then on, unless it refuses them.</summary>
	private static bool Put(uint format, byte[] bytes)
	{
		IntPtr memory = GlobalAlloc(_moveable, new UIntPtr((uint)bytes.Length));

		if (memory == IntPtr.Zero)
		{
			return false;
		}

		Marshal.Copy(bytes, 0, GlobalLock(memory), bytes.Length);
		GlobalUnlock(memory);

		if (SetClipboardData(format, memory) != IntPtr.Zero)
		{
			return true;
		}

		GlobalFree(memory);

		return false;
	}

	/// <summary>
	///     The picture as a device-independent bitmap: a header, then the rows bottom up in blue, green, red, each
	///     padded to four bytes - the order Unity already keeps its rows in.
	/// </summary>
	private static byte[] Bitmap(Texture2D picture)
	{
		int width = picture.width;
		int height = picture.height;
		int stride = (width * 3 + 3) & ~3;
		byte[] bytes = new byte[_headerBytes + stride * height];
		Color32[] pixels = picture.GetPixels32();

		WriteHeader(bytes, width, height, stride * height);

		for (int i = 0; i < pixels.Length; i++)
		{
			int at = _headerBytes + i / width * stride + i % width * 3;

			bytes[at] = pixels[i].b;
			bytes[at + 1] = pixels[i].g;
			bytes[at + 2] = pixels[i].r;
		}

		return bytes;
	}

	private static void WriteHeader(byte[] bytes, int width, int height, int imageBytes)
	{
		BitConverter.GetBytes(_headerBytes).CopyTo(bytes, 0);
		BitConverter.GetBytes(width).CopyTo(bytes, 4);
		BitConverter.GetBytes(height).CopyTo(bytes, 8);
		BitConverter.GetBytes((short)1).CopyTo(bytes, 12);
		BitConverter.GetBytes((short)24).CopyTo(bytes, 14);
		BitConverter.GetBytes(imageBytes).CopyTo(bytes, 20);
	}

	[DllImport("user32.dll", SetLastError = true)]
	private static extern bool OpenClipboard(IntPtr owner);

	[DllImport("user32.dll", SetLastError = true)]
	private static extern bool CloseClipboard();

	[DllImport("user32.dll", SetLastError = true)]
	private static extern bool EmptyClipboard();

	[DllImport("user32.dll", SetLastError = true)]
	private static extern IntPtr SetClipboardData(uint format, IntPtr data);

	[DllImport("user32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
	private static extern uint RegisterClipboardFormat(string name);

	[DllImport("kernel32.dll", SetLastError = true)]
	private static extern IntPtr GlobalAlloc(uint flags, UIntPtr bytes);

	[DllImport("kernel32.dll", SetLastError = true)]
	private static extern IntPtr GlobalLock(IntPtr memory);

	[DllImport("kernel32.dll", SetLastError = true)]
	private static extern bool GlobalUnlock(IntPtr memory);

	[DllImport("kernel32.dll", SetLastError = true)]
	private static extern IntPtr GlobalFree(IntPtr memory);
}
