using System;

namespace AuthorTimeHunting.Util;

/// <summary>Clock-style text for durations and times.</summary>
public abstract class TimeFormatter
{
	/// <summary>A time no finish reaches, so any finish beats it. Shown as "any", never as a clock.</summary>
	public const double NoLimit = 1000000d;

	public static string FormatDuration(int durationInMilliseconds)
	{
		if (durationInMilliseconds < 0)
		{
			return "none";
		}

		TimeSpan timeSpan = TimeSpan.FromMilliseconds(durationInMilliseconds);

		if (timeSpan.TotalHours >= 1)
		{
			return $"{(int)timeSpan.TotalHours:D2}:{timeSpan.Minutes:D2}:{timeSpan.Seconds:D2}";
		}

		if (timeSpan.TotalSeconds >= 60)
		{
			return $"{timeSpan.Minutes:D2}:{timeSpan.Seconds:D2}";
		}

		return $"{timeSpan.Minutes:D2}:{timeSpan.Seconds:D2}.{timeSpan.Milliseconds:D3}";
	}

	public static string FormatTime(double seconds)
	{
		if (seconds < 0)
		{
			return "none";
		}

		if (seconds >= NoLimit)
		{
			return "any";
		}

		TimeSpan span = TimeSpan.FromSeconds(seconds);

		if (span.TotalHours >= 1)
		{
			return $"{(int)span.TotalHours:D2}:{span.Minutes:D2}:{span.Seconds:D2}.{span.Milliseconds:D3}";
		}

		return $"{span.Minutes:D2}:{span.Seconds:D2}.{span.Milliseconds:D3}";
	}

	/// <summary>
	///     How far apart two times are, signed and without the leading zeros a clock would carry: <c>-1.749</c>,
	///     <c>+1:02.345</c>. A gap to <see cref="NoLimit" /> is no gap anyone drove, so it is left empty.
	/// </summary>
	public static string FormatDelta(double seconds)
	{
		if (Math.Abs(seconds) >= NoLimit / 2d)
		{
			return "";
		}

		string sign = seconds <= 0 ? "-" : "+";
		TimeSpan span = TimeSpan.FromSeconds(Math.Abs(seconds));

		if (span.TotalHours >= 1)
		{
			return $"{sign}{(int)span.TotalHours}:{span.Minutes:D2}:{span.Seconds:D2}.{span.Milliseconds:D3}";
		}

		if (span.TotalMinutes >= 1)
		{
			return $"{sign}{span.Minutes}:{span.Seconds:D2}.{span.Milliseconds:D3}";
		}

		return $"{sign}{span.Seconds}.{span.Milliseconds:D3}";
	}
}
