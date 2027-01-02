using UnityEngine;
using ZeepSDK.Messaging;

namespace AuthorTimeHunting.Util;

/// <summary>
///     Sends toast notifications to the top right corner of the game.
///     Call <see cref="Initialize" /> from the plugin before use.
/// </summary>
public static class FrogNotification
{
	private static ITaggedMessenger _tagged;

	public static string Tag => _tagged?.Tag;

	public static void Error(string message, float duration = 2.5f)
	{
		Tinted(message, Color.HudStyle.Status.Bad, duration);
	}

	public static void Gold(string message, float duration = 2.5f)
	{
		Tinted(message, Color.HudZeepkist.Medal.Gold, duration);
	}

	/// <summary>Takes the message on the screen away before its time.</summary>
	public static void Hide()
	{
		PlayerManager manager = PlayerManager.Instance;

		if (manager == null || manager.messenger == null)
		{
			return;
		}

		manager.messenger.gameObject.SetActive(false);
	}

	public static void Info(string message, float duration = 2.5f)
	{
		Tinted(message, Color.HudStyle.Text.Default, duration);
	}

	public static void Initialize(string tag)
	{
		_tagged = MessengerApi.CreateTaggedMessenger(tag);
	}

	public static void Success(string message, float duration = 2.5f)
	{
		Tinted(message, Color.HudStyle.Status.Positive, duration);
	}

	/// <summary>The color goes on the toast, not its words, so it reads from the corner of the eye.</summary>
	public static void Tinted(string message, Color32 tint, float duration)
	{
		Logger.LogInfo($"Message: {RichText.Plain(message)}");
		_tagged?.LogCustomColors(message, Color.HudStyle.Surface.Panel, tint, duration);
	}

	public static void Warn(string message, float duration = 2.5f)
	{
		Tinted(message, Color.HudStyle.Status.Negative, duration);
	}
}
