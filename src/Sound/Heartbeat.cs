using System;
using UnityEngine;

namespace AuthorTimeHunting.Sound;

/// <summary>
///     The heart that beats through overtime: once a second at first, faster through the last ten seconds and louder the less
///     is left. Nothing else counts overtime down.
/// </summary>
public class Heartbeat
{
	private const float _calmSeconds = 1f;

	private const float _racingSeconds = 0.45f;

	/// <summary>From how many seconds left on it gets faster, and from how many louder.</summary>
	private const float _fasterFrom = 10f;

	private const float _louderFrom = 30f;

	/// <summary>When the heart beats next.</summary>
	private float _nextAt;

	/// <summary>How long after a beat the next one comes, with this many seconds left.</summary>
	public static float Pause(float seconds)
	{
		return Mathf.Lerp(_racingSeconds, _calmSeconds, seconds / _fasterFrom);
	}

	/// <summary>Called every frame of overtime with what is <paramref name="left" /> of it, or null where it has no end.</summary>
	public void Follow(TimeSpan? left, HudSounds sounds)
	{
		if (left == null || left <= TimeSpan.Zero || Time.unscaledTime < _nextAt)
		{
			return;
		}

		float seconds = (float)left.Value.TotalSeconds;

		_nextAt = Time.unscaledTime + Pause(seconds);
		sounds.Heartbeat(1f - Mathf.Clamp01(seconds / _louderFrom));
	}
}
