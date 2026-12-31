using System.Collections.Generic;
using System.Linq;
using AuthorTimeHunting.Util;
using UnityEngine;

namespace AuthorTimeHunting.Duel;

/// <summary>
///     Starts the hunts of a duel together: a short countdown once every player has the first level, or once the check has
///     been open long enough. Nobody has to press anything, as everyone said in the duel lobby that they are ready.
/// </summary>
public class DuelReadyCheck
{
	private const float _mostSeconds = 120f;

	private const float _countdownSeconds = 3f;

	private float? _lapsesAt;

	private bool _levelIsHere;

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

			return _levelIsHere ? DuelReadiness.Ready : DuelReadiness.NotReady;
		}
	}

	/// <summary>Whether somebody is still waited for.</summary>
	public bool IsOpen => _lapsesAt != null && !IsThrough;

	public bool IsThrough { get; private set; }

	/// <summary>The seconds until the hunt starts, or null before the countdown.</summary>
	public int? Countdown => _startsAt == null ? null : SecondsTo(_startsAt.Value);

	public void Reset()
	{
		_lapsesAt = null;
		_startsAt = null;
		_levelIsHere = false;
		IsThrough = false;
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

	/// <summary>Who is waited for: "Akane still loads the level. The duel starts in 1:42 at the latest".</summary>
	public string Status(IReadOnlyList<DuelRival> rivals)
	{
		if (_startsAt != null)
		{
			return $"Here we go! Starting in {Countdown}";
		}

		string players = string.Join(", ", rivals.Where(rival => !rival.Gone).Select(StatusOf));
		int left = _lapsesAt == null ? (int)_mostSeconds : SecondsTo(_lapsesAt.Value);

		return $"{players}. The duel starts in {TimeFormatter.FormatDuration(left * 1000)} at the latest";
	}

	private static string StatusOf(DuelRival rival)
	{
		return rival.Score.Readiness == DuelReadiness.NotReady ? $"{rival.Name} still loads the level" : $"{rival.Name} is ready";
	}

	private bool CanStart(IReadOnlyList<DuelRival> rivals)
	{
		if (!_levelIsHere)
		{
			return false;
		}

		if (rivals.Any(rival => rival.Score.Readiness == DuelReadiness.Starting)
		    || rivals.All(rival => rival.Gone || rival.Score.Readiness == DuelReadiness.Ready))
		{
			return true;
		}

		return Time.unscaledTime >= _lapsesAt;
	}

	private static int SecondsTo(float moment)
	{
		return Mathf.Max(0, Mathf.CeilToInt(moment - Time.unscaledTime));
	}
}
