using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.Util;
using UnityEngine;

namespace AuthorTimeHunting.RunBar;

/// <summary>
///     The votes to skip the level, in the drawer that slides out under the Hunt Bar's Skip button. A vote that passed
///     lights up for a moment.
/// </summary>
public static class VoteMessage
{
	private const string _label = "VOTE SKIP";

	/// <summary>How long the drawer takes to slide out, and back in.</summary>
	private const float _slideSeconds = 0.25f;

	/// <summary>How long each new vote is brighter, how long a passed one shows, and how often it flashes per second.</summary>
	private const float _flashSeconds = 0.6f;

	private const float _passedSeconds = 2.5f;

	private const float _flashes = 3f;

	private static float _slide;

	private static bool _counting;

	private static float _countedAt = float.NegativeInfinity;

	private static float _passedAt = float.NegativeInfinity;

	/// <summary>What is on the drawer, and the last of it while it slides back in.</summary>
	public static string Line { get; private set; } = "";

	/// <summary>How far the drawer is out: 0 in, 1 all the way out.</summary>
	public static float Out => UiMotion.Ease(_slide);

	public static Color32 LineColour
	{
		get
		{
			if (!_counting)
			{
				return PassedColour();
			}

			float settled = Mathf.Clamp01((Time.unscaledTime - _countedAt) / _flashSeconds);

			return Color32.Lerp(Color.Style.Text.Strong, Color.Style.Status.Close, settled);
		}
	}

	private static bool Passing => Time.unscaledTime - _passedAt < _passedSeconds;

	/// <summary>One more player voted.</summary>
	public static void Count(int cast, int needed)
	{
		Line = $"{_label} {cast}/{needed}";
		_counting = true;
		_countedAt = Time.unscaledTime;
	}

	public static void Passed()
	{
		Line = _label;
		_counting = false;
		_passedAt = Time.unscaledTime;
	}

	/// <summary>The votes are off the table. One that passed shines on.</summary>
	public static void Withdraw()
	{
		_counting = false;
	}

	public static void Clear()
	{
		_counting = false;
		_passedAt = float.NegativeInfinity;
	}

	/// <summary>Called once a frame by the bar that draws it.</summary>
	public static void Tick()
	{
		bool wanted = _counting || Passing;

		_slide = Mathf.MoveTowards(_slide, wanted ? 1f : 0f, Time.unscaledDeltaTime / _slideSeconds);
	}

	/// <summary>Flashes white and green while it shines.</summary>
	private static Color32 PassedColour()
	{
		bool lit = Passing && Time.unscaledTime * _flashes % 1f < 0.5f;

		return lit ? Color.Style.Text.Strong : Color.Style.Status.Positive;
	}
}
