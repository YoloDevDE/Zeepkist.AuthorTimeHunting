using AuthorTimeHunting.Gamemodes;
using AuthorTimeHunting.Util;
using UnityEngine;
using Logger = AuthorTimeHunting.Util.Logger;

namespace AuthorTimeHunting.RunBar;

/// <summary>
///     The short message under the Hunt Bar's clock, like "HALF TIME". A new one takes the place of the last. Without
///     a Hunt Bar on screen it comes as a toast.
/// </summary>
public static class RunMessage
{
	private const float _defaultSeconds = 3f;

	private const string _halfTime = "HALF TIME";

	/// <summary>How much longer the message shows, in seconds.</summary>
	private static float _left;

	/// <summary>What the bar shows right now, in capitals.</summary>
	public static string Text { get; private set; }

	public static Color32 Colour { get; private set; }

	public static bool Shown => _left > 0f;

	/// <summary>Whether it is the half time message, which the clock blinks with.</summary>
	public static bool ShowsHalfTime => Shown && Text == _halfTime;

	private static bool HasBar => Plugin.Instance.Services.RunOverlay.Footprint != Vector2.zero;

	public static void Show(string message, Color32 colour, float seconds = _defaultSeconds)
	{
		if (!HasBar)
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
		Show("Half Time", Color.Style.Status.Close);
	}

	public static void LowTime()
	{
		Show("Low Time", Color.Style.Status.Warning);
	}

	public static void SkipEndsRun()
	{
		Show("Skip Ends Hunt", Color.Style.Status.Alert);
	}

	/// <summary>A medal the rules care about, just taken, in its color. Only on the bar: the race timer says it too.</summary>
	public static void MedalTaken(HuntMedal medal)
	{
		if (!HasBar)
		{
			return;
		}

		Show(TakenText(medal), MedalColours.Of(medal));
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

	/// <summary>Short enough for the clock's digits.</summary>
	private static string TakenText(HuntMedal medal)
	{
		return medal switch
		{
			HuntMedal.WorldRecord => "WR Taken",
			HuntMedal.Author => "Author Taken",
			HuntMedal.AnyTime => "Level Finished",
			_ => $"{RunSettings.NameOf(medal)} Taken"
		};
	}
}
