using System;
using System.Globalization;
using System.Linq;
using AuthorTimeHunting.Gamemodes;
using AuthorTimeHunting.Util;

namespace AuthorTimeHunting.States.Community;

/// <summary>
///     One server message of a Community Medal Hunt. The host writes it for everyone to read; a client's mod reads
///     it back to draw the hunt's HUD. Example: <c>[ATH] AT 00:42.310 | Team 7 | 23 min left | Snipe 18 s</c>.
/// </summary>
public class CommunityMessage
{
	/// <summary>Opens every message, so a client's mod can tell a Community Hunt lobby.</summary>
	public const string Tag = "[ATH]";

	private const string _separator = " | ";

	private const string _teamPrefix = "Team ";

	private const string _leftSuffix = " left";

	private const string _snipePrefix = "Snipe ";

	private const string _nextPrefix = "Next level in ";

	private const string _overPrefix = "Hunt over - ";

	private const string _paused = "Paused";

	private const string _minutes = " min";

	private const string _seconds = " s";

	private static readonly string[] _timeFormats = [@"mm\:ss\.fff", @"hh\:mm\:ss\.fff"];

	public HuntMedal Goal { get; set; }

	/// <summary>What the goal takes on the level being raced, in seconds.</summary>
	public double TargetTime { get; set; }

	public int TeamScore { get; set; }

	/// <summary>The hunt's time left, in whole minutes - or whole seconds in the last minute.</summary>
	public TimeSpan Clock { get; set; }

	/// <summary>The snipe window's time left, or null while it is not open.</summary>
	public TimeSpan? Snipe { get; set; }

	/// <summary>The time left until the next level on a fixed timer or a quota, or null.</summary>
	public TimeSpan? NextLevel { get; set; }

	/// <summary>The host stopped the clock: every countdown stands still.</summary>
	public bool Paused { get; set; }

	/// <summary>Who won, once the hunt is over; null while it runs.</summary>
	public string Result { get; set; }

	public bool IsOver => Result != null;

	/// <summary>The message <paramref name="text" /> carries, or null when it is no Community Hunt message.</summary>
	public static CommunityMessage Read(string text)
	{
		if (text == null || !text.StartsWith(Tag + " "))
		{
			return null;
		}

		string[] parts = text.Substring(Tag.Length + 1).Split([_separator], StringSplitOptions.None);

		try
		{
			return Parse(parts);
		}
		catch (FormatException e)
		{
			Logger.LogWarning($"CommunityMessage: Could not read '{text}': {e.Message}");

			return null;
		}
	}

	/// <summary>A time left as the message carries it: minutes, and seconds once less than a minute is left.</summary>
	public static string Short(TimeSpan time)
	{
		if (time <= TimeSpan.Zero)
		{
			return "0" + _seconds;
		}

		if (time.TotalSeconds < 60)
		{
			return (int)Math.Ceiling(time.TotalSeconds) + _seconds;
		}

		return (int)Math.Ceiling(time.TotalMinutes) + _minutes;
	}

	public string Write()
	{
		string team = _teamPrefix + TeamScore;

		if (IsOver)
		{
			return $"{Tag} {_overPrefix}{Result}{_separator}{team}";
		}

		string message = $"{Tag} {RunSettings.LabelOf(Goal)} {TimeFormatter.FormatTime(TargetTime)}{_separator}{team}"
		                 + $"{_separator}{Short(Clock)}{_leftSuffix}";

		if (Paused)
		{
			return message + _separator + _paused;
		}

		if (Snipe != null)
		{
			return message + _separator + _snipePrefix + Short(Snipe.Value);
		}

		if (NextLevel != null)
		{
			return message + _separator + _nextPrefix + Short(NextLevel.Value);
		}

		return message;
	}

	private static CommunityMessage Parse(string[] parts)
	{
		if (parts[0].StartsWith(_overPrefix))
		{
			return new CommunityMessage
			{
				Result = parts[0].Substring(_overPrefix.Length), TeamScore = Team(parts.Last())
			};
		}

		if (parts.Length < 3)
		{
			throw new FormatException("A running hunt's message has at least three parts.");
		}

		CommunityMessage message = Target(parts[0]);
		message.TeamScore = Team(parts[1]);
		message.Clock = Time(Without(parts[2], "", _leftSuffix));

		if (parts.Length < 4)
		{
			return message;
		}

		if (parts[3] == _paused)
		{
			message.Paused = true;
			return message;
		}

		if (parts[3].StartsWith(_snipePrefix))
		{
			message.Snipe = Time(Without(parts[3], _snipePrefix, ""));
			return message;
		}

		message.NextLevel = Time(Without(parts[3], _nextPrefix, ""));

		return message;
	}

	/// <summary>"AT 00:42.310": the goal's label and its time.</summary>
	private static CommunityMessage Target(string part)
	{
		int space = part.IndexOf(' ');

		if (space < 0)
		{
			throw new FormatException($"'{part}' is no medal and time.");
		}

		string label = part.Substring(0, space);
		HuntMedal goal = Enum.GetValues(typeof(HuntMedal)).Cast<HuntMedal>()
			.FirstOrDefault(medal => RunSettings.LabelOf(medal) == label);

		if (!TimeSpan.TryParseExact(part.Substring(space + 1), _timeFormats, CultureInfo.InvariantCulture,
			    out TimeSpan target))
		{
			throw new FormatException($"'{part}' has no time.");
		}

		return new CommunityMessage { Goal = goal, TargetTime = target.TotalSeconds };
	}

	private static int Team(string part)
	{
		return int.Parse(Without(part, _teamPrefix, ""), CultureInfo.InvariantCulture);
	}

	/// <summary>"23 min" or "18 s".</summary>
	private static TimeSpan Time(string part)
	{
		if (part.EndsWith(_minutes))
		{
			return TimeSpan.FromMinutes(int.Parse(Without(part, "", _minutes), CultureInfo.InvariantCulture));
		}

		return TimeSpan.FromSeconds(int.Parse(Without(part, "", _seconds), CultureInfo.InvariantCulture));
	}

	private static string Without(string part, string prefix, string suffix)
	{
		if (!part.StartsWith(prefix) || !part.EndsWith(suffix))
		{
			throw new FormatException($"'{part}' does not read '{prefix}...{suffix}'.");
		}

		return part.Substring(prefix.Length, part.Length - prefix.Length - suffix.Length);
	}
}
