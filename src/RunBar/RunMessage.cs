using AuthorTimeHunting.Util;
using UnityEngine;
using Logger = AuthorTimeHunting.Util.Logger;

namespace AuthorTimeHunting.RunBar;

/// <summary>
///     The short message under the Run Bar's clock, like "HALF TIME". A new one takes the place of the last. Without
///     a Run Bar on screen it comes as a toast.
/// </summary>
public static class RunMessage
{
	private const float _defaultSeconds = 3f;

	/// <summary>How much longer the message shows, in seconds.</summary>
	private static float _left;

	/// <summary>What the bar shows right now, in capitals.</summary>
	public static string Text { get; private set; }

	public static Color32 Colour { get; private set; }

	public static bool Shown => _left > 0f;

	public static void Show(string message, Color32 colour, float seconds = _defaultSeconds)
	{
		if (Plugin.Instance.Services.RunOverlay.Footprint == Vector2.zero)
		{
			FrogNotification.Tinted(message, colour, seconds);
			return;
		}

		Logger.LogInfo($"Run Bar message: {message}");
		Text = message.ToUpperInvariant();
		Colour = colour;
		_left = seconds;
	}

	public static void HalfTime()
	{
		Show("Half Time", Color.Style.Status.Positive);
	}

	public static void LowTime()
	{
		Show("Low Time", Color.Style.Status.Warning);
	}

	public static void SkipEndsRun()
	{
		Show("Skip Ends Run", Color.Style.Status.Alert);
	}

	/// <summary>Called once a frame by the bar that draws it. Under the Level Summary the message waits.</summary>
	public static void Tick()
	{
		if (Plugin.Instance.Services.LevelSummary.Visible)
		{
			return;
		}

		_left -= Time.unscaledDeltaTime;
	}

	public static void Clear()
	{
		_left = 0f;
	}
}
