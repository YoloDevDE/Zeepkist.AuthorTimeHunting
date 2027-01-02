using AuthorTimeHunting.Community;
using AuthorTimeHunting.Gamemodes;
using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.Util;
using UnityEngine;
using Logger = AuthorTimeHunting.Util.Logger;

namespace AuthorTimeHunting.RunBar;

/// <summary>
///     The short message in the Hunt Bar's <see cref="MessageDrawer" />, like "HALF TIME". A new one takes the place
///     of the last; without one, an open snipe window counts down there, or a lobby's overtime says so. Without a Hunt
///     Bar on screen a message comes as a toast.
/// </summary>
public static class RunMessage
{
	private const float _defaultSeconds = 3f;

	private const string _halfTime = "HALF TIME";

	/// <summary>Why the hunt ended without overtime, which otherwise looks like a bug.</summary>
	private const string _tooLate = "TOO LATE FOR THE TARGET";

	/// <summary>How long the drawer takes to slide out, and back in.</summary>
	private const float _slideSeconds = 0.25f;

	/// <summary>How much longer the message shows, in seconds.</summary>
	private static float _left;

	private static float _slide;

	/// <summary>The last message, in capitals.</summary>
	private static string _text = "";

	private static Color32 _colour;

	/// <summary>The player's name the last message starts with, or nothing.</summary>
	private static string _name = "";

	private static Color32 _nameColour;

	/// <summary>What is on the drawer: the message or the line that stands there, and the last of them while it slides back in.</summary>
	public static string Line { get; private set; } = "";

	public static Color32 LineColour { get; private set; }

	/// <summary>The player's name the line starts with, or nothing.</summary>
	public static string LineName { get; private set; } = "";

	public static Color32 LineNameColour { get; private set; }

	/// <summary>How far the drawer is out: 0 in, 1 all the way out.</summary>
	public static float Out => UiMotion.Ease(_slide);

	/// <summary>Whether it is the half time message, which the clock blinks with.</summary>
	public static bool ShowsHalfTime => Shown && _text == _halfTime;

	private static bool Shown => _left > 0f;

	private static bool HasBar => Plugin.Instance.Services.RunOverlay.Footprint != Vector2.zero;

	public static void Clear()
	{
		_left = 0f;
	}

	public static void HalfTime()
	{
		Show("Half Time", Color.Style.Status.Close);
	}

	public static void LastAttempt()
	{
		Show("Final Attempt", Color.Style.Status.Alert);
	}

	/// <summary>Overtime starts. It is no extra time, only the attempt under way still counts.</summary>
	public static void LastChance()
	{
		Show("Last Chance for the Target", Color.Style.Clock.Overtime);
	}

	public static void LevelTimeLow()
	{
		Show("1 Minute Left", Color.Style.Status.Warning);
	}

	public static void LowTime()
	{
		Show("Low Time", Color.Style.Status.Warning);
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

	/// <summary>
	///     The recap counts down. The Hunt Bar does that in its drawer, so a message on it makes way, unless it says why the
	///     hunt is over.
	/// </summary>
	public static void RecapComing(int seconds)
	{
		if (!HasBar)
		{
			FrogNotification.Info($"Hunt over - your recap comes in {seconds} seconds");
			return;
		}

		if (_text == _tooLate)
		{
			return;
		}

		Clear();
	}

	public static void Show(string message, Color32 colour, float seconds = _defaultSeconds)
	{
		if (!HasBar)
		{
			FrogNotification.Tinted(message, colour, seconds);
			return;
		}

		Logger.LogInfo($"Run Bar message: {message}");
		_text = message.ToUpperInvariant();
		_name = "";
		_colour = colour;
		_left = seconds;
	}

	/// <summary>A message about a player, which starts with their name in their chat color.</summary>
	public static void ShowNamed(string name, Color32 nameColour, string words, Color32 colour)
	{
		if (!HasBar)
		{
			FrogNotification.Tinted($"<b>{CommunityMessage.Tinted(nameColour, name)}</b> {words}", colour, _defaultSeconds);
			return;
		}

		Show($"{name} {words}", colour);
		_name = name.ToUpperInvariant();
		_nameColour = nameColour;
	}

	public static void SkipEndsRun()
	{
		Show("Skip Ends Hunt", Color.Style.Status.Alert);
	}

	/// <summary>
	///     Called once a frame by the bar that draws it, with the line that is <paramref name="standing" /> there without a
	///     message, or null, and its <paramref name="colour" />. Under the Level Summary the message waits.
	/// </summary>
	public static void Tick(string standing, Color32 colour)
	{
		bool wanted = Shown || standing != null;

		PickLine(standing, colour);
		_slide = Mathf.MoveTowards(_slide, wanted ? 1f : 0f, Time.unscaledDeltaTime / _slideSeconds);

		if (Plugin.Instance.Services.LevelSummary.Visible)
		{
			return;
		}

		_left -= Time.unscaledDeltaTime;
	}

	/// <summary>The clock is out and the attempt can no longer take the target, so there is no overtime.</summary>
	public static void TooLate()
	{
		Show(_tooLate, Color.Style.Status.Alert);
	}

	/// <summary>The message while one shows, else the standing line. Without either, the last one stays.</summary>
	private static void PickLine(string standing, Color32 colour)
	{
		if (Shown)
		{
			Line = _text;
			LineColour = _colour;
			LineName = _name;
			LineNameColour = _nameColour;
			return;
		}

		if (standing == null)
		{
			return;
		}

		Line = standing;
		LineColour = colour;
		LineName = "";
	}

	/// <summary>Short enough for the clock's digits.</summary>
	private static string TakenText(HuntMedal medal)
	{
		return medal switch
		{
			HuntMedal.WorldRecord => "WR Taken",
			HuntMedal.Author => "Author Taken",
			HuntMedal.AnyTime => "Level Finished",
			_ => $"{RunSettings.NameOf(medal)} Taken",
		};
	}
}
