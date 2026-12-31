using System.Collections.Generic;
using System.Linq;
using AuthorTimeHunting.Util;
using UnityEngine;

namespace AuthorTimeHunting.Duel;

/// <summary>
///     Starts the hunts of a duel together: a short countdown once every player is ready and has the first level, or once
///     the check has been open long enough.
/// </summary>
public class DuelReadyCheck
{
	private const float _mostSeconds = 120f;

	private const float _countdownSeconds = 3f;

	private float? _lapsesAt;

	private bool _levelIsHere;

	private bool _pressed;

	private float? _startsAt;

	/// <summary>What the other players are told.</summary>
	public DuelReadiness Readiness
	{
		get
		{
			if (_startsAt != null)
			{
				return DuelReadiness.Starting;
			}

			return _pressed && _levelIsHere ? DuelReadiness.Ready : DuelReadiness.NotReady;
		}
	}

	/// <summary>Whether the players are still asked.</summary>
	public bool IsOpen => _lapsesAt != null && !IsThrough;

	public bool IsThrough { get; private set; }

	/// <summary>Whether there is still a button to press.</summary>
	public bool Asks => !_pressed && _startsAt == null;

	/// <summary>The seconds until the hunt starts, or null before the countdown.</summary>
	public int? Countdown => _startsAt == null ? null : SecondsTo(_startsAt.Value);

	public void Reset()
	{
		_lapsesAt = null;
		_startsAt = null;
		_levelIsHere = false;
		_pressed = false;
		IsThrough = false;
	}

	public void Press()
	{
		_pressed = true;
	}

	/// <summary>The first level is downloaded, so nothing keeps the player's hunt from starting.</summary>
	public void LevelIsHere()
	{
		_levelIsHere = true;
	}

	/// <summary>True once, when the countdown is over.</summary>
	public bool Tick(IReadOnlyList<DuelRival> rivals)
	{
		if (IsThrough)
		{
			return false;
		}

		_lapsesAt ??= Time.unscaledTime + _mostSeconds;

		if (_startsAt == null && CanStart(rivals))
		{
			_startsAt = Time.unscaledTime + _countdownSeconds;
		}

		IsThrough = _startsAt != null && Time.unscaledTime >= _startsAt;

		return IsThrough;
	}

	/// <summary>What the button says: "Ready 1/2".</summary>
	public string LabelFor(IReadOnlyList<DuelRival> rivals)
	{
		List<DuelRival> others = rivals.Where(rival => !rival.Gone).ToList();
		int ready = others.Count(rival => rival.Score.Readiness != DuelReadiness.NotReady) + (_pressed ? 1 : 0);

		return $"Ready {ready}/{others.Count + 1}";
	}

	/// <summary>Who is waited for: "Akane is not ready yet. The duel starts by itself in 1:42".</summary>
	public string Status(IReadOnlyList<DuelRival> rivals)
	{
		if (_startsAt != null)
		{
			return $"Here we go! Starting in {Countdown}";
		}

		string players = string.Join(", ", rivals.Where(rival => !rival.Gone).Select(StatusOf));
		int left = _lapsesAt == null ? (int)_mostSeconds : SecondsTo(_lapsesAt.Value);

		return $"{players}. The duel starts by itself in {TimeFormatter.FormatDuration(left * 1000)}";
	}

	private static string StatusOf(DuelRival rival)
	{
		return rival.Score.Readiness == DuelReadiness.NotReady ? $"{rival.Name} is not ready yet" : $"{rival.Name} is ready";
	}

	private bool CanStart(IReadOnlyList<DuelRival> rivals)
	{
		if (!_levelIsHere)
		{
			return false;
		}

		if (Time.unscaledTime >= _lapsesAt || rivals.Any(rival => rival.Score.Readiness == DuelReadiness.Starting))
		{
			return true;
		}

		return _pressed && rivals.All(rival => rival.Gone || rival.Score.Readiness == DuelReadiness.Ready);
	}

	private static int SecondsTo(float moment)
	{
		return Mathf.Max(0, Mathf.CeilToInt(moment - Time.unscaledTime));
	}
}
