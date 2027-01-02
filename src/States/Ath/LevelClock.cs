using System;
using AuthorTimeHunting.Entities;

namespace AuthorTimeHunting.States.Ath;

/// <summary>
///     The time a hunt gives one level, 0 <paramref name="minutes" /> for no limit: how much is left, and each warning
///     once as it runs out.
/// </summary>
public class LevelClock(Level level, int minutes)
{
	private const double _lowSeconds = 60d;

	private const int _countdownSeconds = 10;

	/// <summary>A level that starts with a minute or less needs no warning that a minute is left.</summary>
	private bool _announcedLow = minutes <= 1;

	private bool _announcedUp;

	private int _lastSecond = int.MaxValue;

	public TimeSpan Left => TimeSpan.FromMinutes(minutes) - level.GetPlayDuration();

	public bool IsUp => minutes > 0 && Left <= TimeSpan.Zero;

	public bool RunsLow => minutes > 0 && Left.TotalSeconds <= _lowSeconds;

	/// <summary>Whether the clock has just passed one of its last ten whole seconds.</summary>
	public bool CheckCountdown()
	{
		int second = (int)Math.Ceiling(Left.TotalSeconds);

		if (minutes == 0 || second <= 0 || second > _countdownSeconds || second >= _lastSecond)
		{
			return false;
		}

		_lastSecond = second;

		return true;
	}

	/// <summary>Whether the last minute has just begun.</summary>
	public bool CheckLow()
	{
		if (_announcedLow || !RunsLow)
		{
			return false;
		}

		_announcedLow = true;

		return true;
	}

	/// <summary>Whether the time has just run out.</summary>
	public bool CheckUp()
	{
		if (_announcedUp || !IsUp)
		{
			return false;
		}

		_announcedUp = true;

		return true;
	}
}
